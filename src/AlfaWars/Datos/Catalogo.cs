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
public sealed record Receta(int Id, int Salida, int Cantidad, string[] Disciplinas, int Nivel, Ingrediente[] Ingredientes, bool Forja = false, string? Nota = null, bool Revisada = false);
/// <summary>Un precio de vendedor: moneda (id &gt; 0), objeto que se entrega (id &lt; 0) o nombre si no se conoce.</summary>
public sealed record Precio(int Moneda, string? MonedaTexto, int Valor);
/// <summary>
/// Lo que vende un vendedor de la wiki. <see cref="Cantidad"/> es lo que se recibe en cada compra
/// («10 por 1»: una caja de marcas de gran maestro da 10 esquirlas).
/// </summary>
public sealed record Venta(string Vendedor, Precio[] Coste, int Cantidad = 1)
{
    /// <summary>Precio en oro (cobre) de cada unidad si solo se paga en oro; -1 si no.</summary>
    public int Oro => Coste.Length == 1 && Coste[0].Moneda == 1 ? (Coste[0].Valor + Math.Max(1, Cantidad) - 1) / Math.Max(1, Cantidad) : -1;
    /// <summary>Cuántas compras hacen falta para tener <paramref name="unidades"/>.</summary>
    public int Compras(int unidades) => (unidades + Math.Max(1, Cantidad) - 1) / Math.Max(1, Cantidad);
}
public sealed record Pedido(int Id, string Texto);
/// <summary>Logro o colección. <see cref="Pedidos"/> son sus pasos (bits), en orden: objeto a conseguir (Id) o solo texto (Id 0).</summary>
public sealed record Logro(int Id, string Nombre, string Descripcion, int[] Recompensas, Pedido[] Pedidos, int Pasos,
    string Texto = "", string Tipo = "", string[]? Flags = null, int[]? Niveles = null, int[]? PuntosNivel = null,
    string Icono = "", int[]? Previos = null, string[]? OtrosPremios = null)
{
    /// <summary>Puntos de logro que da completarlo entero.</summary>
    public int Puntos => PuntosNivel?.Sum() ?? 0;
    public bool Coleccion => Tipo == "ItemSet";
    public bool Repetible => Flags?.Contains("Repeatable") == true;
    public bool Oculto => Flags?.Contains("Hidden") == true;
    public bool Diario => Flags?.Contains("Daily") == true || Flags?.Contains("Weekly") == true || Flags?.Contains("Monthly") == true;

    /// <summary>El requisito con la cifra puesta: la API deja un hueco («Mata a  sierpes») donde va el número del último nivel.</summary>
    public string Requisito => Niveles is { Length: > 0 } n && Descripcion.Contains("  ")
        ? Descripcion.Replace("  ", $" {n[^1]:N0} ") : Descripcion;
}

/// <summary>Categoría de logros (p. ej. «Amanecer», «Explorador») y el grupo al que pertenece.</summary>
public sealed record CategoriaLogro(int Id, string Nombre, string Descripcion, string Icono, int Orden, int[] Logros, string Grupo = "");
public sealed record GrupoLogro(string Id, string Nombre, int Orden, int[] Categorias);

/// <summary>Enciclopedia completa de GW2 (objetos, recetas y logros) descargada de la API oficial y guardada en caché.</summary>
public sealed class Catalogo
{
    public const int VersionCache = 4;
    public int Version { get; set; } = VersionCache;
    public DateTime Fecha { get; set; }
    public string Idioma { get; set; } = "es";
    public List<Objeto> Objetos { get; set; } = new();
    public List<Receta> Recetas { get; set; } = new();
    public List<Logro> Logros { get; set; } = new();
    public List<CategoriaLogro> Categorias { get; set; } = new();
    public List<GrupoLogro> Grupos { get; set; } = new();

    [JsonIgnore] public Dictionary<int, Logro> LogroPorId { get; private set; } = new();
    [JsonIgnore] public Dictionary<int, CategoriaLogro> CategoriaDe { get; private set; } = new();

    [JsonIgnore] public Dictionary<int, Objeto> PorId { get; private set; } = new();
    [JsonIgnore] public Dictionary<int, List<Receta>> RecetasDe { get; private set; } = new();
    [JsonIgnore] public Dictionary<int, List<Logro>> LogrosQueDan { get; private set; } = new();
    [JsonIgnore] public Dictionary<int, string> Fuentes { get; private set; } = new();
    /// <summary>Id de receta → la hoja de receta («Receta: …») que la enseña (de la API, ver tools/extraer_recetas.py).</summary>
    [JsonIgnore] public Dictionary<int, int> HojaDeReceta { get; private set; } = new();
    /// <summary>Recetas que no se aprenden solas ni con hoja: se descubren en la estación de artesanía.</summary>
    [JsonIgnore] public HashSet<int> RecetasPorDescubrir { get; private set; } = new();
    /// <summary>Id de objeto → cajas (cofres, libros de recetas…) en las que viene (de la wiki, a demanda).</summary>
    [JsonIgnore] public Dictionary<int, List<int>> ContenidoEn { get; private set; } = new();
    /// <summary>Id de objeto → lo que cuesta en vendedores (de la wiki).</summary>
    [JsonIgnore] public Dictionary<int, List<Venta>> Vendedores { get; private set; } = new();

    private readonly object _escritura = new();

    /// <summary>
    /// Añade lo que se averigua con la app abierta (vendedores y cajas de la wiki) haciendo una copia y cambiándola entera.
    /// Las rutas se calculan en otros hilos leyendo estos diccionarios: antes se escribía en el mismo diccionario mientras se leía
    /// y «Termínalas comprando» o las sugerencias podían fallar o quedarse en «Calculando…».
    /// </summary>
    internal void PonerVendedores(int id, List<Venta> ventas) { lock (_escritura) Vendedores = new Dictionary<int, List<Venta>>(Vendedores) { [id] = ventas }; }
    internal void PonerContenido(int id, List<int> cajas) { lock (_escritura) ContenidoEn = new Dictionary<int, List<int>>(ContenidoEn) { [id] = cajas }; }
    [JsonIgnore] public string FechaWiki { get; private set; } = "";
    [JsonIgnore] public int RecetasForja => Recetas.Count(r => r.Forja);
    /// <summary>Id de ingrediente → objetos que se fabrican con él (para «¿para qué sirve?»).</summary>
    [JsonIgnore] public Dictionary<int, List<int>> SeUsaPara { get; private set; } = new();

    public Objeto? Buscar(int id) => PorId.GetValueOrDefault(id);

    /// <summary>Cofres que son premio de un logro, con su descripción en minúsculas.</summary>
    [JsonIgnore] public List<(string desc, Objeto cofre, Logro logro)> CofresDePremio { get; private set; } = new();
    private static readonly Dictionary<string, Objeto> SinNombre = new();
    [JsonIgnore] public Dictionary<string, Objeto> PorNombre { get; private set; } = SinNombre;

    /// <summary>
    /// 0.9.6: el texto del juego sin sus marcas («&lt;c=@reminder&gt;…&lt;/c&gt;», «&lt;br&gt;»). Antes salían tal cual en la descripción de muchos logros.
    /// </summary>
    public static string SinMarcas(string? s) =>
        System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(s ?? "", @"<br\s*/?>", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "<[^>]+>", "").Trim();

    private static string Limpiar(string? s)
    {
        var t = System.Text.RegularExpressions.Regex.Replace(s ?? "", "<[^>]+>", "").Trim();
        return t.Length > 240 ? t[..240] : t;
    }

    /// <summary>Construye los índices (internal para las pruebas).</summary>
    internal void Indexar()
    {
        // Tipo, rareza, icono, nombre y descripción se repiten miles de veces (74.500 objetos, 22.300 iconos distintos):
        // se guarda una sola copia de cada texto y todos los objetos la comparten.
        var textos = new Dictionary<string, string>(StringComparer.Ordinal);
        string Uno(string s) => s.Length == 0 ? "" : textos.TryGetValue(s, out var x) ? x : textos[s] = s;
        Objetos = Objetos.Select(o => o with { Tipo = Uno(o.Tipo), Rareza = Uno(o.Rareza), Icono = Uno(o.Icono), Nombre = Uno(o.Nombre), Descripcion = Uno(o.Descripcion) }).ToList();
        Logros = Logros.Select(l => l with { Descripcion = Uno(l.Descripcion) }).ToList();
        textos = null!;
        PorId = Objetos.GroupBy(o => o.Id).ToDictionary(g => g.Key, g => g.First());
        CargarForja();
        CargarRecetasAprender();
        VendedoresWiki.Aplicar(this);   // lo ya consultado a demanda manda sobre los datos incluidos
        RecetasDe = Recetas.GroupBy(r => r.Salida).ToDictionary(g => g.Key, g => g.ToList());
        LogroPorId = Logros.GroupBy(l => l.Id).ToDictionary(g => g.Key, g => g.First());
        CategoriaDe = new();
        foreach (var cat in Categorias)
            foreach (var l in cat.Logros) CategoriaDe.TryAdd(l, cat);
        SeUsaPara = Recetas.SelectMany(r => r.Ingredientes.Select(i => (i.Id, r.Salida)))
            .GroupBy(x => x.Item1).ToDictionary(g => g.Key, g => g.Select(x => x.Item2).Distinct().ToList());
        LogrosQueDan = new();
        foreach (var l in Logros)
            foreach (var id in l.Recompensas)
                (LogrosQueDan.TryGetValue(id, out var lista) ? lista : LogrosQueDan[id] = new()).Add(l);
        CofresDePremio = LogrosQueDan
            .Select(k => (o: Buscar(k.Key), l: k.Value[0]))
            .Where(x => x.o is { Tipo: "Container" } && x.o.Descripcion.Length > 0)
            .Select(x => (x.o!.Descripcion.ToLowerInvariant(), x.o!, x.l)).ToList();
        // Sin copiar los 74.500 nombres en minúsculas: el diccionario ya compara sin mayúsculas
        PorNombre = new Dictionary<string, Objeto>(StringComparer.OrdinalIgnoreCase);
        foreach (var o in Objetos) if (o.Nombre.Length > 0) PorNombre.TryAdd(o.Nombre, o);
    }

    /// <summary>Qué hoja enseña cada receta y cuáles se descubren (contenido/recetas-aprender.json).</summary>
    private void CargarRecetasAprender()
    {
        var ruta = Path.Combine(Rutas.GuiasIncluidas, "recetas-aprender.json");
        if (!File.Exists(ruta)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(ruta), OpcionesJson);
            HojaDeReceta = doc.RootElement.GetProperty("hojas").EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => p.Value.GetInt32());
            RecetasPorDescubrir = doc.RootElement.GetProperty("descubrir").EnumerateArray().Select(x => x.GetInt32()).ToHashSet();
        }
        catch (Exception ex) { Api.Registro.Escribir("recetas-aprender.json: " + ex.Message); }
    }

    /// <summary>Para las pruebas: qué hoja enseña cada receta y cuáles se descubren.</summary>
    internal void PonerRecetasAprender(Dictionary<int, int> hojas, IEnumerable<int> descubrir) { HojaDeReceta = hojas; RecetasPorDescubrir = descubrir.ToHashSet(); }

    private static readonly JsonDocumentOptions OpcionesJson = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>Recetas de la Forja: primero las revisadas a mano (forja.json); luego las de la wiki para el resto.</summary>
    private void CargarForja()
    {
        Recetas.RemoveAll(r => r.Forja);
        var revisadas = new HashSet<int>();
        var ruta = Path.Combine(Rutas.GuiasIncluidas, "forja.json");
        if (File.Exists(ruta))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(ruta), OpcionesJson);
            foreach (var r in doc.RootElement.GetProperty("recetas").EnumerateArray())
            {
                var ing = r.GetProperty("ingredientes").EnumerateArray()
                    .Select(i => new Ingrediente(i[0].GetInt32(), i[1].GetInt32())).ToArray();
                int salida = r.GetProperty("salida").GetInt32();
                revisadas.Add(salida);
                Recetas.Add(new Receta(0, salida, 1, new[] { "Forja Mística" }, 0, ing, true,
                    r.TryGetProperty("nota", out var n) ? n.GetString() : null, Revisada: true));
            }
            Fuentes = doc.RootElement.GetProperty("fuentes").EnumerateObject()
                .ToDictionary(p => int.Parse(p.Name), p => p.Value.GetString() ?? "");
        }

        Vendedores = new();
        var wiki = Path.Combine(Rutas.GuiasIncluidas, "fuentes-wiki.json");
        if (!File.Exists(wiki)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(wiki), OpcionesJson);
            var raiz = doc.RootElement;
            FechaWiki = raiz.TryGetProperty("fecha", out var f) ? f.GetString() ?? "" : "";
            foreach (var r in raiz.GetProperty("forja").EnumerateArray())
            {
                int salida = r[0].GetInt32();
                if (revisadas.Contains(salida)) continue;
                var ing = r[2].EnumerateArray().Select(i => new Ingrediente(i[0].GetInt32(), i[1].GetInt32())).ToArray();
                // Una receta que se usa a sí misma (p. ej. promociones) no sirve para una ruta.
                if (ing.Any(i => i.Id == salida)) continue;
                if (r[1].GetInt32() <= 0) continue;   // 0.9.14: «da 0» es un resultado al azar (antes se leía como 1 seguro)
                Recetas.Add(new Receta(0, salida, r[1].GetInt32(), new[] { "Forja Mística" }, 0, ing, true));
            }
            foreach (var o in raiz.GetProperty("vendedores").EnumerateObject())
            {
                var ventas = o.Value.EnumerateArray().Select(v => new Venta(v[0].GetString() ?? "",
                    v[1].EnumerateArray().Select(c => c[0].ValueKind == JsonValueKind.Number
                        ? new Precio(c[0].GetInt32(), null, c[1].GetInt32())
                        : VendedoresWiki.Resolver(c[0].GetString() ?? "", c[1].GetInt32())).ToArray(),   // 2.7: «Gold», «Laurels»… con su moneda
                    v.GetArrayLength() > 2 ? v[2].GetInt32() : 1)).ToList();
                Vendedores[int.Parse(o.Name)] = ventas;
            }
        }
        catch (Exception ex) { Api.Registro.Escribir("fuentes-wiki.json: " + ex.Message); }
    }

    // ---------- caché ----------

    private static string RutaCache => Path.Combine(Rutas.Datos, "catalogo-es.json.gz");
    public static bool HayCache => File.Exists(RutaCache);
    /// <summary>Hay una enciclopedia guardada, pero de una versión anterior de Alfa Wars (hay que volver a bajarla).</summary>
    public static bool CacheAnticuada => HayCache && LeerCache() is null;

    /// <summary>La enciclopedia guardada en el PC; si no hay (o no vale), la que viene dentro de Alfa Wars (3.4): nunca hay que esperar.</summary>
    public static Catalogo? CargarCache() => LeerCache() ?? CargarIncluida();

    internal const string RecursoIncluida = "enciclopedia/catalogo-es.json.gz";

    /// <summary>3.4: la enciclopedia que viene con el instalador. Se pone al día sola, en segundo plano.</summary>
    internal static Catalogo? CargarIncluida()
    {
        try
        {
            using var f = typeof(Catalogo).Assembly.GetManifestResourceStream(RecursoIncluida);
            if (f is null) return null;
            using var gz = new GZipStream(f, CompressionMode.Decompress);
            var c = JsonSerializer.Deserialize<Catalogo>(gz);
            if (c is null || c.Version != VersionCache) return null;
            c.Indexar();
            return c;
        }
        catch (Exception ex) { Api.Registro.Escribir("Enciclopedia incluida: " + ex.Message); return null; }
    }

    private static Catalogo? LeerCache()
    {
        try
        {
            using var f = File.OpenRead(RutaCache);
            using var gz = new GZipStream(f, CompressionMode.Decompress);
            var c = JsonSerializer.Deserialize<Catalogo>(gz);
            if (c is null || c.Version != VersionCache) return null;
            c.Indexar();
            Danada = false;
            return c;
        }
        catch (FileNotFoundException) { return null; }
        catch (Exception ex)
        {
            // Antes, sin rastro: no quedaba nada en el registro y el aviso hablaba de «datos nuevos»
            Danada = true;
            Api.Registro.Escribir("catalogo-es.json.gz dañado (se vuelve a descargar): " + ex.Message);
            return null;
        }
    }

    /// <summary>La enciclopedia guardada en el PC no se pudo leer (archivo dañado o cortado).</summary>
    public static bool Danada { get; private set; }

    private void Guardar()
    {
        // A un .tmp y luego se cambia: si Alfa Wars se cierra a medias o el disco se llena, la enciclopedia buena sigue ahí
        var tmp = RutaCache + ".tmp";
        using (var f = File.Create(tmp))
        using (var gz = new GZipStream(f, CompressionLevel.Optimal))
            JsonSerializer.Serialize(gz, this);
        File.Move(tmp, RutaCache, true);
    }

    // ---------- descarga ----------

    private static readonly HttpClient Http = CrearHttp();
    private static HttpClient CrearHttp()
    {
        var h = Api.HttpApi.Crear(60);
        h.DefaultRequestHeaders.Add("X-Schema-Version", "2022-03-23T19:00:00.000Z");
        return h;
    }

    /// <summary>Descarga toda la enciclopedia (unas 500 peticiones; un par de minutos la primera vez).</summary>
    private static readonly object _bloqueoDescarga = new();
    private static Task<Catalogo>? _descargaEnCurso;
    /// <summary>3.1: hay una descarga en marcha (para no lanzar otra ni dejar usar la app a medias).</summary>
    public static bool Descargando => _descargaEnCurso is { IsCompleted: false };

    /// <summary>
    /// Descarga la enciclopedia. Si ya hay una descarga en marcha (la semanal del panel y el botón «Descargar» a la vez), se espera
    /// a esa en vez de empezar otra: antes las dos escribían el mismo archivo y la segunda fallaba tras minutos de descarga.
    /// </summary>
    public static Task<Catalogo> Descargar(IProgress<(string fase, double avance)> progreso, CancellationToken ct = default)
    {
        lock (_bloqueoDescarga)
        {
            if (_descargaEnCurso is { IsCompleted: false } t) return t;
            return _descargaEnCurso = Envolver(progreso, ct);
        }
    }

    /// <summary>Cómo va cualquier descarga de la enciclopedia (también la semanal en segundo plano), para enseñarlo en la ventana.</summary>
    public static event Action<string, double>? Avance;
    /// <summary>Acabó una descarga (bien o mal).</summary>
    public static event Action? Terminada;

    private static async Task<Catalogo> Envolver(IProgress<(string fase, double avance)> progreso, CancellationToken ct)
    {
        try { return await DescargarUna(new Reenvio(progreso), ct); }
        finally { Terminada?.Invoke(); }
    }

    private sealed class Reenvio(IProgress<(string fase, double avance)> interior) : IProgress<(string fase, double avance)>
    {
        public void Report((string fase, double avance) v) { interior.Report(v); Avance?.Invoke(v.fase, v.avance); }
    }

    private static async Task<Catalogo> DescargarUna(IProgress<(string fase, double avance)> progreso, CancellationToken ct)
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
            var otros = e.TryGetProperty("rewards", out var r2)
                ? r2.EnumerateArray().Where(x => x.GetProperty("type").GetString() != "Item").Select(x => x.GetProperty("type").GetString() switch
                {
                    "Coins" => "Monedas:" + x.GetProperty("count").GetInt32(),
                    "Mastery" => "Maestría:" + (x.TryGetProperty("region", out var rg) ? rg.GetString() : ""),
                    "Title" => "Título:" + x.GetProperty("id").GetInt32(),
                    var t => t ?? "",
                }).ToArray() : Array.Empty<string>();
            c.Logros.Add(new Logro(e.GetProperty("id").GetInt32(), e.GetProperty("name").GetString() ?? "",
                e.TryGetProperty("requirement", out var rq) ? rq.GetString() ?? "" : "", premios, pedidos, pasos,
                Texto: e.TryGetProperty("description", out var ds) ? Limpiar(ds.GetString()) : "",
                Tipo: e.TryGetProperty("type", out var tp) ? tp.GetString() ?? "" : "",
                Flags: e.TryGetProperty("flags", out var fl) ? fl.EnumerateArray().Select(x => x.GetString() ?? "").ToArray() : null,
                Niveles: e.TryGetProperty("tiers", out var ti) ? ti.EnumerateArray().Select(x => x.GetProperty("count").GetInt32()).ToArray() : null,
                PuntosNivel: e.TryGetProperty("tiers", out var tp2) ? tp2.EnumerateArray().Select(x => x.GetProperty("points").GetInt32()).ToArray() : null,
                Icono: e.TryGetProperty("icon", out var ic) ? ic.GetString() ?? "" : "",
                Previos: e.TryGetProperty("prerequisites", out var pr) ? pr.EnumerateArray().Select(x => x.GetInt32()).ToArray() : null,
                OtrosPremios: otros.Length > 0 ? otros : null));
        });

        progreso.Report(("Categorías de logros", 0.5));
        var (gdoc, _) = await Pedir("achievements/groups?ids=all&lang=es", ct);
        using (gdoc)
            c.Grupos = gdoc.RootElement.EnumerateArray().Select(g => new GrupoLogro(g.GetProperty("id").GetString() ?? "", g.GetProperty("name").GetString() ?? "",
                g.GetProperty("order").GetInt32(),
                g.GetProperty("categories").EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetInt32() : x.GetProperty("id").GetInt32()).ToArray())).ToList();
        var grupoDe = c.Grupos.SelectMany(g => g.Categorias.Select(id => (id, g.Nombre))).GroupBy(x => x.id).ToDictionary(x => x.Key, x => x.First().Nombre);
        var (cdoc, _) = await Pedir("achievements/categories?ids=all&lang=es", ct);
        using (cdoc)
            c.Categorias = cdoc.RootElement.EnumerateArray().Select(k => new CategoriaLogro(k.GetProperty("id").GetInt32(), k.GetProperty("name").GetString() ?? "",
                k.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "", k.TryGetProperty("icon", out var i) ? i.GetString() ?? "" : "",
                k.GetProperty("order").GetInt32(),
                // Según el esquema, cada logro viene como número o como objeto { "id": … }
                k.GetProperty("achievements").EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetInt32() : x.GetProperty("id").GetInt32()).ToArray(),
                grupoDe.GetValueOrDefault(k.GetProperty("id").GetInt32(), ""))).ToList();

        // 3.3: los que la API no dio esta vez, de la enciclopedia que ya tenías
        if (Estado.Catalogo is { } vieja && vieja.Logros.Count > c.Logros.Count)
        {
            var estan = c.Logros.Select(l => l.Id).ToHashSet();
            c.Logros.AddRange(vieja.Logros.Where(l => estan.Add(l.Id)));
        }
        progreso.Report(("Guardando", 1));
        c.Guardar();
        c.Indexar();
        // Terminada y guardada: las páginas guardadas por si se cortaba ya no hacen falta
        foreach (var r in new[] { "items?lang=es", "recipes", "achievements?lang=es" }) DescargaParcial.Borrar(r);
        return c;
    }

    /// <summary>Nombre en inglés de cada objeto (para el buscador). Va despacio a propósito: es en segundo plano.</summary>
    public static async Task<Dictionary<int, string>> NombresEn(CancellationToken ct = default)
    {
        var r = new Dictionary<int, string>();
        await Paginar("items?lang=en", "Nombres en inglés", new Progress<(string, double)>(_ => { }), ct, e =>
        {
            if (e.TryGetProperty("name", out var n) && n.GetString() is { Length: > 0 } nombre) r[e.GetProperty("id").GetInt32()] = nombre;
        }, paralelo: 2);
        DescargaParcial.Borrar("items?lang=en");
        return r;
    }

    private static async Task Paginar(string ruta, string fase, IProgress<(string, double)> progreso, CancellationToken ct, Action<JsonElement> leer, int paralelo = 4)
    {
        // 0.9.7: cada página se guarda al llegar; si la descarga se corta, el siguiente intento empieza donde se quedó
        // 0.9.9: la primera página siempre se pide de nuevo: si el total de páginas cambió (un parche del juego entre un intento y
        // otro), lo guardado no vale y se empieza de cero; si no, faltaban los objetos nuevos hasta la siguiente actualización
        var salto = new SaltaRotos(ruta);
        var (texto0, paginas) = await salto.Pagina(0, ct);
        var doc0 = Lista(texto0) ?? throw new InvalidDataException("La API devolvió algo que no es una lista.");
        var guardado0 = DescargaParcial.Leer(ruta, 0);
        if (guardado0 is { } g0 && g0.paginas != paginas) DescargaParcial.Borrar(ruta);
        DescargaParcial.Guardar(ruta, 0, paginas, texto0);
        int yaEstaban = DescargaParcial.Guardadas(ruta) - 1;
        async Task<(JsonDocument doc, string paginas)> Pagina(int p, CancellationToken t)
        {
            // Una página guardada que no se lee bien se borra y se pide otra vez (antes se reintentaba 24 h con el mismo error)
            if (DescargaParcial.Leer(ruta, p) is { } g && Lista(g.texto) is { } guardada) return (guardada, g.paginas);
            var (texto, pags) = await salto.Pagina(p, t);
            // Solo se guarda lo que de verdad es una lista (una página de un proxy o cortada no)
            var doc = Lista(texto) ?? throw new InvalidDataException("La API devolvió algo que no es una lista.");
            DescargaParcial.Guardar(ruta, p, pags, texto);
            return (doc, pags);
        }
        if (yaEstaban > 0) fase += $" (retomando: {yaEstaban} ya estaban)";
        int total = int.Parse(paginas);
        using (doc0) foreach (var e in doc0.RootElement.EnumerateArray()) leer(e);
        progreso.Report((fase, 1.0 / total));
        int hechas = 1;
        var bloqueo = new object();
        await Parallel.ForEachAsync(Enumerable.Range(1, total - 1), new ParallelOptions { MaxDegreeOfParallelism = paralelo, CancellationToken = ct },
            async (p, t) =>
            {
                var (doc, _) = await Pagina(p, t);
                using (doc)
                    lock (bloqueo)
                    {
                        foreach (var e in doc.RootElement.EnumerateArray()) leer(e);
                        progreso.Report((fase, ++hechas / (double)total));
                    }
            });
    }

    /// <summary>
    /// 3.3: la API falla (500) con una página entera si uno solo de sus 200 elementos está roto en el servidor. Visto el 7 de diciembre
    /// de 2026: 59 logros rotos hacían fallar casi todas las páginas y Alfa Wars no pasaba de «Preparando». Entonces se piden por su
    /// número, partiendo en dos hasta dar con los rotos, y se sigue sin ellos (vuelven solos en la siguiente actualización).
    /// </summary>
    internal sealed class SaltaRotos
    {
        private readonly string _base, _extra, _sep;
        private readonly Func<string, CancellationToken, Task<(string texto, string paginas)>> _pedir;
        private readonly TimeSpan _espera;
        private Task<int[]>? _ids;
        private int _seguidos, _saltados;

        public SaltaRotos(string ruta, Func<string, CancellationToken, Task<(string, string)>>? pedir = null, TimeSpan? espera = null)
        {
            var i = ruta.IndexOf('?');
            _base = i < 0 ? ruta : ruta[..i]; _extra = ruta; _sep = i < 0 ? "?" : "&";
            _pedir = pedir ?? ((r, ct) => PedirTexto(r, ct, reintentar500: false));
            _espera = espera ?? TimeSpan.FromSeconds(1);
        }

        public int Saltados => _saltados;

        // Solo el 500 («unknown error»): un 503 es mantenimiento y ahí no hay nada que partir
        private static bool Roto(HttpRequestException ex) => ex.StatusCode == HttpStatusCode.InternalServerError;

        public async Task<(string texto, string paginas)> Pagina(int p, CancellationToken ct)
        {
            try { var r = await _pedir($"{_extra}{_sep}page_size=200&page={p}", ct); Interlocked.Exchange(ref _seguidos, 0); return r; }
            catch (HttpRequestException ex) when (Roto(ex)) { }
            Task<int[]> t;
            lock (this) t = _ids is null or { IsFaulted: true } or { IsCanceled: true } ? _ids = Numeros(ct) : _ids;
            var ids = await t;
            var trozos = new List<string>();
            int antes = Volatile.Read(ref _saltados);
            await Partir(ids.Skip(p * 200).Take(200).ToArray(), trozos, ct);
            if (Volatile.Read(ref _saltados) > antes) Api.Registro.Escribir($"Enciclopedia: la API falla con algunos de {_base} (página {p}); se sigue sin ellos");
            return ("[" + string.Join(",", trozos) + "]", ((ids.Length + 199) / 200).ToString());
        }

        private async Task<int[]> Numeros(CancellationToken ct) => JsonSerializer.Deserialize<int[]>((await _pedir(_base, ct)).texto) ?? Array.Empty<int>();

        private async Task Partir(int[] ids, List<string> trozos, CancellationToken ct)
        {
            if (ids.Length == 0) return;
            for (int vez = 0; ; vez++)
            {
                try
                {
                    var (texto, _) = await _pedir($"{_extra}{_sep}ids={string.Join(',', ids)}", ct);
                    using var d = Lista(texto) ?? throw new InvalidDataException("La API devolvió algo que no es una lista.");
                    foreach (var e in d.RootElement.EnumerateArray()) trozos.Add(e.GetRawText());
                    Interlocked.Exchange(ref _seguidos, 0);
                    return;
                }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound && ids.Length == 1) { return; }
                catch (HttpRequestException ex) when (Roto(ex))
                {
                    // Si no hay manera con ninguno, no son unos cuantos rotos: es la API entera
                    if (Interlocked.Increment(ref _seguidos) > 80) throw;
                    if (ids.Length > 1) break;
                    if (vez >= 1) { if (Interlocked.Increment(ref _saltados) > 500) throw; return; }
                    await Task.Delay(_espera, ct);   // uno solo: por si fue un tropiezo, otra vez
                }
            }
            await Partir(ids[..(ids.Length / 2)], trozos, ct);
            await Partir(ids[(ids.Length / 2)..], trozos, ct);
        }
    }

    /// <summary>El texto como lista JSON, o null si no lo es.</summary>
    private static JsonDocument? Lista(string texto)
    {
        try
        {
            var d = JsonDocument.Parse(texto);
            if (d.RootElement.ValueKind == JsonValueKind.Array) return d;
            d.Dispose();
        }
        catch (JsonException) { }
        return null;
    }

    /// <summary>Se avisa cada vez que una página de la descarga falla por la conexión y se vuelve a intentar (número de intento, 1 a 5).</summary>
    public static event Action<int>? Reintento;

    private static async Task<(JsonDocument doc, string paginas)> Pedir(string ruta, CancellationToken ct)
    {
        var (texto, paginas) = await PedirTexto(ruta, ct);
        return (JsonDocument.Parse(texto), paginas);
    }

    private static async Task<(string texto, string paginas)> PedirTexto(string ruta, CancellationToken ct, bool reintentar500 = true)
    {
        for (int intento = 0; ; intento++)
        {
            HttpResponseMessage res;
            // Un corte de la conexión o una página que tarda demasiado se reintenta (antes tiraba la descarga entera, ~3 minutos,
            // y con una Wi-Fi inestable no se terminaba nunca)
            try { res = await Http.GetAsync(ruta, ct); }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested && intento < 5)
            {
                Reintento?.Invoke(intento + 1);   // 0.9.6: que se vea (antes, ~30 s sin decir nada)
                await Task.Delay(2000 * (intento + 1), ct);
                continue;
            }
            using var _res = res;
            // 0.9.12: 2 rondas, no 6: cada intento ya reintenta 3 veces por dentro (HttpApi). Antes, en mantenimiento, hasta 21 consultas
            // por página y ~50 s antes de decir que falló
            if ((res.StatusCode == HttpStatusCode.TooManyRequests || ((int)res.StatusCode >= 500 && (reintentar500 || res.StatusCode != HttpStatusCode.InternalServerError))) && intento < 2)
            {
                await Task.Delay(2000 * (intento + 1), ct);
                continue;
            }
            res.EnsureSuccessStatusCode();
            var paginas = res.Headers.TryGetValues("X-Page-Total", out var v) ? v.First() : "1";
            return (await res.Content.ReadAsStringAsync(ct), paginas);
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
        // Solo «no existe» (404) quiere decir que no se vende; un fallo de red se lanza para no decir «No se vende» sin saberlo
        catch (System.Net.Http.HttpRequestException e) when (e.StatusCode == HttpStatusCode.NotFound) { return null; }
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
