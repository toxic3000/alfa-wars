using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace AlfaWars.Api;

public sealed record Disciplina(string Nombre, int Nivel, bool Activa);
public sealed record Personaje(string Nombre, string Profesion, string Raza, int Nivel, int Horas, List<Disciplina> Disciplinas);
public sealed record TareaBoveda(string Titulo, string Pista, int Actual, int Total, int Aclamacion, bool Reclamada);
public sealed record Boveda(int MetaActual, int MetaTotal, bool MetaReclamada, List<TareaBoveda> Tareas);

/// <summary>
/// Una oferta de la tienda de la Bóveda del Brujo. <see cref="Limite"/> null = sin límite de compras.
/// Tipo: «Featured» (destacada de la temporada), «Normal» o «Legacy» (de temporadas anteriores).
/// </summary>
public sealed record OfertaBoveda(int Objeto, int Cantidad, string Tipo, int Coste, int Compradas, int? Limite)
{
    /// <summary>Cuántas puedes comprar aún (int.MaxValue si no hay límite).</summary>
    public int Quedan => Limite is int l ? Math.Max(0, l - Compradas) : int.MaxValue;

    internal static List<OfertaBoveda> Leer(JsonElement lista) => lista.EnumerateArray()
        .Where(x => x.TryGetProperty("item_id", out _) && x.TryGetProperty("cost", out _))
        .Select(x => new OfertaBoveda(x.GetProperty("item_id").GetInt32(),
            x.TryGetProperty("item_count", out var n) ? n.GetInt32() : 1,
            x.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "",
            x.GetProperty("cost").GetInt32(),
            x.TryGetProperty("purchased", out var p) && p.ValueKind == JsonValueKind.Number ? p.GetInt32() : 0,
            x.TryGetProperty("purchase_limit", out var l) && l.ValueKind == JsonValueKind.Number ? l.GetInt32() : null)).ToList();

    /// <summary>Oro que da un saco de monedas por su nombre («Saco de monedas (1 de oro)» → 10.000 cobres). Null si no es un saco de oro.</summary>
    public static long? OroDeSaco(string nombre)
    {
        var m = System.Text.RegularExpressions.Regex.Match(nombre, @"\((\d+)\s+de\s+oro\)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return m.Success ? long.Parse(m.Groups[1].Value) * 10_000 : null;
    }
}
public sealed record Maestria(string Region, int Ganados, int Gastados);
public sealed record Moneda(int Id, string Nombre, string Icono, int Orden);

/// <summary>Lo que sabemos de la cuenta según la API oficial (se refresca cada minuto).</summary>
public sealed record DatosCuenta
{
    /// <summary>True si son los datos guardados de la última vez (todavía no se ha leído la API en esta sesión).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool Guardada { get; init; }

    /// <summary>Texto de cuándo son estos datos: «act. 14:52» o «datos guardados de ayer 22:10».</summary>
    public string Cuando(DateTime ahora) => !Guardada ? $"act. {Fecha:HH:mm}"
        : Fecha.Date == ahora.Date ? $"datos guardados de las {Fecha:HH:mm}"
        : Fecha.Date == ahora.Date.AddDays(-1) ? $"datos guardados de ayer {Fecha:HH:mm}"
        : $"datos guardados del {Fecha:dd/MM HH:mm}";
    public string Cuenta { get; init; } = "";
    public string[] Expansiones { get; init; } = Array.Empty<string>();
    public int NivelFractales { get; init; }
    public int RangoWvw { get; init; }
    public int HorasJugadas { get; init; }
    public DateTime Creada { get; init; }

    public HashSet<int> LogrosHechos { get; init; } = new();
    /// <summary>Id de logro → (pasos hechos, pasos totales) para los que están empezados.</summary>
    public Dictionary<int, (int hechos, int total)> AvanceLogros { get; init; } = new();
    /// <summary>Id de logro → índices de sus pasos (bits) ya hechos.</summary>
    public Dictionary<int, HashSet<int>> PasosHechos { get; init; } = new();
    /// <summary>Id de logro repetible → veces que se completó entero.</summary>
    public Dictionary<int, int> Repeticiones { get; init; } = new();
    /// <summary>Id de logro repetible → tope de puntos (int.MaxValue si no tiene).</summary>
    public Dictionary<int, int> TopesRepetibles { get; init; } = new();
    /// <summary>Puntos de los antiguos logros diarios y mensuales (la API los da aparte).</summary>
    public int PuntosDiarios { get; init; }
    public int PuntosMensuales { get; init; }

    /// <summary>Id de objeto → cantidad total (personajes, banco, materiales e inventario compartido).</summary>
    public Dictionary<int, int> Objetos { get; init; } = new();
    /// <summary>Id de objeto → dónde está y cuántos ("Banco", "Materiales", nombre del personaje…).</summary>
    public Dictionary<int, List<(string lugar, int n)>> Ubicaciones { get; init; } = new();

    public List<(int id, int valor)> Cartera { get; init; } = new();
    public List<Personaje> Personajes { get; init; } = new();
    public List<Maestria> Maestrias { get; init; } = new();
    public int Legendarias { get; init; }

    public Boveda? BovedaDiaria { get; init; }
    public Boveda? BovedaSemanal { get; init; }
    /// <summary>Permisos de la clave con la que se leyó (para avisar de lo que falta).</summary>
    public string[] PermisosClave { get; init; } = Array.Empty<string>();
    /// <summary>Recetas aprendidas por la cuenta (con hoja o descubiertas). Null si la clave no tiene el permiso «unlocks».</summary>
    public HashSet<int>? RecetasConocidas { get; init; }
    /// <summary>La tienda de la Bóveda del Brujo de ahora, con lo que ya compraste.</summary>
    public List<OfertaBoveda> TiendaBoveda { get; init; } = new();
    public string[] JefesHoy { get; init; } = Array.Empty<string>();
    public string[] MazmorrasHoy { get; init; } = Array.Empty<string>();
    public string[] IncursionesSemana { get; init; } = Array.Empty<string>();
    public string[] CofresMapaHoy { get; init; } = Array.Empty<string>();
    public string[] ArtesaniaHoy { get; init; } = Array.Empty<string>();

    public int BazarOroPorRecoger { get; init; }
    public int BazarObjetosPorRecoger { get; init; }
    public int BazarCompras { get; init; }
    public int BazarVentas { get; init; }

    public DateTime Fecha { get; init; } = DateTime.Now;
    public List<string> Errores { get; init; } = new();

    public int Cantidad(int objeto) => Objetos.TryGetValue(objeto, out var n) ? n : 0;

    /// <summary>Sufijo del lugar para lo que un personaje lleva puesto («Tosiic (puesto)»): equipo y bolsas.</summary>
    public const string Puesto = " (puesto)";
    public const string Armeria = "Armería legendaria", Entrega = "Entrega del Bazar";

    /// <summary>Lugares de los que no se sugiere vender: lo que llevas puesto y la armería legendaria.</summary>
    public static bool NoSeVende(string lugar) => lugar.EndsWith(Puesto) || lugar == Armeria;

    /// <summary>Unidades de un objeto que no se sugiere vender (puestas o en la armería).</summary>
    public int NoVendibles(int objeto) => Ubicaciones.TryGetValue(objeto, out var l) ? l.Where(x => NoSeVende(x.lugar)).Sum(x => x.n) : 0;
    [System.Text.Json.Serialization.JsonIgnore] public int Oro => Cartera.FirstOrDefault(c => c.id == 1).valor;

    /// <summary>Nivel más alto de una disciplina entre todos los personajes.</summary>
    public int MejorNivel(string disciplina) =>
        Personajes.SelectMany(p => p.Disciplinas).Where(d => d.Nombre == disciplina).Select(d => d.Nivel).DefaultIfEmpty(0).Max();
}

/// <summary>Cliente propio de https://api.guildwars2.com/v2. Solo lectura.</summary>
public sealed class ClienteGw2
{
    // Respuestas comprimidas (gzip/brotli): los personajes con todo su equipo pesan varias veces menos
    private static readonly HttpClient Http = new(new HttpClientHandler { AutomaticDecompression = System.Net.DecompressionMethods.All })
        { BaseAddress = new Uri("https://api.guildwars2.com/v2/"), Timeout = TimeSpan.FromSeconds(30) };

    // Permisos de la clave: se comprueban al empezar y luego cada 30 min (no en cada lectura de cada minuto)
    private static (int clave, string[] permisos, DateTime cuando)? _permisos;

    internal static bool PermisosVigentes(string clave, DateTime ahora) =>
        _permisos is { } p && p.clave == clave.GetHashCode() && ahora - p.cuando < TimeSpan.FromMinutes(30);

    /// <summary>Olvida los permisos guardados (al cambiar la clave o si la API la rechaza).</summary>
    public static void OlvidarPermisos() => _permisos = null;

    // Respuestas pesadas que la propia API solo renueva cada cierto tiempo: se reutilizan en vez de pedirlas cada minuto.
    // «characters?ids=all» tarda ~4 s en el servidor, pesa ~165 KB y la API la sirve con caché de 5 minutos.
    internal static readonly Dictionary<string, TimeSpan> Reutilizar = new() { ["characters?ids=all"] = TimeSpan.FromMinutes(5) };
    private static readonly Dictionary<(int clave, string ruta), (byte[] json, DateTime cuando)> _guardadas = new();

    /// <summary>Al pulsar «Actualizar» se piden de nuevo todas, aunque no hayan pasado los 5 minutos.</summary>
    public static void OlvidarGuardadas() { lock (_guardadas) _guardadas.Clear(); }

    internal static bool SirveLaGuardada(string ruta, string clave, DateTime ahora, out byte[] json)
    {
        json = Array.Empty<byte>();
        if (!Reutilizar.TryGetValue(ruta, out var vida)) return false;
        lock (_guardadas)
            if (_guardadas.TryGetValue((clave.GetHashCode(), ruta), out var g) && ahora - g.cuando < vida) { json = g.json; return true; }
        return false;
    }

    internal static void GuardarRespuesta(string ruta, string clave, byte[] json, DateTime ahora)
    {
        if (!Reutilizar.ContainsKey(ruta)) return;
        lock (_guardadas) _guardadas[(clave.GetHashCode(), ruta)] = (json, ahora);
    }

    internal const string RutaPersonajes = "characters?ids=all";

    /// <summary>Se avisa cuando llegan los personajes nuevos que se pidieron aparte (para volver a leer la cuenta con ellos).</summary>
    public static event Action? PersonajesRenovados;
    private static Task? _renovando;

    /// <summary>Copia en el PC de la respuesta de personajes, con una huella de la clave en el nombre (nunca la clave): otra clave, otra copia.</summary>
    internal static string RutaCopiaPersonajes(string clave)
    {
        var huella = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(clave)))[..12];
        return Path.Combine(Guias.Rutas.Datos, $"personajes-api-{huella}.json");
    }

    /// <summary>La última respuesta de personajes que haya (en memoria o en el PC), sea de cuando sea.</summary>
    internal static bool CopiaVieja(string clave, out byte[] json)
    {
        lock (_guardadas)
            if (_guardadas.TryGetValue((clave.GetHashCode(), RutaPersonajes), out var g)) { json = g.json; return true; }
        try
        {
            var f = RutaCopiaPersonajes(clave);
            if (File.Exists(f)) { json = File.ReadAllBytes(f); if (json.Length > 2) return true; }
        }
        catch (Exception ex) { Registro.Escribir("Copia de personajes: " + ex.Message); }
        json = Array.Empty<byte>();
        return false;
    }

    /// <summary>Pide los personajes en segundo plano (una sola vez a la vez), los guarda y avisa.</summary>
    private static void Renovar(string clave)
    {
        lock (_guardadas)
        {
            if (_renovando is { IsCompleted: false }) return;
            _renovando = Task.Run(async () =>
            {
                try
                {
                    var bytes = await PedirBytes(RutaPersonajes, clave);
                    GuardarRespuesta(RutaPersonajes, clave, bytes, DateTime.UtcNow);
                    GuardarCopiaPersonajes(clave, bytes);
                    PersonajesRenovados?.Invoke();
                }
                catch (Exception ex) { Registro.Escribir("Personajes (en segundo plano): " + ex.Message); }
            });
        }
    }

    private static void GuardarCopiaPersonajes(string clave, byte[] bytes)
    {
        try
        {
            var f = RutaCopiaPersonajes(clave);
            File.WriteAllBytes(f + ".tmp", bytes);
            File.Move(f + ".tmp", f, true);
        }
        catch (Exception ex) { Registro.Escribir("Copia de personajes: " + ex.Message); }
    }
    private static Dictionary<int, Moneda>? _monedas;
    private static bool _monedasDeLaApi;

    /// <summary>
    /// Nombres de las monedas. Se guardan en el PC: así están desde el arranque, antes de leer la API, y también sin conexión.
    /// Antes solo se tenían tras la primera lectura buena (7–10 s al arrancar) y hasta entonces salía «moneda 7».
    /// </summary>
    public static Dictionary<int, Moneda>? MonedasCache => _monedas ??= MonedasGuardadas();

    private static string RutaMonedas => System.IO.Path.Combine(Guias.Rutas.Datos, "monedas-es.json");

    private static Dictionary<int, Moneda>? MonedasGuardadas()
    {
        var lista = Datos.ArchivoSeguro.Leer(RutaMonedas, t => JsonSerializer.Deserialize<List<Moneda>>(t));
        return lista is { Count: > 0 } ? lista.ToDictionary(m => m.Id) : null;
    }

    /// <summary>Comprueba la clave y devuelve su nombre y permisos.</summary>
    public static async Task<(string nombre, string[] permisos)> Validar(string clave)
    {
        using var doc = await Pedir("tokeninfo", clave);
        var r = doc.RootElement;
        return (r.GetProperty("name").GetString() ?? "", r.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()!).ToArray());
    }

    /// <summary>Nombres e iconos de todas las monedas (público, se pide una vez).</summary>
    public static async Task<Dictionary<int, Moneda>> Monedas()
    {
        if (_monedas is not null && _monedasDeLaApi) return _monedas;
        try
        {
            using var doc = await Pedir("currencies?ids=all&lang=es", null);
            _monedas = doc.RootElement.EnumerateArray().Select(m => new Moneda(m.GetProperty("id").GetInt32(), m.GetProperty("name").GetString() ?? "",
                m.GetProperty("icon").GetString() ?? "", m.GetProperty("order").GetInt32())).ToDictionary(m => m.Id);
            _monedasDeLaApi = true;
            try { Datos.ArchivoSeguro.Escribir(RutaMonedas, JsonSerializer.Serialize(_monedas.Values.ToList())); }
            catch (Exception ex) { Registro.Escribir("monedas-es.json: " + ex.Message); }
            return _monedas;
        }
        catch when (MonedasCache is { } guardadas) { return guardadas; }   // sin conexión: los guardados
    }

    /// <summary>Tope de puntos de cada logro repetible (no cambia: se pide una vez y se recuerda).</summary>
    private static readonly Dictionary<int, int> _topes = new();

    /// <summary>Topes de los repetibles indicados (int.MaxValue si no tienen). Si la API falla, faltan y esos puntos no se suman.</summary>
    private static async Task<Dictionary<int, int>> TopesDe(IEnumerable<int> ids, List<string> errores)
    {
        var faltan = ids.Where(i => { lock (_topes) return !_topes.ContainsKey(i); }).ToList();
        foreach (var lote in faltan.Chunk(200))
        {
            try
            {
                using var doc = await Pedir("achievements?ids=" + string.Join(",", lote), null);
                lock (_topes)
                    foreach (var a in doc.RootElement.EnumerateArray())
                        _topes[a.GetProperty("id").GetInt32()] = a.TryGetProperty("point_cap", out var pc) && pc.ValueKind == JsonValueKind.Number ? pc.GetInt32() : int.MaxValue;
            }
            catch (Exception ex) { lock (errores) errores.Add("achievements (topes): " + ex.Message); }
        }
        lock (_topes) return ids.Where(_topes.ContainsKey).ToDictionary(i => i, i => _topes[i]);
    }

    public static async Task<DatosCuenta> Leer(string clave)
    {
        string[] permisos;
        if (PermisosVigentes(clave, DateTime.UtcNow)) permisos = _permisos!.Value.permisos;
        else { (_, permisos) = await Validar(clave); _permisos = (clave.GetHashCode(), permisos, DateTime.UtcNow); }
        bool P(string p) => permisos.Contains(p);
        var errores = new List<string>();

        // Cada petición es independiente: si una falla, el resto sigue.
        async Task<JsonDocument?> Intentar(string ruta)
        {
            try
            {
                if (!Reutilizar.ContainsKey(ruta)) return await Pedir(ruta, clave);
                if (SirveLaGuardada(ruta, clave, DateTime.UtcNow, out var guardada)) return JsonDocument.Parse(guardada);
                // Personajes (lo que más tarda: hasta 11 s en frío): si hay una copia, aunque sea vieja, se usa ya y la nueva se pide aparte
                if (ruta == RutaPersonajes && CopiaVieja(clave, out var vieja)) { Renovar(clave); return JsonDocument.Parse(vieja); }
                var bytes = await PedirBytes(ruta, clave);
                GuardarRespuesta(ruta, clave, bytes, DateTime.UtcNow);
                if (ruta == RutaPersonajes) GuardarCopiaPersonajes(clave, bytes);
                return JsonDocument.Parse(bytes);
            }
            catch (Exception ex) { lock (errores) errores.Add($"{ruta}: {ex.Message}"); return null; }
        }

        var tCuenta = Intentar("account");
        var tLogros = P("progression") ? Intentar("account/achievements") : Task.FromResult<JsonDocument?>(null);
        var tBanco = P("inventories") ? Intentar("account/bank") : Task.FromResult<JsonDocument?>(null);
        var tMateriales = P("inventories") ? Intentar("account/materials") : Task.FromResult<JsonDocument?>(null);
        var tCompartido = P("inventories") ? Intentar("account/inventory") : Task.FromResult<JsonDocument?>(null);
        var tPersonajes = P("characters") ? Intentar("characters?ids=all") : Task.FromResult<JsonDocument?>(null);
        var tCartera = P("wallet") ? Intentar("account/wallet") : Task.FromResult<JsonDocument?>(null);
        var tMaestrias = P("progression") ? Intentar("account/mastery/points") : Task.FromResult<JsonDocument?>(null);
        var tLegendarias = P("inventories") && P("unlocks") ? Intentar("account/legendaryarmory") : Task.FromResult<JsonDocument?>(null);
        var tRecetas = P("unlocks") ? Intentar("account/recipes") : Task.FromResult<JsonDocument?>(null);
        var tBovedaD = P("progression") ? Intentar("account/wizardsvault/daily?lang=es") : Task.FromResult<JsonDocument?>(null);
        var tBovedaS = P("progression") ? Intentar("account/wizardsvault/weekly?lang=es") : Task.FromResult<JsonDocument?>(null);
        var tTienda = P("progression") ? Intentar("account/wizardsvault/listings") : Task.FromResult<JsonDocument?>(null);
        var tJefes = P("progression") ? Intentar("account/worldbosses") : Task.FromResult<JsonDocument?>(null);
        var tMazmorras = P("progression") ? Intentar("account/dungeons") : Task.FromResult<JsonDocument?>(null);
        var tIncursiones = P("progression") ? Intentar("account/raids") : Task.FromResult<JsonDocument?>(null);
        var tCofres = P("progression") ? Intentar("account/mapchests") : Task.FromResult<JsonDocument?>(null);
        var tArtesania = P("progression") ? Intentar("account/dailycrafting") : Task.FromResult<JsonDocument?>(null);
        var tEntrega = P("tradingpost") ? Intentar("commerce/delivery") : Task.FromResult<JsonDocument?>(null);
        var tCompras = P("tradingpost") ? Intentar("commerce/transactions/current/buys?page_size=200") : Task.FromResult<JsonDocument?>(null);
        var tVentas = P("tradingpost") ? Intentar("commerce/transactions/current/sells?page_size=200") : Task.FromResult<JsonDocument?>(null);
        await Task.WhenAll(tCuenta, tLogros, tBanco, tMateriales, tCompartido, tPersonajes, tCartera, tMaestrias, tLegendarias,
            tBovedaD, tBovedaS, tTienda, tRecetas, tJefes, tMazmorras, tIncursiones, tCofres, tArtesania, tEntrega, tCompras, tVentas);

        // Logros
        var logros = new HashSet<int>();
        var avance = new Dictionary<int, (int, int)>();
        var pasosHechos = new Dictionary<int, HashSet<int>>();
        var repeticiones = new Dictionary<int, int>();
        using (var doc = tLogros.Result)
            if (doc is not null)
                foreach (var a in doc.RootElement.EnumerateArray())
                {
                    int id = a.GetProperty("id").GetInt32();
                    if (a.TryGetProperty("done", out var d) && d.GetBoolean()) logros.Add(id);
                    int cur = a.TryGetProperty("current", out var c) ? c.GetInt32() : 0;
                    int max = a.TryGetProperty("max", out var m) ? m.GetInt32() : 0;
                    if (max > 0) avance[id] = (cur, max);
                    if (a.TryGetProperty("bits", out var bs)) pasosHechos[id] = bs.EnumerateArray().Select(x => x.GetInt32()).ToHashSet();
                    if (a.TryGetProperty("repeated", out var rp) && rp.GetInt32() > 0) repeticiones[id] = rp.GetInt32();
                }
        var topes = await TopesDe(repeticiones.Keys, errores);

        // Objetos y dónde están
        var objetos = new Dictionary<int, int>();
        var lugares = new Dictionary<int, List<(string, int)>>();
        void Guardar(JsonElement lista, string lugar)
        {
            foreach (var o in lista.EnumerateArray())
            {
                if (o.ValueKind != JsonValueKind.Object) continue; // huecos vacíos vienen como null
                int id = o.GetProperty("id").GetInt32();
                int n = o.TryGetProperty("count", out var c) ? c.GetInt32() : 1;
                Uno(id, n, lugar);
            }
        }
        void Uno(int id, int n, string lugar)
        {
            if (n <= 0) return;
            objetos[id] = objetos.GetValueOrDefault(id) + n;
            var l = lugares.TryGetValue(id, out var x) ? x : lugares[id] = new();
            int i = l.FindIndex(p => p.Item1 == lugar);
            if (i >= 0) l[i] = (lugar, l[i].Item2 + n); else l.Add((lugar, n));
        }
        using (var d = tBanco.Result) if (d is not null) Guardar(d.RootElement, "Banco");
        using (var d = tMateriales.Result) if (d is not null) Guardar(d.RootElement, "Almacén de materiales");
        using (var d = tCompartido.Result) if (d is not null) Guardar(d.RootElement, "Inventario compartido");

        // Personajes (y sus bolsas)
        var personajes = new List<Personaje>();
        using (var doc = tPersonajes.Result)
            if (doc is not null)
                foreach (var pj in doc.RootElement.EnumerateArray())
                {
                    var nombre = pj.GetProperty("name").GetString() ?? "";
                    if (pj.TryGetProperty("bags", out var bolsas))
                        foreach (var b in bolsas.EnumerateArray())
                            if (b.ValueKind == JsonValueKind.Object)
                            {
                                if (b.TryGetProperty("inventory", out var inv)) Guardar(inv, nombre);
                                // La propia bolsa también es tuya (y está puesta)
                                if (b.TryGetProperty("id", out var bid)) Uno(bid.GetInt32(), 1, nombre + DatosCuenta.Puesto);
                            }
                    // Lo que lleva puesto (en cualquier plantilla de equipo). Lo que viene de la armería legendaria se cuenta allí.
                    if (pj.TryGetProperty("equipment", out var equipo))
                        foreach (var e in equipo.EnumerateArray())
                            if (e.ValueKind == JsonValueKind.Object && e.TryGetProperty("id", out var eid)
                                && (!e.TryGetProperty("location", out var lo) || lo.GetString() is "Equipped" or "Armory"))
                                Uno(eid.GetInt32(), e.TryGetProperty("count", out var ec) ? ec.GetInt32() : 1, nombre + DatosCuenta.Puesto);
                    var disc = pj.TryGetProperty("crafting", out var cr)
                        ? cr.EnumerateArray().Select(x => new Disciplina(x.GetProperty("discipline").GetString() ?? "", x.GetProperty("rating").GetInt32(), x.GetProperty("active").GetBoolean())).ToList()
                        : new();
                    personajes.Add(new Personaje(nombre, pj.GetProperty("profession").GetString() ?? "", pj.GetProperty("race").GetString() ?? "",
                        pj.GetProperty("level").GetInt32(), pj.GetProperty("age").GetInt32() / 3600, disc));
                }

        var cartera = new List<(int, int)>();
        using (var d = tCartera.Result)
            if (d is not null)
                cartera = d.RootElement.EnumerateArray().Select(x => (x.GetProperty("id").GetInt32(), x.GetProperty("value").GetInt32())).ToList();

        var maestrias = new List<Maestria>();
        using (var d = tMaestrias.Result)
            if (d is not null && d.RootElement.TryGetProperty("totals", out var tot))
                maestrias = tot.EnumerateArray().Select(x => new Maestria(x.GetProperty("region").GetString() ?? "",
                    x.GetProperty("earned").GetInt32(), x.GetProperty("spent").GetInt32())).ToList();

        int legendarias;
        using (var d = tLegendarias.Result)
        {
            legendarias = d?.RootElement.GetArrayLength() ?? 0;
            if (d is not null) Guardar(d.RootElement, DatosCuenta.Armeria);
        }

        static Boveda? LeerBoveda(JsonDocument? d)
        {
            if (d is null) return null;
            using (d)
            {
                var r = d.RootElement;
                var tareas = r.GetProperty("objectives").EnumerateArray().Select(o => new TareaBoveda(
                    o.GetProperty("title").GetString() ?? "", o.GetProperty("track").GetString() ?? "",
                    o.GetProperty("progress_current").GetInt32(), o.GetProperty("progress_complete").GetInt32(),
                    o.GetProperty("acclaim").GetInt32(), o.GetProperty("claimed").GetBoolean())).ToList();
                return new Boveda(r.GetProperty("meta_progress_current").GetInt32(), r.GetProperty("meta_progress_complete").GetInt32(),
                    r.GetProperty("meta_reward_claimed").GetBoolean(), tareas);
            }
        }

        static HashSet<int>? LeerRecetas(JsonDocument? d)
        {
            if (d is null) return null;
            using (d) return d.RootElement.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Number).Select(x => x.GetInt32()).ToHashSet();
        }

        static List<OfertaBoveda> LeerTienda(JsonDocument? d)
        {
            if (d is null) return new();
            using (d) return OfertaBoveda.Leer(d.RootElement);
        }

        static string[] Lista(JsonDocument? d)
        {
            if (d is null) return Array.Empty<string>();
            using (d) return d.RootElement.EnumerateArray().Select(x => Bonito(x.GetString() ?? "")).ToArray();
        }

        int oroPorRecoger = 0, objPorRecoger = 0;
        using (var d = tEntrega.Result)
            if (d is not null)
            {
                oroPorRecoger = d.RootElement.GetProperty("coins").GetInt32();
                objPorRecoger = d.RootElement.GetProperty("items").EnumerateArray().Sum(x => x.GetProperty("count").GetInt32());
                // Lo comprado que espera en la entrega del Bazar ya es tuyo
                Guardar(d.RootElement.GetProperty("items"), DatosCuenta.Entrega);
            }
        int compras, ventas;
        using (var d = tCompras.Result) compras = d?.RootElement.GetArrayLength() ?? 0;
        using (var d = tVentas.Result) ventas = d?.RootElement.GetArrayLength() ?? 0;

        var cuenta = tCuenta.Result;
        var rc = cuenta?.RootElement;
        var datos = new DatosCuenta
        {
            Cuenta = rc?.GetProperty("name").GetString() ?? "",
            Expansiones = rc?.GetProperty("access").EnumerateArray().Select(x => x.GetString() ?? "").ToArray() ?? Array.Empty<string>(),
            NivelFractales = rc is { } a1 && a1.TryGetProperty("fractal_level", out var fl) ? fl.GetInt32() : 0,
            RangoWvw = rc is { } a2 && a2.TryGetProperty("wvw", out var w) && w.TryGetProperty("rank", out var wr) ? wr.GetInt32()
                     : rc is { } a3 && a3.TryGetProperty("wvw_rank", out var wr2) ? wr2.GetInt32() : 0,
            HorasJugadas = rc is { } a4 && a4.TryGetProperty("age", out var age) ? age.GetInt32() / 3600 : 0,
            Creada = rc is { } a5 && a5.TryGetProperty("created", out var cre) ? cre.GetDateTime() : default,
            LogrosHechos = logros,
            AvanceLogros = avance,
            PasosHechos = pasosHechos,
            Repeticiones = repeticiones,
            TopesRepetibles = topes,
            PuntosDiarios = rc is { } a6 && a6.TryGetProperty("daily_ap", out var dap) ? dap.GetInt32() : 0,
            PuntosMensuales = rc is { } a7 && a7.TryGetProperty("monthly_ap", out var map) ? map.GetInt32() : 0,
            Objetos = objetos,
            Ubicaciones = lugares,
            Cartera = cartera,
            Personajes = personajes,
            Maestrias = maestrias,
            Legendarias = legendarias,
            BovedaDiaria = LeerBoveda(tBovedaD.Result),
            BovedaSemanal = LeerBoveda(tBovedaS.Result),
            TiendaBoveda = LeerTienda(tTienda.Result),
            RecetasConocidas = LeerRecetas(tRecetas.Result),
            PermisosClave = permisos,
            JefesHoy = Lista(tJefes.Result),
            MazmorrasHoy = Lista(tMazmorras.Result),
            IncursionesSemana = Lista(tIncursiones.Result),
            CofresMapaHoy = Lista(tCofres.Result),
            ArtesaniaHoy = Lista(tArtesania.Result),
            BazarOroPorRecoger = oroPorRecoger,
            BazarObjetosPorRecoger = objPorRecoger,
            BazarCompras = compras,
            BazarVentas = ventas,
            Errores = errores,
        };
        cuenta?.Dispose();
        foreach (var e in errores) Registro.Escribir("API " + e);
        return datos;
    }

    /// <summary>"charged_quartz_crystal" → "Charged quartz crystal".</summary>
    private static string Bonito(string id) => id.Length == 0 ? id : char.ToUpper(id[0]) + id[1..].Replace('_', ' ');

    private static async Task<byte[]> PedirBytes(string ruta, string clave)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, ruta);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
        req.Headers.Add("X-Schema-Version", "2022-03-23T19:00:00.000Z");
        using var res = await Http.SendAsync(req);
        var bytes = await res.Content.ReadAsByteArrayAsync();
        if (res.IsSuccessStatusCode) return bytes;
        if ((int)res.StatusCode is 401 or 403) OlvidarPermisos();
        throw new InvalidOperationException($"API de GW2 ({(int)res.StatusCode})");
    }

    private static async Task<JsonDocument> Pedir(string ruta, string? clave)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, ruta);
        if (clave is not null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
        req.Headers.Add("X-Schema-Version", "2022-03-23T19:00:00.000Z");
        using var res = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
        if (res.IsSuccessStatusCode)
        {
            // Se interpreta directamente del flujo: sin copiar antes toda la respuesta a un texto
            await using var flujo = await res.Content.ReadAsStreamAsync();
            return await JsonDocument.ParseAsync(flujo);
        }
        if ((int)res.StatusCode is 401 or 403) OlvidarPermisos();
        var cuerpo = await res.Content.ReadAsStringAsync();
        string msg = cuerpo;
        try { using var e = JsonDocument.Parse(cuerpo); msg = e.RootElement.GetProperty("text").GetString() ?? cuerpo; } catch { }
        throw new InvalidOperationException($"API de GW2 ({(int)res.StatusCode}): {msg}");
    }
}

/// <summary>Guarda la clave cifrada con la cuenta de Windows del usuario (DPAPI).</summary>
public static class AlmacenClave
{
    private static string Ruta => Path.Combine(Guias.Rutas.Datos, "clave.bin");

    public static string? Cargar()
    {
        try
        {
            var datos = Dpapi.Descifrar(File.ReadAllBytes(Ruta));
            return System.Text.Encoding.UTF8.GetString(datos);
        }
        catch { return null; }
    }

    public static void Guardar(string? clave)
    {
        if (string.IsNullOrWhiteSpace(clave)) { File.Delete(Ruta); return; }
        File.WriteAllBytes(Ruta, Dpapi.Cifrar(System.Text.Encoding.UTF8.GetBytes(clave.Trim())));
    }
}

/// <summary>Registro de errores en %APPDATA%\AlfaWars\registro.txt (se recorta a 200 KB).</summary>
public static class Registro
{
    private static readonly object Bloqueo = new();
    public static string Ruta => Path.Combine(Guias.Rutas.Datos, "registro.txt");

    public static void Escribir(string texto)
    {
        try
        {
            lock (Bloqueo)
            {
                if (File.Exists(Ruta) && new FileInfo(Ruta).Length > 200_000)
                    File.WriteAllLines(Ruta, File.ReadAllLines(Ruta).TakeLast(500));
                File.AppendAllText(Ruta, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {texto}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
