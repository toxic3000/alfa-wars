using System.Net;
using System.Net.Http;

namespace AlfaWars.Api;

/// <summary>
/// Conexión compartida con la API oficial de GW2 para toda la app. Antes había siete clientes distintos, cada uno con sus propias
/// conexiones (y su propio saludo TLS), y cinco pedían las respuestas sin comprimir: leer el Bazar entero en Revender eran ~5 MB
/// en lugar de ~460 KB. HTTP/2 se probó y no se usa: con muchas consultas a la vez (precios del Bazar) era el doble de lento.
/// </summary>
public static class HttpApi
{
    public static readonly Uri Base = new("https://api.guildwars2.com/v2/");

    private static readonly SocketsHttpHandler Manejador = new()
    {
        AutomaticDecompression = DecompressionMethods.All,
        // Las conexiones se renuevan de vez en cuando (por si cambia la dirección del servidor)
        PooledConnectionLifetime = TimeSpan.FromMinutes(15),
    };

    private static readonly Reintentos Cadena = new(Manejador);

    /// <summary>Un cliente con su propio tiempo de espera sobre las conexiones compartidas (no se cierra el manejador al tirarlo).</summary>
    /// <remarks>Con un tope de 200 MB por respuesta (la más grande, la lista de mapas, pesa unos pocos MB): nada de descargas sin fin.</remarks>
    public static HttpClient Crear(int segundos) => new(Cadena, disposeHandler: false) { BaseAddress = Base, Timeout = TimeSpan.FromSeconds(segundos), MaxResponseContentBufferSize = 200_000_000 };

    /// <summary>Espera antes del intento <paramref name="n"/> (1, 2…): la que pida la API (Retry-After, como mucho 5 s) o 0,5 s, 1 s…</summary>
    internal static TimeSpan Espera(int n, TimeSpan? pedida) =>
        pedida is { } p && p > TimeSpan.Zero ? (p > TimeSpan.FromSeconds(5) ? TimeSpan.FromSeconds(5) : p) : TimeSpan.FromMilliseconds(500 * (1 << (n - 1)));

    internal static bool Reintentable(HttpStatusCode c) => c is HttpStatusCode.TooManyRequests or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;

    /// <summary>
    /// Si la API dice «demasiadas consultas» (429) o está un momento caída (502, 503, 504), se reintenta hasta 2 veces esperando un poco.
    /// Antes solo lo hacía la descarga de la enciclopedia: en la lectura de la cuenta (21 consultas a la vez) un 429 perdía esa parte un minuto.
    /// </summary>
    private sealed class Reintentos : DelegatingHandler
    {
        public Reintentos(HttpMessageHandler interior) : base(interior) { }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            for (int intento = 1; ; intento++)
            {
                var res = await base.SendAsync(req, ct);
                if (intento > 2 || req.Method != HttpMethod.Get || !Reintentable(res.StatusCode)) return res;
                var espera = Espera(intento, res.Headers.RetryAfter?.Delta);
                res.Dispose();
                await Task.Delay(espera, ct);
            }
        }
    }
}
