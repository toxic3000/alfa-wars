using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using AlfaWars.Guias;

namespace AlfaWars.Datos;

public sealed record Objeto(int Id, string Nombre, string Tipo, string Rareza, int Nivel, string Icono, bool Ligado, string Descripcion = "");
public sealed record Ingrediente(int Id, int Cantidad);
public sealed record Receta(int Id, int Salida, int Cantidad, string[] Disciplinas, int Nivel, Ingrediente[] Ingredientes, bool Forja = false, string? Nota = null);
public sealed record Pedido(int Id, string Texto);
/// <summary>Logro o colección. <see cref="Pedidos"/> son sus pasos (bits), en orden: objeto a conseguir (Id) o solo texto (Id 0).</summary>
public sealed record Logro(int Id, string Nombre, string Descripcion, int[] Recompensas, Pedido[] Pedidos, int Pasos);

/// <summary>Enciclopedia completa de GW2 (objetos, recetas y logros) descargada de la API oficial y guardada en caché.</summary>
public sealed class Catalogo
{
    public const int VersionCache = 3;
    public int Version { get; set; } = VersionCache;
    public DateTime Fecha { get; set; }
    public string Idioma { get; set; } = "es";
    public List<Objeto> Objetos { get; set; } = new();
    public List<Receta> Recetas { get; set; } = new();
    public List<Logro> Logros { get; set; } = new();

    [JsonIgnore] public Dictionary<int, Objeto> PorId { get; private set; } = new();
    [JsonIgnore] public Dictionary<int, List<Receta>> RecetasDe { get; private set; } = new();
    [JsonIgnore] public Dictionary<int, List<Logro>> LogrosQueDan { get; private set; } = new();
    [JsonIgnore] public Dictionary<int, string> Fuentes { get; private set; } = new();

    public Objeto? Buscar(int id) => PorId.GetValueOrDefault(id);

    /// <summary>Cofres que son premio de un logro, con su descripción en minúsculas.</summary>
    [JsonIgnore] public List<(string desc, Objeto cofre, Logro logro)> CofresDePremio { get; private set; } = new();
    private static readonly Dictionary<string, Objeto> SinNombre = new();
    [JsonIgnore] public Dictionary<string, Objeto> PorNombre { get; private set; } = SinNombre;

    private static string Limpiar(string? s)
    {
        var t = System.Text.RegularExpressions.Regex.Replace(s ?? "", "<[^>]+>", "").Trim();
        return t.Length > 240 ? t[..240] : t;
    }

    private void Indexar()
    {
        PorId = Objetos.GroupBy(o => o.Id).ToDictionary(g => g.Key, g => g.First());
        CargarForja();
        RecetasDe = Recetas.GroupBy(r => r.Salida).ToDictionary(g => g.Key, g => g.ToList());
        LogrosQueDan = new();
        foreach (var l in Logros)
            foreach (var id in l.Recompensas)
                (LogrosQueDan.TryGetValue(id, out var lista) ? lista : LogrosQueDan[id] = new()).Add(l);
        CofresDePremio = LogrosQueDan
            .Select(k => (o: Buscar(k.Key), l: k.Value[0]))
            .Where(x => x.o is { Tipo: "Container" } && x.o.Descripcion.Length > 0)
            .Select(x => (x.o!.Descripcion.ToLowerInvariant(), x.o!, x.l)).ToList();
        PorNombre = Objetos.Where(o => o.Nombre.Length > 0)
            .GroupBy(o => o.Nombre.ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First());
    }

    private void CargarForja()
    {
        Recetas.RemoveAll(r => r.Forja);
        var ruta = Path.Combine(Rutas.GuiasIncluidas, "forja.json");
        if (!File.Exists(ruta)) return;
        using var doc = JsonDocument.Parse(File.ReadAllText(ruta),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        foreach (var r in doc.RootElement.GetProperty("recetas").EnumerateArray())
        {
            var ing = r.GetProperty("ingredientes").EnumerateArray()
                .Select(i => new Ingrediente(i[0].GetInt32(), i[1].GetInt32())).ToArray();
            Recetas.Add(new Receta(0, r.GetProperty("salida").GetInt32(), 1, new[] { "Forja Mística" }, 0, ing, true,
                r.TryGetProperty("nota", out var n) ? n.GetString() : null));
        }
        Fuentes = doc.RootElement.GetProperty("fuentes").EnumerateObject()
            .ToDictionary(p => int.Parse(p.Name), p => p.Value.GetString() ?? "");
    }

    // ---------- caché ----------

    private static string RutaCache => Path.Combine(Rutas.Datos, "catalogo-es.json.gz");
    public static bool HayCache => File.Exists(RutaCache);

    public static Catalogo? CargarCache()
    {
        try
        {
            using var f = File.OpenRead(RutaCache);
            using var gz = new GZipStream(f, CompressionMode.Decompress);
            var c = JsonSerializer.Deserialize<Catalogo>(gz);
            if (c is null || c.Version != VersionCache) return null;
            c.Indexar();
            return c;
        }
        catch { return null; }
    }

    private void Guardar()
    {
        using var f = File.Create(RutaCache);
        using var gz = new GZipStream(f, CompressionLevel.Optimal);
        JsonSerializer.Serialize(gz, this);
    }

    // ---------- descarga ----------

    private static readonly HttpClient Http = new(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All })
        { BaseAddress = new Uri("https://api.guildwars2.com/v2/"), Timeout = TimeSpan.FromSeconds(60),
          DefaultRequestHeaders = { { "X-Schema-Version", "2022-03-23T19:00:00.000Z" } } };

    /// <summary>Descarga toda la enciclopedia (unas 500 peticiones; un par de minutos la primera vez).</summary>
    public static async Task<Catalogo> Descargar(IProgress<(string fase, double avance)> progreso, CancellationToken ct = default)
    {
        var c = new Catalogo { Fecha = DateTime.Now };

        await Paginar("items?lang=es", "Objetos", progreso, ct, e =>
        {
            var flags = e.TryGetProperty("flags", out var f) ? f.EnumerateArray().Select(x => x.GetString()).ToHashSet() : new();
            c.Objetos.Add(new Objeto(e.GetProperty("id").GetInt32(), e.GetProperty("name").GetString() ?? "",
                e.GetProperty("type").GetString() ?? "", e.GetProperty("rarity").GetString() ?? "",
                e.GetProperty("level").GetInt32(), e.TryGetProperty("icon", out var ic) ? ic.GetString() ?? "" : "",
                flags.Contains("AccountBound") || flags.Contains("SoulbindOnAcquire"),
                // La descripción solo hace falta para seguir pistas ("Contiene…", "Reciclado de…")
                (e.GetProperty("type").GetString() == "Container" || flags.Contains("AccountBound")) && e.TryGetProperty("description", out var de)
                    ? Limpiar(de.GetString()) : ""));
        });

        await Paginar("recipes", "Recetas", progreso, ct, e =>
        {
            var ing = e.GetProperty("ingredients").EnumerateArray()
                .Where(i => !i.TryGetProperty("type", out var t) || t.GetString() == "Item")
                .Select(i => new Ingrediente(i.GetProperty("id").GetInt32(), i.GetProperty("count").GetInt32())).ToArray();
            c.Recetas.Add(new Receta(e.GetProperty("id").GetInt32(), e.GetProperty("output_item_id").GetInt32(),
                e.GetProperty("output_item_count").GetInt32(),
                e.GetProperty("disciplines").EnumerateArray().Select(d => d.GetString()!).ToArray(),
                e.GetProperty("min_rating").GetInt32(), ing));
        });

        await Paginar("achievements?lang=es", "Logros y colecciones", progreso, ct, e =>
        {
            var premios = e.TryGetProperty("rewards", out var r)
                ? r.EnumerateArray().Where(x => x.GetProperty("type").GetString() == "Item").Select(x => x.GetProperty("id").GetInt32()).ToArray()
                : Array.Empty<int>();
            var bits = e.TryGetProperty("bits", out var b) ? b.EnumerateArray().ToList() : new();
            var pedidos = bits.Select(x => new Pedido(
                x.TryGetProperty("type", out var t) && t.GetString() == "Item" && x.TryGetProperty("id", out var bid) ? bid.GetInt32() : 0,
                x.TryGetProperty("text", out var tx) ? tx.GetString() ?? "" : "")).ToArray();
            int pasos = e.TryGetProperty("tiers", out var tiers) && tiers.GetArrayLength() > 0 ? tiers[tiers.GetArrayLength() - 1].GetProperty("count").GetInt32() : bits.Count;
            c.Logros.Add(new Logro(e.GetProperty("id").GetInt32(), e.GetProperty("name").GetString() ?? "",
                e.TryGetProperty("requirement", out var rq) ? rq.GetString() ?? "" : "", premios, pedidos, pasos));
        });

        progreso.Report(("Guardando", 1));
        c.Guardar();
        c.Indexar();
        return c;
    }

    private static async Task Paginar(string ruta, string fase, IProgress<(string, double)> progreso, CancellationToken ct, Action<JsonElement> leer)
    {
        var sep = ruta.Contains('?') ? '&' : '?';
        var (doc0, paginas) = await Pedir($"{ruta}{sep}page_size=200&page=0", ct);
        int total = int.Parse(paginas);
        using (doc0) foreach (var e in doc0.RootElement.EnumerateArray()) leer(e);
        progreso.Report((fase, 1.0 / total));
        int hechas = 1;
        var bloqueo = new object();
        await Parallel.ForEachAsync(Enumerable.Range(1, total - 1), new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct },
            async (p, t) =>
            {
                var (doc, _) = await Pedir($"{ruta}{sep}page_size=200&page={p}", t);
                using (doc)
                    lock (bloqueo)
                    {
                        foreach (var e in doc.RootElement.EnumerateArray()) leer(e);
                        progreso.Report((fase, ++hechas / (double)total));
                    }
            });
    }

    private static async Task<(JsonDocument doc, string paginas)> Pedir(string ruta, CancellationToken ct)
    {
        for (int intento = 0; ; intento++)
        {
            using var res = await Http.GetAsync(ruta, ct);
            if ((res.StatusCode == HttpStatusCode.TooManyRequests || (int)res.StatusCode >= 500) && intento < 6)
            {
                await Task.Delay(2000 * (intento + 1), ct);
                continue;
            }
            res.EnsureSuccessStatusCode();
            var paginas = res.Headers.TryGetValues("X-Page-Total", out var v) ? v.First() : "1";
            return (JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)), paginas);
        }
    }

    /// <summary>Precio de compra (mejor oferta) y de venta (más barato) de un objeto, o null si no se vende.</summary>
    public static async Task<(int compra, int venta)?> Precio(int id)
    {
        try
        {
            var (doc, _) = await Pedir($"commerce/prices/{id}", default);
            using (doc)
                return (doc.RootElement.GetProperty("buys").GetProperty("unit_price").GetInt32(),
                        doc.RootElement.GetProperty("sells").GetProperty("unit_price").GetInt32());
        }
        catch { return null; }
    }

    /// <summary>Descripción del objeto en español, pedida a la API al abrir su ficha.</summary>
    public static async Task<string> Descripcion(int id)
    {
        try
        {
            var (doc, _) = await Pedir($"items/{id}?lang=es", default);
            using (doc)
                return doc.RootElement.TryGetProperty("description", out var d) ? Limpiar(d.GetString()) : "";
        }
        catch { return ""; }
    }

    /// <summary>Precios de venta inmediata en el bazar (cobre) para una lista de objetos.</summary>
    public static async Task<Dictionary<int, int>> Precios(IEnumerable<int> ids)
    {
        var r = new Dictionary<int, int>();
        foreach (var lote in ids.Distinct().Chunk(150))
        {
            try
            {
                var (doc, _) = await Pedir("commerce/prices?ids=" + string.Join(',', lote), default);
                using (doc)
                    foreach (var p in doc.RootElement.EnumerateArray())
                    {
                        int compra = p.GetProperty("sells").GetProperty("unit_price").GetInt32();
                        if (compra > 0) r[p.GetProperty("id").GetInt32()] = compra;
                    }
            }
            catch { /* objetos que no se venden devuelven 404 */ }
        }
        return r;
    }
}
