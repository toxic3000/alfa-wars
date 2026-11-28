using System.IO;
using System.Net.Http;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Datos;

/// <summary>
/// Vendedores a demanda: en vez de descargar toda la wiki, se pregunta solo por los objetos que salen en tus rutas
/// (una consulta pequeña por objeto, por su id) y la respuesta se guarda en tu PC 30 días.
/// </summary>
public static class VendedoresWiki
{
    private const string Wiki = "https://wiki.guildwars2.com/api.php";
    private static readonly TimeSpan Validez = TimeSpan.FromDays(30);
    private static readonly HttpClient Http = CrearHttp();
    private static readonly SemaphoreSlim Turnos = new(3);   // como mucho 3 consultas a la vez
    private static Dictionary<string, int>? _monedasEn;
    private static Dictionary<int, Entrada>? _cache;
    private static readonly HashSet<int> _fallidosHoy = new();

    private sealed class Entrada
    {
        public DateTime Fecha { get; set; }
        public List<VentaGuardada> Ventas { get; set; } = new();
    }

    public sealed class VentaGuardada
    {
        public string Vendedor { get; set; } = "";
        public List<PrecioGuardado> Coste { get; set; } = new();
    }

    public sealed class PrecioGuardado
    {
        public int Moneda { get; set; }
        public string? Texto { get; set; }
        public int Valor { get; set; }
    }

    private static HttpClient CrearHttp()
    {
        var h = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd($"AlfaWars/{AlfaWars.App.VersionCorta} (herramienta de fans para GW2; github.com/toxic3000/alfa-wars)");
        return h;
    }

    private static string RutaCache => Path.Combine(Rutas.Datos, "vendedores-wiki.json");

    private static Dictionary<int, Entrada> Cache
    {
        get
        {
            if (_cache is not null) return _cache;
            _cache = ArchivoSeguro.Leer(RutaCache, t => JsonSerializer.Deserialize<Dictionary<int, Entrada>>(t)) ?? new();
            return _cache;
        }
    }

    private static void Guardar()
    {
        try { string texto; lock (Cache) texto = JsonSerializer.Serialize(Cache); ArchivoSeguro.Escribir(RutaCache, texto); }
        catch (Exception ex) { Registro.Escribir("vendedores-wiki.json: " + ex.Message); }
    }

    public static int EnCache => Cache.Count;

    /// <summary>Pone en el catálogo lo que ya se sabe de consultas anteriores (al arrancar).</summary>
    public static void Aplicar(Catalogo cat)
    {
        foreach (var (id, e) in Cache)
        {
            if (e.Ventas.Count == 0) continue;
            cat.Vendedores[id] = e.Ventas.Select(v => new Venta(v.Vendedor,
                v.Coste.Select(c => new Precio(c.Moneda, c.Texto, c.Valor)).ToArray())).ToList();
        }
    }

    /// <summary>¿Hace falta preguntar por este objeto? (no lo sabemos, o lo que sabemos es viejo).</summary>
    public static bool HaceFalta(int id) =>
        id > 0 && !_fallidosHoy.Contains(id) && (!Cache.TryGetValue(id, out var e) || DateTime.Now - e.Fecha > Validez);

    /// <summary>
    /// Pregunta a la wiki por los objetos indicados (como mucho <paramref name="maximo"/> por llamada).
    /// Devuelve cuántos objetos nuevos con vendedor aparecieron. Si la wiki falla, no bloquea: se reintenta otro día.
    /// </summary>
    public static async Task<int> Consultar(Catalogo cat, IEnumerable<int> ids, int maximo = 40)
    {
        var pendientes = ids.Where(HaceFalta).Distinct().Take(maximo).ToList();
        if (pendientes.Count == 0) return 0;
        try { _monedasEn ??= await MonedasEnIngles(); }
        catch (Exception ex) { Registro.Escribir("Monedas en inglés: " + ex.Message); return 0; }

        int nuevos = 0;
        await Task.WhenAll(pendientes.Select(async id =>
        {
            await Turnos.WaitAsync();
            try
            {
                var ventas = await Pedir(id);
                lock (Cache) Cache[id] = new Entrada { Fecha = DateTime.Now, Ventas = ventas };
                if (ventas.Count > 0)
                {
                    var lista = ventas.Select(v => new Venta(v.Vendedor, v.Coste.Select(c => new Precio(c.Moneda, c.Texto, c.Valor)).ToArray())).ToList();
                    lock (cat.Vendedores) cat.Vendedores[id] = lista;
                    Interlocked.Increment(ref nuevos);
                }
            }
            catch (Exception ex)
            {
                lock (_fallidosHoy) _fallidosHoy.Add(id);   // no se guarda: se vuelve a intentar otro día
                Registro.Escribir($"Vendedores de {id}: {ex.Message}");
            }
            finally { Turnos.Release(); }
        }));
        Guardar();
        return nuevos;
    }

    private static async Task<List<VentaGuardada>> Pedir(int id)
    {
        var q = $"[[Sells item.Has game id::{id}]]|?Has vendor|?Has item cost|limit=20";
        var url = Wiki + "?action=ask&format=json&query=" + Uri.EscapeDataString(q);
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
        var lista = new List<VentaGuardada>();
        if (!doc.RootElement.GetProperty("query").TryGetProperty("results", out var res) || res.ValueKind != JsonValueKind.Object)
            return lista;
        foreach (var fila in res.EnumerateObject())
        {
            var p = fila.Value.GetProperty("printouts");
            var venta = new VentaGuardada
            {
                Vendedor = p.TryGetProperty("Has vendor", out var v) && v.GetArrayLength() > 0 ? v[0].GetProperty("fulltext").GetString() ?? "" : "",
            };
            if (p.TryGetProperty("Has item cost", out var costes))
                foreach (var c in costes.EnumerateArray())
                {
                    try
                    {
                        int valor = int.Parse(c.GetProperty("Has item value").GetProperty("item")[0].ToString().Replace(",", ""));
                        var moneda = c.GetProperty("Has item currency").GetProperty("item")[0].GetString() ?? "";
                        venta.Coste.Add(_monedasEn!.TryGetValue(moneda, out var mid)
                            ? new PrecioGuardado { Moneda = mid, Valor = valor }
                            : new PrecioGuardado { Moneda = 0, Texto = moneda, Valor = valor });
                    }
                    catch { /* un coste raro no invalida la venta */ }
                }
            if (venta.Coste.Count > 0 && lista.Count < 6 && !lista.Any(x => x.Vendedor == venta.Vendedor)) lista.Add(venta);
        }
        // Primero los que cobran solo en oro, luego los más simples.
        return lista.OrderBy(x => x.Coste.Count == 1 && x.Coste[0].Moneda == 1 ? 0 : 1).ThenBy(x => x.Coste.Count).ToList();
    }

    /// <summary>La wiki nombra las monedas en inglés: se traducen a su id con la API oficial (una sola vez).</summary>
    private static async Task<Dictionary<string, int>> MonedasEnIngles()
    {
        using var doc = JsonDocument.Parse(await Http.GetStringAsync("https://api.guildwars2.com/v2/currencies?ids=all&lang=en"));
        // Hay monedas con el mismo nombre (p. ej. «Gaeting Crystal»): se queda la primera.
        var d = new Dictionary<string, int>();
        foreach (var m in doc.RootElement.EnumerateArray())
            d.TryAdd(m.GetProperty("name").GetString() ?? "", m.GetProperty("id").GetInt32());
        d["Coin"] = 1;
        return d;
    }
}
