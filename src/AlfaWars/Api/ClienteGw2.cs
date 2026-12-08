using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace AlfaWars.Api;

public sealed record Disciplina(string Nombre, int Nivel, bool Activa);
/// <summary>Creado (2.4): el día que lo creaste, para su cumpleaños (default en lo guardado por versiones anteriores).</summary>
public sealed record Personaje(string Nombre, string Profesion, string Raza, int Nivel, int Horas, List<Disciplina> Disciplinas, DateTime Creado = default);
public sealed record TareaBoveda(string Titulo, string Pista, int Actual, int Total, int Aclamacion, bool Reclamada);
/// <summary>MetaAclamacion (1.2): la aclamación astral del premio final (0 si no tiene o se guardó con una versión anterior).</summary>
public sealed record Boveda(int MetaActual, int MetaTotal, bool MetaReclamada, List<TareaBoveda> Tareas, int MetaAclamacion = 0);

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
    /// <summary>Lo que falló en esta lectura se completó con la anterior (la cuenta está entera, aunque una parte sea de hace un rato).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool Completada { get; init; }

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
    /// <summary>Las tareas especiales de la temporada de la Bóveda (no se reinician cada semana; sin premio final: Meta = hechas de total).</summary>
    public Boveda? BovedaEspecial { get; init; }
    /// <summary>Permisos de la clave con la que se leyó (para avisar de lo que falta).</summary>
    public string[] PermisosClave { get; init; } = Array.Empty<string>();
    /// <summary>0.9.11: la clave no deja ver tu oro / dónde tienes las cosas (no es «0 de oro» ni «no tienes nada»).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool SinCartera => PermisosClave.Length > 0 && !PermisosClave.Contains("wallet");
    [System.Text.Json.Serialization.JsonIgnore] public bool SinInventario => PermisosClave.Length > 0 && !PermisosClave.Contains("inventories");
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

    /// <summary>
    /// 0.9.14: lo que tienes y puedes usar como ingrediente: sin las runas, sigilos e infusiones engarzados en una pieza (sacarlos
    /// necesita un extractor). Antes una ruta decía «Ya lo tienes» por el sigilo puesto en un arma del banco.
    /// </summary>
    /// <summary>0.9.16: cuántos tienes sin contar los engarzados (para «consigue N» de una guía).</summary>
    public int CantidadUsable(int objeto) => Math.Max(0, Cantidad(objeto) - (Ubicaciones.GetValueOrDefault(objeto)?.Where(l => l.lugar.EndsWith(Engarzado)).Sum(l => l.n) ?? 0));

    public Dictionary<int, int> Usables()
    {
        var r = new Dictionary<int, int>(Objetos);
        foreach (var (id, ls) in Ubicaciones)
        {
            int e = ls.Where(l => l.lugar.EndsWith(Engarzado)).Sum(l => l.n);
            if (e <= 0 || !r.TryGetValue(id, out var n)) continue;
            if (n - e > 0) r[id] = n - e; else r.Remove(id);
        }
        return r;
    }

    /// <summary>Sufijo del lugar para lo que un personaje lleva puesto («Tosiic (puesto)»): equipo y bolsas.</summary>
    public const string Puesto = " (puesto)";
    public const string Armeria = "Armería legendaria", Entrega = "Entrega del Bazar";

    /// <summary>Lugares de los que no se sugiere vender: lo que llevas puesto y la armería legendaria.</summary>
    /// <summary>Objetos ligados a la cuenta o a un personaje al usarlos (un arma que ya equipaste y guardaste): no se venden.</summary>
    public const string Ligado = " (ligado)";
    /// <summary>0.9.13: runas, sigilos e infusiones puestos en una pieza («Banco (engarzado)»): tuyos, pero no se venden así.</summary>
    public const string Engarzado = " (engarzado)";
    public static bool NoSeVende(string lugar) => lugar.EndsWith(Puesto) || lugar.EndsWith(Ligado) || lugar.EndsWith(Engarzado) || lugar == Armeria;

    /// <summary>Unidades de un objeto que no se sugiere vender (puestas o en la armería).</summary>
    public int NoVendibles(int objeto) => Ubicaciones.TryGetValue(objeto, out var l) ? l.Where(x => NoSeVende(x.lugar)).Sum(x => x.n) : 0;
    [System.Text.Json.Serialization.JsonIgnore] public int Oro => Cartera.FirstOrDefault(c => c.id == 1).valor;

    /// <summary>Nivel más alto de una disciplina entre todos los personajes.</summary>
    /// <remarks>
    /// Se calcula una vez por lectura de personajes: «Fabricar para ganar» lo pregunta por cada una de ~12.000 recetas, y antes
    /// cada pregunta recorría todas las disciplinas de todos los personajes.
    /// </remarks>
    public int MejorNivel(string disciplina)
    {
        var cache = _niveles;
        if (cache is null || !ReferenceEquals(cache.Value.de, Personajes))
        {
            var d = new Dictionary<string, int>();
            foreach (var x in Personajes.SelectMany(p => p.Disciplinas)) d[x.Nombre] = Math.Max(d.GetValueOrDefault(x.Nombre), x.Nivel);
            _niveles = cache = (Personajes, d);
        }
        return cache.Value.niveles.GetValueOrDefault(disciplina);
    }

    private (List<Personaje> de, Dictionary<string, int> niveles)? _niveles;
}

/// <summary>Cliente propio de https://api.guildwars2.com/v2. Solo lectura.</summary>
public sealed partial class ClienteGw2
{
    // Respuestas comprimidas (gzip/brotli): los personajes con todo su equipo pesan varias veces menos
    private static readonly HttpClient Http = HttpApi.Crear(30);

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
    /// <summary>Por qué falló la última renovación de personajes (null si fue bien).</summary>
    private static string? _falloPersonajes;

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
                    _falloPersonajes = null;
                    PersonajesRenovados?.Invoke();
                }
                catch (Exception ex) { _falloPersonajes = ex.Message; Registro.Escribir("Personajes (en segundo plano): " + ex.Message); }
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
    private static (DateTime leida, string titulo, DateTime fin)? _temporada;

    /// <summary>1.2: la temporada de la Bóveda del Brujo (pública, sin clave): su nombre y cuándo acaba (UTC). Se lee como mucho cada 6 h.</summary>
    public static async Task<(string titulo, DateTime fin)?> Temporada()
    {
        if (_temporada is { } t && DateTime.UtcNow - t.leida < TimeSpan.FromHours(6) && t.fin > DateTime.UtcNow) return (t.titulo, t.fin);
        try
        {
            using var doc = await Pedir("wizardsvault", null);
            var r = doc.RootElement;
            if (!r.TryGetProperty("end", out var fin) || !DateTime.TryParse(fin.GetString(), System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var f)) return null;
            _temporada = (DateTime.UtcNow, r.TryGetProperty("title", out var ti) ? ti.GetString() ?? "" : "", f);
            return (_temporada.Value.titulo, f);
        }
        catch (Exception ex) { Registro.Escribir("wizardsvault: " + ex.Message); return _temporada is { } v ? (v.titulo, v.fin) : null; }
    }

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
            // 0.9.11: un lote de logros que ya no existen da 404 siempre: se apuntan sin puntos y no se vuelven a pedir
            catch (InvalidOperationException ex) when (ex.Message.Contains("(404)")) { lock (_topes) foreach (var i in lote) _topes.TryAdd(i, 0); }
            catch (Exception ex) { lock (errores) errores.Add("achievements (topes): " + ex.Message); }
        }
        lock (_topes) return ids.Where(_topes.ContainsKey).ToDictionary(i => i, i => _topes[i]);
    }

    private static int _ultimaClave;

    /// <param name="anterior">
    /// La lectura anterior (de la misma clave): lo que falle esta vez se toma de ahí. Antes, si el banco o los logros fallaban un
    /// minuto (429, 503), durante ese minuto desaparecían de las rutas, «¿dónde lo tengo?» y el avance de tus objetivos.
    /// </param>
    public static async Task<DatosCuenta> Leer(string clave, DatosCuenta? anterior = null)
    {
        var inicioLectura = DateTime.Now;   // 0.9.12: la hora de la lectura es la de antes de pedir (ver Fecha más abajo)
        // Otra clave: nada de la cuenta anterior. La guardada en el PC ya se comprobó que es de esta clave al cargarla
        if (clave.GetHashCode() != _ultimaClave && anterior is not { Guardada: true }) anterior = null;
        // Lo diario o semanal de la lectura anterior no vale si hubo un reinicio en medio (no se dan por hechos los jefes de ayer)
        if (anterior is not null) anterior = CuentaGuardada.Caducar(anterior, DateTime.UtcNow);
        var fallidas = new HashSet<string>();
        Exception? errorCuenta = null;
        string[] permisos;
        if (PermisosVigentes(clave, DateTime.UtcNow)) permisos = _permisos!.Value.permisos;
        else
        {
            try { (_, permisos) = await Validar(clave); _permisos = (clave.GetHashCode(), permisos, DateTime.UtcNow); }
            // Si al renovar los permisos la API falla un momento (429, 503, sin red), se siguen usando los de antes de esta clave:
            // antes ese fallo tiraba la lectura entera de la cuenta. Una clave rechazada (401/403) sí se dice.
            catch (Exception ex) when (_permisos is { } viejos && viejos.clave == clave.GetHashCode()
                                       && !(ex is InvalidOperationException ie && (ie.Message.Contains("(401)") || ie.Message.Contains("(403)"))))
            {
                permisos = viejos.permisos;
                Registro.Escribir("Permisos de la clave (se usan los de antes): " + ex.Message);
            }
        }
        bool P(string p) => permisos.Contains(p);
        var errores = new List<string>();

        // Cada petición es independiente: si una falla, el resto sigue.
        async Task<JsonDocument?> Intentar(string ruta)
        {
            try
            {
                // 1.1: con una sesión de farmeo en marcha, las bolsas de los personajes se leen al día (si no, llegaban hasta 5 min tarde
                // y al depositar o vender algo contaba dos veces)
                if (!Reutilizar.ContainsKey(ruta)) return await Pedir(ruta, clave);
                if (ruta == RutaPersonajes && PersonajesAlDia)
                {
                    var alDia = await PedirBytes(ruta, clave);
                    GuardarRespuesta(ruta, clave, alDia, DateTime.UtcNow);
                    GuardarCopiaPersonajes(clave, alDia);   // 1.9: si no, al terminar la sesión volvía la copia de antes de empezarla
                    return JsonDocument.Parse(alDia);
                }
                if (SirveLaGuardada(ruta, clave, DateTime.UtcNow, out var guardada)) return JsonDocument.Parse(guardada);
                // Personajes (lo que más tarda: hasta 11 s en frío): si hay una copia, aunque sea vieja, se usa ya y la nueva se pide aparte
                if (ruta == RutaPersonajes && CopiaVieja(clave, out var vieja))
                {
                    // Si renovarlos viene fallando, se dice: antes los personajes de hace días salían como si fueran de ahora
                    if (_falloPersonajes is not null) lock (errores) errores.Add($"{ruta}: se enseñan los de la última vez (no se pudieron renovar)");
                    Renovar(clave);
                    return JsonDocument.Parse(vieja);
                }
                var bytes = await PedirBytes(ruta, clave);
                GuardarRespuesta(ruta, clave, bytes, DateTime.UtcNow);
                if (ruta == RutaPersonajes) GuardarCopiaPersonajes(clave, bytes);
                return JsonDocument.Parse(bytes);
            }
            catch (Exception ex) { lock (errores) { errores.Add($"{ruta}: {ex.Message}"); fallidas.Add(ruta); if (ruta == "account") errorCuenta = ex; } return null; }
        }

        // Cada parte se interpreta por separado: si la API cambia la forma de un dato, se pierde esa parte y no toda la lectura
        // (antes un campo nuevo o que faltaba en la Bóveda tiraba la lectura entera, cada minuto)
        void Seguro(string ruta, Action a)
        {
            try { a(); }
            catch (Exception ex) { lock (errores) { errores.Add($"{ruta}: datos con otra forma ({ex.GetType().Name})"); fallidas.Add(ruta); } }
        }
        bool Usar(string ruta) => anterior is not null && fallidas.Any(f => f.Split('?')[0] == ruta.Split('?')[0]);
        T Leido<T>(string ruta, Func<T> f, T siFalla)
        {
            try { return f(); }
            catch (Exception ex) { lock (errores) { errores.Add($"{ruta}: datos con otra forma ({ex.GetType().Name})"); fallidas.Add(ruta); } return siFalla; }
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
        var tBovedaE = P("progression") ? Intentar("account/wizardsvault/special?lang=es") : Task.FromResult<JsonDocument?>(null);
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
                Seguro("account/achievements", () => {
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
                });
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
                // Ligado al usarlo (a la cuenta o a un personaje): sigue siendo tuyo para tus rutas, pero no se puede vender.
                // Antes se valoraba a precio de mercado y salía en «Qué vender»
                bool ligado = o.TryGetProperty("binding", out var b) && b.ValueKind == JsonValueKind.String;
                Uno(id, n, ligado && !lugar.EndsWith(DatosCuenta.Puesto) ? lugar + DatosCuenta.Ligado : lugar);
                Engarzados(o, lugar);
            }
        }
        // 0.9.13: las runas, sigilos e infusiones puestos en una pieza también son tuyos (antes «¿Dónde lo tengo?» decía que no tenías
        // esa infusión cara que llevas en la armadura). No se sugiere venderlos
        void Engarzados(JsonElement o, string lugar)
        {
            foreach (var campo in new[] { "upgrades", "infusions" })
                if (o.TryGetProperty(campo, out var ups) && ups.ValueKind == JsonValueKind.Array)
                    foreach (var u in ups.EnumerateArray())
                        if (u.ValueKind == JsonValueKind.Number) Uno(u.GetInt32(), 1, lugar + DatosCuenta.Engarzado);
        }
        void Uno(int id, int n, string lugar)
        {
            if (n <= 0) return;
            objetos[id] = objetos.GetValueOrDefault(id) + n;
            var l = lugares.TryGetValue(id, out var x) ? x : lugares[id] = new();
            int i = l.FindIndex(p => p.Item1 == lugar);
            if (i >= 0) l[i] = (lugar, l[i].Item2 + n); else l.Add((lugar, n));
        }
        using (var d = tBanco.Result) if (d is not null) Seguro("account/bank", () => Guardar(d.RootElement, "Banco"));
        using (var d = tMateriales.Result) if (d is not null) Seguro("account/materials", () => Guardar(d.RootElement, "Almacén de materiales"));
        using (var d = tCompartido.Result) if (d is not null) Seguro("account/inventory", () => Guardar(d.RootElement, "Inventario compartido"));

        // Personajes (y sus bolsas)
        var personajes = new List<Personaje>();
        using (var doc = tPersonajes.Result)
            if (doc is not null)
                foreach (var pj in doc.RootElement.EnumerateArray())
                Seguro("characters?ids=all", () =>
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
                            {
                                Uno(eid.GetInt32(), e.TryGetProperty("count", out var ec) ? ec.GetInt32() : 1, nombre + DatosCuenta.Puesto);
                                Engarzados(e, nombre);
                            }
                    var disc = pj.TryGetProperty("crafting", out var cr)
                        ? cr.EnumerateArray().Select(x => new Disciplina(x.GetProperty("discipline").GetString() ?? "", x.GetProperty("rating").GetInt32(), x.GetProperty("active").GetBoolean())).ToList()
                        : new();
                    personajes.Add(new Personaje(nombre, pj.GetProperty("profession").GetString() ?? "", pj.GetProperty("race").GetString() ?? "",
                        pj.GetProperty("level").GetInt32(), pj.GetProperty("age").GetInt32() / 3600, disc,
                        pj.TryGetProperty("created", out var creado) && creado.ValueKind == JsonValueKind.String && creado.TryGetDateTime(out var cd) ? cd : default));
                });

        var cartera = new List<(int, int)>();
        using (var d = tCartera.Result)
            if (d is not null)
                cartera = Leido("account/wallet", () => d.RootElement.EnumerateArray().Select(x => (x.GetProperty("id").GetInt32(), x.GetProperty("value").GetInt32())).ToList(), cartera);

        var maestrias = new List<Maestria>();
        using (var d = tMaestrias.Result)
            if (d is not null && d.RootElement.TryGetProperty("totals", out var tot))
                maestrias = Leido("account/mastery/points", () => tot.EnumerateArray().Select(x => new Maestria(x.GetProperty("region").GetString() ?? "",
                    x.GetProperty("earned").GetInt32(), x.GetProperty("spent").GetInt32())).ToList(), maestrias);

        int legendarias;
        using (var d = tLegendarias.Result)
        {
            legendarias = Leido("account/legendaryarmory", () => d?.RootElement.GetArrayLength() ?? 0, 0);
            if (d is not null) Seguro("account/legendaryarmory", () => Guardar(d.RootElement, DatosCuenta.Armeria));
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
                // La especial no tiene premio final: se cuentan las tareas hechas
                if (!r.TryGetProperty("meta_progress_current", out var actual))
                    return new Boveda(tareas.Count(t => t.Reclamada || t.Actual >= t.Total), tareas.Count, true, tareas);
                return new Boveda(actual.GetInt32(), r.GetProperty("meta_progress_complete").GetInt32(),
                    r.GetProperty("meta_reward_claimed").GetBoolean(), tareas,
                    r.TryGetProperty("meta_reward_astral", out var astral) && astral.ValueKind == JsonValueKind.Number ? astral.GetInt32() : 0);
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
                Seguro("commerce/delivery", () =>
                {
                    oroPorRecoger = d.RootElement.GetProperty("coins").GetInt32();
                    objPorRecoger = d.RootElement.GetProperty("items").EnumerateArray().Sum(x => x.GetProperty("count").GetInt32());
                    // Lo comprado que espera en la entrega del Bazar ya es tuyo
                    Guardar(d.RootElement.GetProperty("items"), DatosCuenta.Entrega);
                });
        int compras, ventas;
        using (var d = tCompras.Result) compras = Leido("commerce/transactions/current/buys", () => d?.RootElement.GetArrayLength() ?? 0, 0);
        using (var d = tVentas.Result) ventas = Leido("commerce/transactions/current/sells", () => d?.RootElement.GetArrayLength() ?? 0, 0);

        // Lo que falló esta vez, de la lectura anterior: objetos de ese lugar, logros, personajes, cartera…
        bool completada = anterior is not null && fallidas.Count > 0;
        if (completada) Completar(anterior!);
        // 0.9.11: si fallaron los logros, los repetibles vienen de la lectura anterior: sus topes se piden ahora (antes se pedían antes
        // de rellenarlos y tus puntos de logro bajaban miles, y así se guardaban)
        if (completada && fallidas.Contains("account/achievements")) topes = await TopesDe(repeticiones.Keys, errores);
        void Completar(DatosCuenta a)
        {
            static string SinLigado(string l) => l.EndsWith(DatosCuenta.Ligado) ? l[..^DatosCuenta.Ligado.Length]
                : l.EndsWith(DatosCuenta.Engarzado) ? l[..^DatosCuenta.Engarzado.Length] : l;
            bool F(string r) => fallidas.Any(f => f.Split('?')[0] == r.Split('?')[0]);
            string? Fuente(string lugar) => lugar switch
            {
                "Banco" => "account/bank", "Almacén de materiales" => "account/materials", "Inventario compartido" => "account/inventory",
                _ when lugar == DatosCuenta.Armeria => "account/legendaryarmory", _ when lugar == DatosCuenta.Entrega => "commerce/delivery",
                _ => "characters?ids=all",
            };
            // 0.9.12: de los personajes, solo los que no se leyeron esta vez. Antes, si fallaba uno, los objetos de todos (ya leídos)
            // se sumaban otra vez: cantidades dobles y algún «¡Conseguiste…!» falso
            var leidos = personajes.Select(p => p.Nombre).ToHashSet();
            static string Dueno(string l) => l.EndsWith(DatosCuenta.Puesto) ? l[..^DatosCuenta.Puesto.Length] : l;
            foreach (var (id, ls) in a.Ubicaciones)
                foreach (var (lugar, n) in ls)
                {
                    var fuente = Fuente(SinLigado(lugar))!;
                    if (F(fuente) && !(fuente == "characters?ids=all" && leidos.Contains(Dueno(SinLigado(lugar))))) Uno(id, n, lugar);
                }
            if (F("account/achievements"))
            {
                logros.UnionWith(a.LogrosHechos);
                foreach (var (k, v) in a.AvanceLogros) avance.TryAdd(k, v);
                foreach (var (k, v) in a.PasosHechos) pasosHechos.TryAdd(k, v);
                foreach (var (k, v) in a.Repeticiones) repeticiones.TryAdd(k, v);
            }
            if (F("characters?ids=all")) personajes.AddRange(a.Personajes.Where(p => !leidos.Contains(p.Nombre)));   // los que faltan, no solo si faltan todos
            if (F("account/wallet")) cartera = a.Cartera.ToList();
            if (F("account/mastery/points")) maestrias = a.Maestrias.ToList();
            if (F("account/legendaryarmory")) legendarias = a.Legendarias;
            if (F("commerce/delivery")) { oroPorRecoger = a.BazarOroPorRecoger; objPorRecoger = a.BazarObjetosPorRecoger; }
            if (F("commerce/transactions/current/buys")) compras = a.BazarCompras;
            if (F("commerce/transactions/current/sells")) ventas = a.BazarVentas;
        }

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
            BovedaDiaria = Leido("account/wizardsvault/daily", () => LeerBoveda(tBovedaD.Result), null) ?? (Usar("account/wizardsvault/daily?lang=es") ? anterior!.BovedaDiaria : null),
            BovedaSemanal = Leido("account/wizardsvault/weekly", () => LeerBoveda(tBovedaS.Result), null) ?? (Usar("account/wizardsvault/weekly?lang=es") ? anterior!.BovedaSemanal : null),
            BovedaEspecial = Leido("account/wizardsvault/special", () => LeerBoveda(tBovedaE.Result), null) ?? (Usar("account/wizardsvault/special?lang=es") ? anterior!.BovedaEspecial : null),
            TiendaBoveda = Leido("account/wizardsvault/listings", () => LeerTienda(tTienda.Result), new()) is { Count: > 0 } tb ? tb
                : Usar("account/wizardsvault/listings") ? anterior!.TiendaBoveda : new(),
            RecetasConocidas = Leido("account/recipes", () => LeerRecetas(tRecetas.Result), null) ?? (Usar("account/recipes") ? anterior!.RecetasConocidas : null),
            PermisosClave = permisos,
            JefesHoy = Leido("account/worldbosses", () => Lista(tJefes.Result), Array.Empty<string>()) is { Length: > 0 } j ? j : Usar("account/worldbosses") ? anterior!.JefesHoy : Array.Empty<string>(),
            MazmorrasHoy = Leido("account/dungeons", () => Lista(tMazmorras.Result), Array.Empty<string>()) is { Length: > 0 } mz ? mz : Usar("account/dungeons") ? anterior!.MazmorrasHoy : Array.Empty<string>(),
            IncursionesSemana = Leido("account/raids", () => Lista(tIncursiones.Result), Array.Empty<string>()) is { Length: > 0 } ir ? ir : Usar("account/raids") ? anterior!.IncursionesSemana : Array.Empty<string>(),
            CofresMapaHoy = Leido("account/mapchests", () => Lista(tCofres.Result), Array.Empty<string>()) is { Length: > 0 } cm ? cm : Usar("account/mapchests") ? anterior!.CofresMapaHoy : Array.Empty<string>(),
            ArtesaniaHoy = Leido("account/dailycrafting", () => Lista(tArtesania.Result), Array.Empty<string>()) is { Length: > 0 } ar ? ar : Usar("account/dailycrafting") ? anterior!.ArtesaniaHoy : Array.Empty<string>(),
            BazarOroPorRecoger = oroPorRecoger,
            BazarObjetosPorRecoger = objPorRecoger,
            BazarCompras = compras,
            BazarVentas = ventas,
            Errores = errores,
            // 0.9.11: se puede guardar si no falló nada de verdad, o si lo que falló se rellenó con la lectura anterior. Antes un aviso
            // («personajes de la última vez», topes de logros) impedía guardar cuenta.json durante horas. Los topes, sí: sin ellos
            // los puntos de logro salen más bajos
            // 0.9.12: la hora de antes de pedir: una lectura empezada a las 23:59:58 trae lo de ayer y no puede contar como de después
            // del reinicio (antes llevaba la hora del final, 00:00:06, y los jefes de ayer seguían «hechos» todo el día)
            Fecha = inicioLectura,
            // 0.9.17: y si lo que se usó para rellenar estaba también a medias, tampoco (tras cambiar de clave, dos lecturas seguidas con los
            // logros fallando contaban como completas y luego se celebraba un logro de hace años)
            // 1.0: por partes: es completa si lo que falla ahora se leyó bien la vez anterior (antes, tras una lectura a medias, ya nunca)
            Completada = (fallidas.Count == 0 || completada && !fallidas.Any(f => anterior!.Errores.Any(e => e.StartsWith(f.Split('?')[0])))) && !errores.Any(e => e.StartsWith("achievements (topes)")),
        };
        cuenta?.Dispose();
        foreach (var e in errores) Registro.Escribir("API " + e);
        // Sin los datos básicos de la cuenta (sin conexión, la API caída) no hay lectura: antes salía una cuenta vacía, con 0 de oro,
        // que se apuntaba en tu historial y fijaba el «oro de la sesión» en 0
        if (errorCuenta is not null) throw errorCuenta;
        _ultimaClave = clave.GetHashCode();
        return datos;
    }

    /// <summary>"charged_quartz_crystal" → "Charged quartz crystal".</summary>
    private static string Bonito(string id) => id.Length == 0 ? id : char.ToUpper(id[0]) + id[1..].Replace('_', ' ');

    private static async Task<byte[]> PedirBytes(string ruta, string clave)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, ruta);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
        req.Headers.Add("X-Schema-Version", "2022-03-23T19:00:00.000Z");
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        using var res = await Http.SendAsync(req, limite.Token);
        var bytes = await res.Content.ReadAsByteArrayAsync(limite.Token);
        if (res.IsSuccessStatusCode) return bytes;
        if ((int)res.StatusCode is 401 or 403) OlvidarPermisos();
        throw new InvalidOperationException($"API de GW2 ({(int)res.StatusCode})");
    }

    /// <summary>
    /// 1.1: los desafíos de héroe que ya hizo un personaje (characters/:id/heropoints), con el mismo número estable que los puntos del
    /// mapa (<see cref="Exploracion.Mapas.IdDesafio"/>). Null si no se pudo leer (sin clave, sin permiso, sin conexión).
    /// </summary>
    /// <summary>1.1: leer los personajes siempre al día (lo pide una sesión de farmeo en marcha).</summary>
    public static bool PersonajesAlDia { get; set; }

    public static async Task<HashSet<int>?> DesafiosHechos(string personaje)
    {
        if (personaje.Length == 0 || AlmacenClave.Cargar() is not { } clave) return null;
        try
        {
            using var doc = await Pedir($"characters/{Uri.EscapeDataString(personaje)}/heropoints", clave);
            var h = doc.RootElement.EnumerateArray().Select(x => Exploracion.Mapas.IdDesafio(x.GetString())).OfType<int>().ToHashSet();
            // 3.3: visto en diciembre de 2026: la API responde «ninguno» para todos los personajes, también los de nivel 80. Vacío es «no se sabe»
            return h.Count == 0 ? null : h;
        }
        catch (Exception ex) { Registro.Escribir("Desafíos de héroe: " + ex.Message); return null; }
    }

    /// <summary>3.3: los puntos de dominio que ya tiene tu cuenta (sus números son los del mapa).</summary>
    public static async Task<HashSet<int>?> DominioHechos()
    {
        if (AlmacenClave.Cargar() is not { } clave) return null;
        try
        {
            using var doc = await Pedir("account/mastery/points", clave);
            return doc.RootElement.TryGetProperty("unlocked", out var u) ? u.EnumerateArray().Select(x => x.GetInt32()).ToHashSet() : null;
        }
        catch (Exception ex) { Registro.Escribir("Puntos de dominio: " + ex.Message); return null; }
    }

    /// <summary>3.3: las misiones de la historia que ya hizo ese personaje.</summary>
    public static async Task<HashSet<int>?> MisionesHechas(string personaje)
    {
        if (personaje.Length == 0 || AlmacenClave.Cargar() is not { } clave) return null;
        try
        {
            using var doc = await Pedir($"characters/{Uri.EscapeDataString(personaje)}/quests", clave);
            return doc.RootElement.EnumerateArray().Select(x => x.GetInt32()).ToHashSet();
        }
        catch (Exception ex) { Registro.Escribir("Misiones hechas: " + ex.Message); return null; }
    }

    private static async Task<JsonDocument> Pedir(string ruta, string? clave, string esquema = "2022-03-23T19:00:00.000Z")
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, ruta);
        if (clave is not null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
        req.Headers.Add("X-Schema-Version", esquema);
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        using var res = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, limite.Token);
        if (res.IsSuccessStatusCode)
        {
            // Se interpreta directamente del flujo: sin copiar antes toda la respuesta a un texto
            await using var flujo = await res.Content.ReadAsStreamAsync(limite.Token);
            return await JsonDocument.ParseAsync(flujo, cancellationToken: limite.Token);
        }
        if ((int)res.StatusCode is 401 or 403) OlvidarPermisos();
        var cuerpo = await res.Content.ReadAsStringAsync(limite.Token);
        throw new InvalidOperationException($"API de GW2 ({(int)res.StatusCode}): {MensajeCorto(cuerpo)}");
    }

    /// <summary>
    /// El texto de error de la API en una línea: su campo «text» si es JSON; si no (en mantenimiento llega una página HTML entera),
    /// los primeros 100 caracteres sin saltos. Antes la página entera iba al registro cada minuto y lo llenaba.
    /// </summary>
    internal static string MensajeCorto(string cuerpo)
    {
        try { using var e = JsonDocument.Parse(cuerpo); if (e.RootElement.TryGetProperty("text", out var t) && t.GetString() is { } s) return s; } catch { }
        var plano = System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(cuerpo, "<[^>]*>", " "), @"\s+", " ").Trim();
        return plano.Length <= 100 ? plano : plano[..100] + "…";
    }
}

/// <summary>Guarda la clave cifrada con la cuenta de Windows del usuario (DPAPI).</summary>
public static class AlmacenClave
{
    private static string Ruta => Path.Combine(Guias.Rutas.Datos, "clave.bin");

    public static string? Cargar()
    {
        if (!File.Exists(Ruta)) return null;
        try
        {
            var datos = Dpapi.Descifrar(File.ReadAllBytes(Ruta));
            return System.Text.Encoding.UTF8.GetString(datos);
        }
        catch (Exception ex)
        {
            // Antes no quedaba rastro: una clave que Windows ya no puede descifrar (otro usuario, perfil restaurado) parecía «sin clave»
            if (!_avisado) { _avisado = true; Registro.Escribir("No se pudo leer clave.bin (habrá que pegar la clave otra vez): " + ex.Message); }
            return null;
        }
    }

    private static bool _avisado;

    public static void Guardar(string? clave)
    {
        if (string.IsNullOrWhiteSpace(clave)) { File.Delete(Ruta); return; }
        // A un .tmp y luego se cambia: un corte a medias no deja una clave rota
        File.WriteAllBytes(Ruta + ".tmp", Dpapi.Cifrar(System.Text.Encoding.UTF8.GetBytes(clave.Trim())));
        File.Move(Ruta + ".tmp", Ruta, true);
        _avisado = false;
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
                File.AppendAllText(Ruta, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + $"  {texto}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
