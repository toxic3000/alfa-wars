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

    /// <summary>
    /// 2: con la cantidad por compra («10 por 1»), sin ofertas retiradas y con los pagos en objetos por su id.
    /// 3: también las cajas en las que viene el objeto (si no tiene receta ni vendedor).
    /// </summary>
    private const int VersionDatos = 3;

    private sealed class Entrada
    {
        public int Version { get; set; }
        public DateTime Fecha { get; set; }
        public List<VentaGuardada> Ventas { get; set; } = new();
        /// <summary>Ids de las cajas (cofres, libros de recetas…) que contienen el objeto.</summary>
        public List<int> Cajas { get; set; } = new();
    }

    public sealed class VentaGuardada
    {
        public string Vendedor { get; set; } = "";
        public List<PrecioGuardado> Coste { get; set; } = new();
        public int Cantidad { get; set; } = 1;
        public Venta AVenta() => new(Vendedor, Coste.Select(c => c.Moneda == 0 && c.Texto is { } t ? Resolver(t, c.Valor) : new Precio(c.Moneda, c.Texto, c.Valor)).ToArray(), Math.Max(1, Cantidad));   // 2.7: lo guardado como texto, también
    }

    public sealed class PrecioGuardado
    {
        public int Moneda { get; set; }
        public string? Texto { get; set; }
        public int Valor { get; set; }
    }

    private static HttpClient CrearHttp()
    {
        var h = new HttpClient { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 20_000_000 };   // la wiki: con tope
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
        // Se recorre una foto bajo el cerrojo: la lectura de la cuenta puede estar añadiendo a la vez (antes: «Collection was modified»)
        KeyValuePair<int, Entrada>[] foto;
        lock (Cache) foto = Cache.ToArray();
        foreach (var (id, e) in foto)
        {
            // Las de versiones viejas (antes de la 0.3.7) no sabían leer «10 por 1» ni quitar ofertas retiradas: no se usan
            if (e.Version < VersionDatos) continue;
            if (e.Cajas.Count > 0) cat.ContenidoEn[id] = e.Cajas;
            if (e.Ventas.Count == 0) continue;
            cat.Vendedores[id] = e.Ventas.Select(v => v.AVenta()).ToList();
        }
    }

    /// <summary>¿Hace falta preguntar por este objeto? (no lo sabemos, o lo que sabemos es viejo).</summary>
    public static bool HaceFalta(int id) =>
        id > 0 && !FalloHoy(id) && (!Leer(id, out var e) || e!.Version < VersionDatos || DateTime.Now - e.Fecha > Validez);

    private static bool FalloHoy(int id) { lock (_fallidosHoy) return _fallidosHoy.Contains(id); }

    private static bool Leer(int id, out Entrada? e) { lock (Cache) return Cache.TryGetValue(id, out e); }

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
        // Los pagos con objetos («4 × Engranaje…») vienen por su nombre en inglés: solo durante la consulta, para no ocupar memoria
        // Fuera del hilo de la ventana: descomprimir y leer ~75.000 nombres en inglés la congelaba un momento en cada consulta
        var objetosEn = await Task.Run(() => ObjetosPorNombre(cat));

        int nuevos = 0;
        await Task.WhenAll(pendientes.Select(async id =>
        {
            await Turnos.WaitAsync();
            try
            {
                var ventas = await Pedir(id, objetosEn);
                // Si no tiene vendedor ni receta, ¿en qué cajas viene? (libros de recetas, cofres de premio…)
                var cajas = ventas.Count == 0 && !cat.RecetasDe.ContainsKey(id) ? await PedirCajas(id) : new List<int>();
                lock (Cache) Cache[id] = new Entrada { Version = VersionDatos, Fecha = DateTime.Now, Ventas = ventas, Cajas = cajas };
                if (ventas.Count > 0)
                {
                    var lista = ventas.Select(v => v.AVenta()).ToList();
                    cat.PonerVendedores(id, lista);
                    Interlocked.Increment(ref nuevos);
                }
                if (cajas.Count > 0)
                {
                    cat.PonerContenido(id, cajas);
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

    /// <summary>Nombre en inglés → id, solo de objetos que existen en la enciclopedia (vacío si aún no se descargaron).</summary>
    private static Dictionary<string, int> ObjetosPorNombre(Catalogo cat)
    {
        var r = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, nombre) in NombresIngles.Cargar() ?? new())
            if (nombre.Length > 0 && cat.Buscar(id) is not null) r.TryAdd(nombre, id);
        return r;
    }

    /// <summary>Lee una oferta de la wiki (internal para las pruebas). Null si ya no existe (histórica) o no se entiende su coste.</summary>
    internal static VentaGuardada? LeerOferta(JsonElement p, IReadOnlyDictionary<string, int> monedas, IReadOnlyDictionary<string, int> objetos)
    {
        if (p.TryGetProperty("Is historical", out var h) && h.ValueKind == JsonValueKind.Array && h.GetArrayLength() > 0
            && (h[0].ValueKind == JsonValueKind.True || h[0].ToString() is "t" or "true")) return null;
        var venta = new VentaGuardada
        {
            Vendedor = p.TryGetProperty("Has vendor", out var v) && v.GetArrayLength() > 0 ? v[0].GetProperty("fulltext").GetString() ?? "" : "",
        };
        if (p.TryGetProperty("Has item quantity", out var q) && q.ValueKind == JsonValueKind.Array && q.GetArrayLength() > 0
            && q[0].ValueKind == JsonValueKind.Number && q[0].GetDouble() > 1) venta.Cantidad = (int)q[0].GetDouble();
        if (p.TryGetProperty("Has item cost", out var costes))
            foreach (var c in costes.EnumerateArray())
            {
                try
                {
                    int valor = int.Parse(c.GetProperty("Has item value").GetProperty("item")[0].ToString().Replace(",", ""));
                    var moneda = c.GetProperty("Has item currency").GetProperty("item")[0].GetString() ?? "";
                    var pr = monedas.TryGetValue(moneda, out var mid) ? new Precio(mid, null, valor)
                        : objetos.TryGetValue(moneda, out var oid) ? new Precio(-oid, null, valor)
                        : Resolver(moneda, valor, monedas);   // 2.7: «Gold», «Laurels»… (antes, texto)
                    venta.Coste.Add(new PrecioGuardado { Moneda = pr.Moneda, Texto = pr.MonedaTexto, Valor = pr.Valor });
                }
                catch { /* un coste raro no invalida la venta */ }
            }
        return venta.Coste.Count > 0 ? venta : null;
    }

    private static async Task<List<VentaGuardada>> Pedir(int id, IReadOnlyDictionary<string, int> objetos)
    {
        var q = $"[[Sells item.Has game id::{id}]]|?Has vendor|?Has item cost|?Has item quantity|?Is historical|limit=20";
        var url = Wiki + "?action=ask&format=json&query=" + Uri.EscapeDataString(q);
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
        var lista = new List<VentaGuardada>();
        if (!doc.RootElement.GetProperty("query").TryGetProperty("results", out var res) || res.ValueKind != JsonValueKind.Object)
            return lista;
        foreach (var fila in res.EnumerateObject())
        {
            var venta = LeerOferta(fila.Value.GetProperty("printouts"), _monedasEn!, objetos);
            // El mismo precio en otro vendedor no aporta y dejaría fuera una oferta distinta
            if (venta is not null && lista.Count < 6 && !lista.Any(x => x.Cantidad == venta.Cantidad
                    && x.Coste.Select(c => (c.Moneda, c.Texto, c.Valor)).SequenceEqual(venta.Coste.Select(c => (c.Moneda, c.Texto, c.Valor)))))
                lista.Add(venta);
        }
        // Primero los que cobran solo en oro, luego los más simples.
        return lista.OrderBy(x => x.Coste.Count == 1 && x.Coste[0].Moneda == 1 ? 0 : 1).ThenBy(x => x.Coste.Count).ToList();
    }

    /// <summary>Las cajas que contienen un objeto, por su id de juego (la wiki guarda «Contains item» en cada caja).</summary>
    private static async Task<List<int>> PedirCajas(int id)
    {
        var q = $"[[Contains item.Has game id::{id}]]|limit=20";
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(Wiki + "?action=ask&format=json&query=" + Uri.EscapeDataString(q)));
        if (!doc.RootElement.GetProperty("query").TryGetProperty("results", out var res) || res.ValueKind != JsonValueKind.Object) return new();
        var paginas = res.EnumerateObject().Select(f => f.Name.Split('#')[0]).Distinct().Take(10).ToList();
        if (paginas.Count == 0) return new();
        var q2 = "[[" + string.Join("||", paginas) + "]]|?Has game id|limit=20";
        using var doc2 = JsonDocument.Parse(await Http.GetStringAsync(Wiki + "?action=ask&format=json&query=" + Uri.EscapeDataString(q2)));
        if (!doc2.RootElement.GetProperty("query").TryGetProperty("results", out var res2) || res2.ValueKind != JsonValueKind.Object) return new();
        return res2.EnumerateObject()
            .Select(f => f.Value.GetProperty("printouts").TryGetProperty("Has game id", out var g) && g.GetArrayLength() > 0 && g[0].ValueKind == JsonValueKind.Number ? g[0].GetInt32() : 0)
            .Where(x => x > 0 && x != id).Distinct().ToList();
    }

    /// <summary>
    /// 2.7: monedas que la wiki escribe de otra forma que la API («Gold», «Laurels», «Trade contract», «Tale of Dungeon Delving»…).
    /// Antes se guardaban como texto: su oro no se sumaba a lo que falta comprar ni se miraba si te alcanzaba la cartera.
    /// </summary>
    private static readonly Dictionary<string, int> Alias = new()
    {
        ["laurel"] = 3, ["badge of honor"] = 15, ["trade contract"] = 34, ["imperial favor"] = 68, ["tale of dungeon delving"] = 69,
        ["ascended shard of glory"] = 33, ["karma"] = 2, ["spirit shard"] = 23, ["coin"] = 1,
    };

    /// <summary>Un nombre de moneda en minúsculas y en singular, palabra a palabra («Tales of Dungeon Delving» → «tale of dungeon delving»).</summary>
    internal static string Normalizar(string nombre) =>
        string.Join(' ', nombre.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Length > 3 && p.EndsWith('s') && !p.EndsWith("ss") ? p[..^1] : p));

    /// <summary>
    /// 2.7: un coste que la wiki dejó como texto, con su moneda si se reconoce: «250 Gold» = 2.500.000 cobre, «50 Silver» = 5.000,
    /// «8 Laurels» = 8 laureles. Si no se reconoce, sigue como texto.
    /// </summary>
    public static Precio Resolver(string texto, int valor, IReadOnlyDictionary<string, int>? monedas = null)
    {
        var n = Normalizar(texto);
        if (n is "gold" or "gold coin") return new Precio(1, null, valor * 10_000);
        if (n is "silver" or "silver coin") return new Precio(1, null, valor * 100);
        if (n is "copper" or "copper coin") return new Precio(1, null, valor);
        if (monedas is not null)
            foreach (var (k, id) in monedas)
                if (Normalizar(k) == n) return new Precio(id, null, valor);
        return Alias.TryGetValue(n, out var a) ? new Precio(a, null, valor) : new Precio(0, texto, valor);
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
