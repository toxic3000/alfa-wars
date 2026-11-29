using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace AlfaWars.Api;

/// <summary>Una categoría de desbloqueos de la cuenta: cuántos tienes de cuántos hay en el juego.</summary>
public sealed record CategoriaDesbloqueo(string Nombre, int Tienes, int Total)
{
    public double Parte => Total == 0 ? 0 : Tienes / (double)Total;
}

/// <summary>Un objeto que ya tienes y que desbloquea algo que aún no tienes (aspecto, mini, tinte o receta).</summary>
public sealed record PorDesbloquear(int Objeto, string Nombre, string Que, string Donde);

/// <summary>
/// Lo que la cuenta tiene desbloqueado (permiso «unlocks»): aspectos, minis, tintes, monturas, alas, remates…
/// Se pide solo al abrir la pestaña Cuenta (no cada minuto): son unas 30 consultas pequeñas, en paralelo.
/// </summary>
public static class Desbloqueos
{
    private static readonly HttpClient Http = new() { BaseAddress = new Uri("https://api.guildwars2.com/v2/"), Timeout = TimeSpan.FromSeconds(40) };

    /// <summary>(nombre, lo tuyo, todos los del juego).</summary>
    internal static readonly (string nombre, string tuyo, string todos)[] Categorias =
    {
        ("Aspectos", "account/skins", "skins"),
        ("Minis", "account/minis", "minis"),
        ("Tintes", "account/dyes", "colors"),
        ("Monturas", "account/mounts/types", "mounts/types"),
        ("Aspectos de montura", "account/mounts/skins", "mounts/skins"),
        ("Alas de planeador", "account/gliders", "gliders"),
        ("Remates", "account/finishers", "finishers"),
        ("Novedades", "account/novelties", "novelties"),
        ("Atuendos", "account/outfits", "outfits"),
        ("Títulos", "account/titles", "titles"),
        ("Carteros", "account/mailcarriers", "mailcarriers"),
        ("Esquifes", "account/skiffs", "skiffs"),
        ("Gestos", "account/emotes", "emotes"),
        ("Decoraciones de la heredad", "account/homestead/decorations", "homestead/decorations"),
        ("Armería legendaria", "account/legendaryarmory", "legendaryarmory"),
    };

    private static List<CategoriaDesbloqueo>? _ultimas;
    private static Dictionary<string, HashSet<int>>? _tuyos;
    private static DateTime _fecha;

    /// <summary>Las categorías (se recuerdan 10 minutos). Las que fallan no salen.</summary>
    public static async Task<List<CategoriaDesbloqueo>> Leer(string clave, bool forzar = false)
    {
        if (!forzar && _ultimas is not null && DateTime.Now - _fecha < TimeSpan.FromMinutes(10)) return _ultimas;
        var tuyos = new Dictionary<string, HashSet<int>>();
        var tareas = Categorias.Select(async c =>
        {
            try
            {
                var mios = await Ids(c.tuyo, clave);
                var todos = await Ids(c.todos, null);
                lock (tuyos) tuyos[c.tuyo] = mios.numeros;
                return new CategoriaDesbloqueo(c.nombre, mios.total, todos.total);
            }
            catch (Exception ex) { Registro.Escribir($"Desbloqueos ({c.tuyo}): {ex.Message}"); return null; }
        });
        var r = (await Task.WhenAll(tareas)).OfType<CategoriaDesbloqueo>().ToList();
        _tuyos = tuyos; _ultimas = r; _fecha = DateTime.Now;
        return r;
    }

    /// <summary>Lo tuyo de una categoría (de la última lectura), p. ej. «account/skins».</summary>
    public static HashSet<int> Tuyos(string ruta) => _tuyos?.GetValueOrDefault(ruta) ?? new();

    private static async Task<(int total, HashSet<int> numeros)> Ids(string ruta, string? clave)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, ruta);
        if (clave is not null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
        using var res = await Http.SendAsync(req);
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var lista = doc.RootElement.EnumerateArray().ToList();
        // Unas listas son ids sueltos, otras objetos con «id» (remates, decoraciones) y otras textos (monturas, gestos)
        var numeros = lista.Select(x => x.ValueKind == JsonValueKind.Number ? x.GetInt32()
                : x.ValueKind == JsonValueKind.Object && x.TryGetProperty("id", out var i) && i.ValueKind == JsonValueKind.Number ? i.GetInt32() : 0)
            .Where(x => x != 0).ToHashSet();
        return (lista.Count, numeros);
    }

    // ---------------- lo que te falta y se compra barato ----------------

    /// <summary>Lo que te falta y se puede comprar en el Bazar: el objeto más barato que lo da y su precio (compra al instante).</summary>
    public sealed record Barato(string Categoria, int Desbloqueo, int Objeto, int Precio);

    private static Dictionary<string, Dictionary<int, int[]>>? _comerciables;

    /// <summary>Qué objetos comerciables dan cada aspecto, mini y tinte (contenido/desbloqueos.json). Se lee solo al usarlo.</summary>
    public static Dictionary<string, Dictionary<int, int[]>> Comerciables(string? ruta = null)
    {
        if (_comerciables is not null && ruta is null) return _comerciables;
        var r = new Dictionary<string, Dictionary<int, int[]>>();
        var f = ruta ?? System.IO.Path.Combine(Guias.Rutas.GuiasIncluidas, "desbloqueos.json");
        try
        {
            using var doc = JsonDocument.Parse(System.IO.File.ReadAllBytes(f));
            foreach (var cat in new[] { "aspectos", "minis", "tintes" })
                r[cat] = doc.RootElement.GetProperty(cat).EnumerateObject()
                    .ToDictionary(p => int.Parse(p.Name), p => p.Value.EnumerateArray().Select(x => x.GetInt32()).ToArray());
        }
        catch (Exception ex) { Registro.Escribir("desbloqueos.json: " + ex.Message); }
        if (ruta is null) _comerciables = r;
        return r;
    }

    /// <summary>
    /// Para cada cosa que te falta (aspecto, mini o tinte) y se vende en el Bazar, el objeto más barato que la da.
    /// <paramref name="precios"/>: precio de compra al instante (venta más barata) por objeto. Ordenado de más barato a más caro.
    /// </summary>
    public static List<Barato> MasBaratos(string categoria, Dictionary<int, int[]> tabla, HashSet<int> tuyos, IReadOnlyDictionary<int, int> precios) =>
        tabla.Where(kv => !tuyos.Contains(kv.Key))
            .Select(kv => kv.Value.Where(o => precios.GetValueOrDefault(o) > 0).Select(o => (o, p: precios[o])).OrderBy(x => x.p).FirstOrDefault() is { o: > 0 } mejor
                ? new Barato(categoria, kv.Key, mejor.o, mejor.p) : null)
            .OfType<Barato>().OrderBy(b => b.Precio).ToList();

    /// <summary>
    /// Objetos que tienes y desbloquean algo que aún no tienes. <paramref name="detalles"/>: los detalles de la API de esos objetos
    /// (los de la pestaña Personajes, guardados en el PC).
    /// </summary>
    public static List<PorDesbloquear> QueDesbloquear(DatosCuenta c, IReadOnlyDictionary<int, JsonElement> detalles,
        HashSet<int> aspectos, HashSet<int> minis, HashSet<int> tintes)
    {
        var r = new List<PorDesbloquear>();
        foreach (var id in c.Objetos.Keys)
        {
            if (!detalles.TryGetValue(id, out var e)) continue;
            var nombre = e.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            var donde = string.Join(" · ", (c.Ubicaciones.GetValueOrDefault(id) ?? new()).Select(l => l.lugar));
            string? que = null;
            // Aspectos: solo armas, armaduras y espaldas guardadas (lo puesto ya lo desbloqueó o lleva otro aspecto encima; las bolsas no van al armario)
            bool guardado = (c.Ubicaciones.GetValueOrDefault(id) ?? new()).Any(l => !DatosCuenta.NoSeVende(l.lugar));
            bool conArmario = e.TryGetProperty("type", out var tp) && tp.GetString() is "Weapon" or "Armor" or "Back";
            if (aspectos.Count > 0 && guardado && conArmario && e.TryGetProperty("default_skin", out var sk) && sk.ValueKind == JsonValueKind.Number && !aspectos.Contains(sk.GetInt32()))
                que = "un aspecto nuevo para tu armario (equípalo un momento)";
            else if (e.TryGetProperty("details", out var d))
            {
                if (minis.Count > 0 && d.TryGetProperty("minipet_id", out var mp) && !minis.Contains(mp.GetInt32())) que = "una mini nueva";
                else if (tintes.Count > 0 && d.TryGetProperty("color_id", out var ci) && !tintes.Contains(ci.GetInt32())) que = "un tinte nuevo";
                else if (c.RecetasConocidas is { } rc && d.TryGetProperty("unlock_type", out var ut) && ut.GetString() == "CraftingRecipe"
                         && d.TryGetProperty("recipe_id", out var ri) && !rc.Contains(ri.GetInt32())) que = "una receta que aún no conoces";
            }
            if (que is not null) r.Add(new PorDesbloquear(id, nombre, que, donde));
        }
        return r.OrderBy(x => x.Que).ThenBy(x => x.Nombre).ToList();
    }
}
