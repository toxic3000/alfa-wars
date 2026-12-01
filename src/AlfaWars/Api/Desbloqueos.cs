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
    private static readonly HttpClient Http = HttpApi.Crear(40);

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
        if (r.Count == 0 && Guardada() is { } g)
        {
            // Plan B: la API no respondió — lo último que se leyó bien, con su fecha
            DeLaCopia = g.Fecha;
            _tuyos = g.Tuyos.ToDictionary(k => k.Key, k => k.Value.ToHashSet()); _ultimas = g.Categorias; _fecha = DateTime.Now;
            return g.Categorias;
        }
        DeLaCopia = null;
        // Una categoría que falló esta vez se toma de la copia guardada, si la hay: antes quedaba vacía y «Qué te falta» te
        // proponía comprar aspectos o minis que ya tienes (y la copia guardada se pisaba con menos categorías)
        if (r.Count < Categorias.Length && Guardada() is { } vieja)
            foreach (var c in Categorias.Where(c => !tuyos.ContainsKey(c.tuyo)))
            {
                if (vieja.Tuyos.TryGetValue(c.tuyo, out var ids)) tuyos[c.tuyo] = ids.ToHashSet();
                if (vieja.Categorias.FirstOrDefault(x => x.Nombre == c.nombre) is { } cat) r.Add(cat);
            }
        _tuyos = tuyos; _ultimas = r;
        // Si no se pudo leer nada, no se guarda 10 minutos: se reintenta la próxima vez (antes quedaba vacío 10 minutos)
        // 0.9.11: si no se leyó nada, se reintenta a los 2 minutos (antes en cada actualización: 17 peticiones fallidas por minuto sin el permiso «unlocks»)
        _fecha = r.Count > 0 ? DateTime.Now : DateTime.Now - TimeSpan.FromMinutes(8);
        if (r.Count > 0)
        {
            var copia = new Copia(DateTime.Now, r, tuyos.ToDictionary(k => k.Key, k => k.Value.ToList()));
            _ = Task.Run(() => { try { Datos.ArchivoSeguro.Escribir(RutaCopia, JsonSerializer.Serialize(copia)); } catch (Exception ex) { Registro.Escribir("coleccion.json: " + ex.Message); } });
        }
        return r;
    }

    /// <summary>Si lo que se enseña viene de la copia guardada (la API no respondió), de cuándo es.</summary>
    public static DateTime? DeLaCopia { get; private set; }

    private sealed record Copia(DateTime Fecha, List<CategoriaDesbloqueo> Categorias, Dictionary<string, List<int>> Tuyos);
    private static string RutaCopia => System.IO.Path.Combine(Guias.Rutas.Datos, "coleccion.json");

    /// <summary>Al cambiar o borrar la clave: la colección de la otra cuenta no se enseña como tuya.</summary>
    public static void Olvidar() { _ultimas = null; _tuyos = null; }
    private static Copia? Guardada() => Datos.ArchivoSeguro.Leer(RutaCopia, t => JsonSerializer.Deserialize<Copia>(t));

    /// <summary>Lo tuyo de una categoría (de la última lectura), p. ej. «account/skins».</summary>
    public static HashSet<int> Tuyos(string ruta) => _tuyos?.GetValueOrDefault(ruta) ?? new();

    /// <summary>¿Se sabe qué tienes de esta categoría? (si no se pudo leer, no se puede decir qué te falta)</summary>
    public static bool SeSabe(string ruta) => _tuyos?.ContainsKey(ruta) == true;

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
    private static Dictionary<int, Dictionary<int, (char tipo, int id)>>? _pasos;
    private static Dictionary<string, string>? _nombres;

    /// <summary>Nombre en español del aspecto («s») o la mini («m») que pide un paso de colección.</summary>
    public static string? Nombre(char tipo, int id)
    {
        if (_nombres is null) Comerciables();
        return _nombres?.GetValueOrDefault($"{tipo}{id}");
    }

    /// <summary>Si el paso <paramref name="indice"/> de la colección pide un aspecto («s») o una mini («m»), cuál.</summary>
    public static (char tipo, int id)? PasoDeColeccion(int logro, int indice)
    {
        if (_pasos is null) Comerciables();
        return _pasos?.GetValueOrDefault(logro)?.TryGetValue(indice, out var p) == true ? p : null;
    }

    /// <summary>Para las pruebas: pasos de colección que piden un aspecto o una mini.</summary>
    internal static void PonerPasos(Dictionary<int, Dictionary<int, (char, int)>>? pasos, Dictionary<string, Dictionary<int, int[]>>? tablas)
    { _pasos = pasos; _comerciables = tablas; _nombres = pasos is null ? null : new(); }

    /// <summary>Objetos que dan un aspecto o una mini: primero los que se venden en el Bazar, luego los ligados.</summary>
    public static (int[] comerciables, int[] ligados) ObjetosQueDan(char tipo, int id)
    {
        var t = Comerciables();
        string c = tipo == 's' ? "aspectos" : "minis";
        return (t.GetValueOrDefault(c)?.GetValueOrDefault(id) ?? Array.Empty<int>(), t.GetValueOrDefault(c + "_ligados")?.GetValueOrDefault(id) ?? Array.Empty<int>());
    }

    /// <summary>Qué objetos comerciables dan cada aspecto, mini y tinte (contenido/desbloqueos.json). Se lee solo al usarlo.</summary>
    public static Dictionary<string, Dictionary<int, int[]>> Comerciables(string? ruta = null)
    {
        if (_comerciables is not null && ruta is null) return _comerciables;
        var r = new Dictionary<string, Dictionary<int, int[]>>();
        var f = ruta ?? System.IO.Path.Combine(Guias.Rutas.GuiasIncluidas, "desbloqueos.json");
        try
        {
            using var doc = JsonDocument.Parse(System.IO.File.ReadAllBytes(f));
            foreach (var cat in new[] { "aspectos", "minis", "tintes", "aspectos_ligados", "minis_ligados" })
                if (doc.RootElement.TryGetProperty(cat, out var c))
                    r[cat] = c.EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => p.Value.EnumerateArray().Select(x => x.GetInt32()).ToArray());
            // Pasos de colección que piden un aspecto («s») o una mini («m»): logro → (índice del paso → id)
            if (ruta is null && doc.RootElement.TryGetProperty("nombres", out var nom))
                _nombres = nom.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "");
            if (ruta is null && doc.RootElement.TryGetProperty("pasos", out var pasos))
                _pasos = pasos.EnumerateObject().ToDictionary(p => int.Parse(p.Name),
                    p => p.Value.EnumerateArray().ToDictionary(x => x[0].GetInt32(), x => (x[1].GetString() == "s" ? 's' : 'm', x[2].GetInt32())));
        }
        catch (Exception ex) { Registro.Escribir("desbloqueos.json: " + ex.Message); }
        if (ruta is null) _comerciables = r;
        return r;
    }

    /// <summary>
    /// Qué objetos desbloquean cada novedad o cartero: la API lo dice en cada uno («unlock_item» / «unlock_items»).
    /// </summary>
    public static async Task<Dictionary<int, int[]>> TablaDeLaApi(string ruta, string campo)
    {
        using var doc = JsonDocument.Parse(await Http.GetStringAsync($"{ruta}?ids=all"));
        return LeerTabla(doc.RootElement, campo);
    }

    internal static Dictionary<int, int[]> LeerTabla(JsonElement lista, string campo) => lista.EnumerateArray()
        .Where(x => x.TryGetProperty("id", out _))
        .ToDictionary(x => x.GetProperty("id").GetInt32(), x => x.TryGetProperty(campo, out var u) && u.ValueKind == JsonValueKind.Array
            ? u.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.Number).Select(i => i.GetInt32()).ToArray() : Array.Empty<int>());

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
            // Lo ligado y guardado sí cuenta (un arma de un cofre de logro, nunca equipada): antes se descartaba por «no se vende»
            bool guardado = (c.Ubicaciones.GetValueOrDefault(id) ?? new()).Any(l => !l.lugar.EndsWith(DatosCuenta.Puesto) && !l.lugar.EndsWith(DatosCuenta.Engarzado) && l.lugar != DatosCuenta.Armeria && l.lugar != DatosCuenta.Entrega);   // 0.9.16: ni lo engarzado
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
