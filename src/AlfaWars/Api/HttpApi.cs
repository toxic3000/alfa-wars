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

    /// <summary>Un cliente con su propio tiempo de espera sobre las conexiones compartidas (no se cierra el manejador al tirarlo).</summary>
    public static HttpClient Crear(int segundos) => new(Manejador, disposeHandler: false) { BaseAddress = Base, Timeout = TimeSpan.FromSeconds(segundos) };
}
