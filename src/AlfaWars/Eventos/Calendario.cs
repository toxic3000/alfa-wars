using System.IO;
using System.Net.Http;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Guias;

namespace AlfaWars.Eventos;

/// <summary>Una fase de un grupo de eventos (p. ej. «Megadestroyer» dentro de «World bosses»).</summary>
public sealed record Fase(int Clave, string Nombre, string Enlace, string? Chat);

/// <summary>Un grupo de eventos de la wiki: un mapa con su ciclo de metaeventos, los jefes del mundo, etc.</summary>
public sealed record Grupo(string Id, string Nombre, string Categoria, Dictionary<int, Fase> Fases, (int fase, int min)[] Parcial, (int fase, int min)[] Patron);

/// <summary>Una vez concreta que ocurre un evento.</summary>
public sealed record Ocurrencia(Grupo Grupo, Fase Fase, DateTime InicioUtc, int Minutos)
{
    public DateTime FinUtc => InicioUtc.AddMinutes(Minutos);
    public string Clave => $"{Grupo.Id}:{Fase.Clave}";
    public bool EnCurso(DateTime ahoraUtc) => ahoraUtc >= InicioUtc && ahoraUtc < FinUtc;
}

/// <summary>
/// Horario de jefes del mundo y metaeventos. Los datos son los del temporizador de la wiki de GW2 (GNU FDL 1.2):
/// vienen incluidos en la app y se refrescan una vez por semana con una sola consulta.
/// </summary>
public static class Calendario
{
    private const string UrlWiki = "https://wiki.guildwars2.com/api.php?action=query&prop=revisions&rvprop=content|timestamp&rvslots=main&format=json&titles=Widget:Event_timer/data.json";
    private static readonly HttpClient Http = CrearHttp();
    private static List<Grupo>? _grupos;

    public static string Version { get; private set; } = "";
    public static string Fecha { get; private set; } = "";

    private static HttpClient CrearHttp()
    {
        var h = new HttpClient { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 20_000_000 };   // la wiki: con tope
        h.DefaultRequestHeaders.UserAgent.ParseAdd($"AlfaWars/{AlfaWars.App.VersionCorta} (herramienta de fans para GW2; github.com/toxic3000/alfa-wars)");
        return h;
    }

    private static string RutaGuardada => Path.Combine(Rutas.Datos, "eventos.json");
    private static string RutaIncluida => Path.Combine(Rutas.GuiasIncluidas, "eventos.json");

    /// <summary>Los grupos de eventos (los más nuevos que haya en el PC; si no, los incluidos en la app).</summary>
    public static List<Grupo> Grupos
    {
        get
        {
            if (_grupos is not null) return _grupos;
            // 3.9: el más nuevo de los dos (antes, el guardado siempre, aunque la app trajera uno más reciente tras actualizarla)
            foreach (var ruta in Orden(RutaGuardada, RutaIncluida))
            {
                try
                {
                    if (!File.Exists(ruta)) continue;
                    _grupos = Leer(File.ReadAllText(ruta));
                    if (_grupos.Count > 0) return _grupos;
                }
                catch (Exception ex) { Registro.Escribir($"eventos.json ({ruta}): {ex.Message}"); }
            }
            return _grupos = new();
        }
    }

    /// <summary>3.9: primero el archivo más reciente (el que no existe, al final).</summary>
    internal static string[] Orden(string guardada, string incluida) =>
        File.Exists(guardada) && File.Exists(incluida) && File.GetLastWriteTimeUtc(incluida) > File.GetLastWriteTimeUtc(guardada) ? new[] { incluida, guardada } : new[] { guardada, incluida };

    /// <summary>Convierte el JSON de la wiki en grupos (internal para las pruebas).</summary>
    internal static List<Grupo> Leer(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var raiz = doc.RootElement;
        if (raiz.TryGetProperty("config", out var cfg) && cfg.TryGetProperty("version", out var v)) Version = v.GetString() ?? "";
        if (raiz.TryGetProperty("_fuente", out var f) && f.TryGetProperty("fecha", out var fe)) Fecha = fe.GetString() ?? "";
        var r = new List<Grupo>();
        foreach (var g in raiz.GetProperty("events").EnumerateObject())
        {
            var e = g.Value;
            var nombre = e.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            if (nombre.Length == 0) continue;   // la fila «t» es la regla de tiempo del widget
            var fases = new Dictionary<int, Fase>();
            foreach (var s in e.GetProperty("segments").EnumerateObject())
            {
                var sn = s.Value.TryGetProperty("name", out var x) ? x.GetString() ?? "" : "";
                if (sn.Length == 0) continue;
                fases[int.Parse(s.Name)] = new Fase(int.Parse(s.Name), sn, s.Value.TryGetProperty("link", out var l) ? l.GetString() ?? sn : sn,
                    s.Value.TryGetProperty("chatlink", out var c) ? c.GetString()?.Trim() is { Length: > 0 } cl ? cl : null : null);   // 3.7: la wiki trae « [&BLQAAAA=]» con un espacio delante
            }
            var seq = e.GetProperty("sequences");
            static (int, int)[] Tramo(JsonElement a) => a.EnumerateArray().Select(t => (t.GetProperty("r").GetInt32(), t.GetProperty("d").GetInt32())).ToArray();
            r.Add(new Grupo(g.Name, nombre, e.TryGetProperty("category", out var cat) ? cat.GetString() ?? "" : "", fases, Tramo(seq.GetProperty("partial")), Tramo(seq.GetProperty("pattern"))));
        }
        return r;
    }

    /// <summary>
    /// Todas las veces que ocurre cada evento en un día UTC. El día empieza a las 00:00 UTC con el tramo «parcial»
    /// y luego se repite el patrón hasta completar las 24 h (así funciona el temporizador de la wiki).
    /// </summary>
    // El horario de un día no cambia: se calcula una vez por día y lista de grupos (antes, el panel rehacía
    // tres días enteros de todos los eventos cada 5 s: ~480 KB de basura cada vez, el 85 % de lo que asignaba en reposo)
    private static readonly Dictionary<DateTime, List<Ocurrencia>> _dias = new();
    private static List<Grupo>? _diasDe;
    // Lo de cada día, también repartido por grupo: la línea de tiempo de Eventos pide un grupo cada vez (~65) y antes
    // se recorría el día entero comparando grupos campo a campo en cada petición (la mayor parte de los ~260 ms de la pestaña)
    private static readonly Dictionary<DateTime, Dictionary<Grupo, List<Ocurrencia>>> _porGrupo = new();

    /// <summary>Todo lo de un día UTC (de los grupos indicados, o de todos), en orden.</summary>
    public static List<Ocurrencia> Dia(DateTime diaUtc, IEnumerable<Grupo>? grupos = null)
    {
        var todos = Grupos;
        var lista = grupos as IReadOnlyCollection<Grupo> ?? grupos?.ToList();
        // Grupos sueltos que no son los del calendario (p. ej. en las pruebas): se calcula sin caché
        var deTodos = new HashSet<Grupo>(todos, ReferenceEqualityComparer.Instance);
        if (lista is not null && !lista.All(deTodos.Contains)) return Calcular(diaUtc, lista);
        List<Ocurrencia> dia;
        lock (_dias)
        {
            if (!ReferenceEquals(_diasDe, todos)) { _dias.Clear(); _porGrupo.Clear(); _diasDe = todos; }
            if (!_dias.TryGetValue(diaUtc.Date, out dia!))
            {
                if (_dias.Count >= 4) { var viejo = _dias.Keys.Min(); _dias.Remove(viejo); _porGrupo.Remove(viejo); }
                _dias[diaUtc.Date] = dia = Calcular(diaUtc, todos);
                var porGrupo = new Dictionary<Grupo, List<Ocurrencia>>(ReferenceEqualityComparer.Instance);
                foreach (var o in dia) (porGrupo.TryGetValue(o.Grupo, out var l) ? l : porGrupo[o.Grupo] = new()).Add(o);
                _porGrupo[diaUtc.Date] = porGrupo;
            }
            if (lista is null || lista.Count == todos.Count) return dia;
            var indice = _porGrupo[diaUtc.Date];
            if (lista.Count == 1) return indice.TryGetValue(lista.First(), out var uno) ? uno : new();
            var set = new HashSet<Grupo>(lista, ReferenceEqualityComparer.Instance);
            return dia.Where(o => set.Contains(o.Grupo)).ToList();
        }
    }

    private static List<Ocurrencia> Calcular(DateTime diaUtc, IEnumerable<Grupo> grupos)
    {
        var inicio = diaUtc.Date;
        var r = new List<Ocurrencia>();
        foreach (var g in grupos)
        {
            int t = 0;
            void Añadir((int fase, int min) x)
            {
                // Algunos tramos de la wiki pasan de las 24 h (p. ej. jefes difíciles: 25,5 h) para que su gráfico se vea seguido;
                // lo que cae al día siguiente lo pone ese día, no este.
                if (t < 1440 && g.Fases.TryGetValue(x.fase, out var f) && x.min > 0) r.Add(new Ocurrencia(g, f, inicio.AddMinutes(t), x.min));
                t += x.min;
            }
            foreach (var x in g.Parcial) Añadir(x);
            if (g.Patron.Sum(x => x.min) <= 0) continue;
            while (t < 1440) foreach (var x in g.Patron) { if (t >= 1440) break; Añadir(x); }
        }
        return r.OrderBy(o => o.InicioUtc).ToList();
    }

    /// <summary>Lo que está en curso o empieza en las próximas horas (cruza la medianoche UTC).</summary>
    public static List<Ocurrencia> Proximos(DateTime ahoraUtc, double horas, IEnumerable<Grupo>? grupos = null)
    {
        var lista = grupos?.ToList();
        var hasta = ahoraUtc.AddHours(horas);
        var dias = new List<Ocurrencia>();
        // El día anterior (lo que sigue en curso), hoy y los siguientes que caigan dentro de la ventana
        for (var d = ahoraUtc.Date.AddDays(-1); d < hasta; d = d.AddDays(1))
            foreach (var o in Dia(d, lista))
                if (o.FinUtc > ahoraUtc && o.InicioUtc < hasta) dias.Add(o);
        // Un evento que empieza antes de las 00:00 UTC y sigue después aparece también al principio del día siguiente (así viene en
        // los datos de la wiki): es el mismo, y se queda solo el que empezó antes. Antes salía dos veces y el aviso sonaba dos veces.
        return SinRepetir(dias.OrderBy(o => o.InicioUtc).ThenBy(o => o.Grupo.Nombre, StringComparer.Ordinal)).ToList();
    }

    /// <summary>Quita las copias de un evento que cruza la medianoche UTC (misma fase y misma hora de fin).</summary>
    public static IEnumerable<Ocurrencia> SinRepetir(IEnumerable<Ocurrencia> ordenadas)
    {
        var vistas = new HashSet<(string, DateTime)>();
        foreach (var o in ordenadas) if (vistas.Add((o.Clave, o.FinUtc))) yield return o;
    }

    /// <summary>La próxima vez (o la actual) de una fase concreta.</summary>
    public static Ocurrencia? Siguiente(string claveFase, DateTime ahoraUtc, IReadOnlyList<Ocurrencia>? proximas48 = null) =>
        (proximas48 ?? Proximos(ahoraUtc, 48)).FirstOrDefault(o => o.Clave == claveFase);

    /// <summary>Refresca los datos desde la wiki si los guardados tienen más de 7 días (una sola consulta).</summary>
    public static async Task Actualizar(bool forzar = false)
    {
        if (!forzar && File.Exists(RutaGuardada) && DateTime.Now - File.GetLastWriteTime(RutaGuardada) < TimeSpan.FromDays(7)) return;
        try
        {
            using var doc = JsonDocument.Parse(await Http.GetStringAsync(UrlWiki));
            var rev = doc.RootElement.GetProperty("query").GetProperty("pages").EnumerateObject().First().Value.GetProperty("revisions")[0];
            var contenido = rev.GetProperty("slots").GetProperty("main").GetProperty("*").GetString() ?? "";
            using var datos = JsonDocument.Parse(contenido);
            var conFuente = new Dictionary<string, object>
            {
                ["config"] = datos.RootElement.GetProperty("config").Clone(),
                ["events"] = datos.RootElement.GetProperty("events").Clone(),
                ["_fuente"] = new { pagina = "https://wiki.guildwars2.com/wiki/Widget:Event_timer/data.json", fecha = rev.GetProperty("timestamp").GetString(), licencia = "GNU FDL 1.2" },
            };
            var json = JsonSerializer.Serialize(conFuente);
            if (Leer(json).Count < 10) throw new InvalidDataException("la wiki devolvió muy pocos eventos");
            ArchivoSeguro.Escribir(RutaGuardada, json);
            _grupos = null;   // la caché de días se rehace sola al cambiar la lista
        }
        catch (Exception ex) { Registro.Escribir("Eventos de la wiki: " + ex.Message + " (se siguen usando los guardados)"); }
    }

    // ---------------- traducciones y relaciones ----------------

    /// <summary>Categorías de la wiki en español.</summary>
    public static string Categoria(string c) => c switch
    {
        "Core Tyria" => "Tyria central", "Living World Season 2" => "Mundo viviente T2", "Living World Season 3" => "Mundo viviente T3",
        "Living World Season 4" => "Mundo viviente T4", "The Icebrood Saga" => "Sangre y Hielo", "Public Instances" => "Instancias públicas",
        "Special Events" => "Eventos especiales", _ => c,
    };

    /// <summary>Clave de la API (/v2/account/worldbosses) de un jefe del mundo, para saber si ya lo hiciste hoy.</summary>
    public static string? ClaveJefe(Fase f)
    {
        var n = f.Nombre.ToLowerInvariant();
        foreach (var (texto, clave) in new[]
        {
            ("taidha", "admiral_taidha_covington"), ("claw of jormag", "claw_of_jormag"), ("drakkar", "drakkar"), ("fire elemental", "fire_elemental"),
            ("jungle wurm", "great_jungle_wurm"), ("golem", "inquest_golem_mark_ii"), ("karka queen", "karka_queen"), ("megadestroyer", "megadestroyer"),
            ("titans", "mists_and_monsters_titans"), ("ulgoth", "modniir_ulgoth"), ("shadow behemoth", "shadow_behemoth"), ("svanir", "svanir_shaman_chief"),
            ("tequatl", "tequatl_the_sunless"), ("shatterer", "the_shatterer"), ("triple trouble", "triple_trouble_wurm"),
        })
            if (n.Contains(texto)) return clave;
        return null;
    }

    /// <summary>Id del punto de interés de un código de chat de mapa ([&amp;B…]): byte 0x04 y el id en 4 bytes.</summary>
    public static int? IdDeChat(string? chat)
    {
        chat = chat?.Trim();   // 3.8: en la wiki, alguno lleva un espacio delante (y ese evento se quedaba sin flecha)
        if (chat is null || !chat.StartsWith("[&") || !chat.EndsWith("]")) return null;
        try
        {
            var b = Convert.FromBase64String(chat[2..^1]);
            return b.Length >= 5 && b[0] == 0x04 ? BitConverter.ToInt32(b, 1) : null;
        }
        catch { return null; }
    }

    private static Dictionary<int, (string punto, string mapa)>? _puntos;
    private static Dictionary<string, string>? _mapasEs;
    private static Dictionary<int, string>? _mapasPorId;

    /// <summary>Nombre en español del mapa con ese id (null si aún no se cargaron los nombres).</summary>
    public static string? MapaPorId(uint id) => _mapasPorId?.GetValueOrDefault((int)id) is { Length: > 0 } n ? n : null;

    /// <summary>Nombre en español del punto de ruta y su mapa (de la API oficial; se pide una vez y se guarda).</summary>
    public static (string punto, string mapa)? Lugar(string? chat) =>
        IdDeChat(chat) is int id && _puntos?.TryGetValue(id, out var x) == true ? x : null;

    /// <summary>Nombre en español de un mapa a partir de su nombre en inglés (para los grupos de la wiki).</summary>
    /// <summary>Si ese nombre en inglés es un mapa conocido de la API.</summary>
    public static bool MapaPorNombre(string ingles) => _mapasEs?.ContainsKey(ingles) == true;

    public static string MapaEs(string ingles) => _mapasEs?.GetValueOrDefault(ingles) ?? ingles;

    public static async Task CargarNombres()
    {
        if (_puntos is not null) return;
        var ruta = Path.Combine(Rutas.Datos, "referencias", "puntos-es-2.json");
        var guardado = File.Exists(ruta) && DateTime.Now - File.GetLastWriteTime(ruta) < TimeSpan.FromDays(30)
            ? ArchivoSeguro.Leer(ruta, t => JsonSerializer.Deserialize<NombresGuardados>(t)) : null;
        if (guardado is not null) { _puntos = guardado.Puntos.ToDictionary(k => k.Key, k => (k.Value[0], k.Value[1])); _mapasEs = guardado.Mapas; _mapasPorId = guardado.PorId; return; }
        try
        {
            var puntos = new Dictionary<int, string[]>();
            foreach (var continente in new[] { 1, 2 })
            {
                using var doc = JsonDocument.Parse(await Http.GetStringAsync($"https://api.guildwars2.com/v2/continents/{continente}/floors/1?lang=es"));
                foreach (var reg in doc.RootElement.GetProperty("regions").EnumerateObject())
                    foreach (var m in reg.Value.GetProperty("maps").EnumerateObject())
                        foreach (var p in m.Value.GetProperty("points_of_interest").EnumerateObject())
                            if (p.Value.TryGetProperty("name", out var pn))
                                puntos[p.Value.GetProperty("id").GetInt32()] = new[] { pn.GetString() ?? "", m.Value.GetProperty("name").GetString() ?? "" };
            }
            var mapas = new Dictionary<string, string>();
            Dictionary<int, string> porIdEs;
            using (var en = JsonDocument.Parse(await Http.GetStringAsync("https://api.guildwars2.com/v2/maps?ids=all&lang=en")))
            using (var es = JsonDocument.Parse(await Http.GetStringAsync("https://api.guildwars2.com/v2/maps?ids=all&lang=es")))
            {
                var porId = es.RootElement.EnumerateArray().ToDictionary(m => m.GetProperty("id").GetInt32(), m => m.GetProperty("name").GetString() ?? "");
                porIdEs = porId;
                foreach (var m in en.RootElement.EnumerateArray())
                    mapas.TryAdd(m.GetProperty("name").GetString() ?? "", porId.GetValueOrDefault(m.GetProperty("id").GetInt32(), ""));
            }
            ArchivoSeguro.Escribir(ruta, JsonSerializer.Serialize(new NombresGuardados { Puntos = puntos, Mapas = mapas, PorId = porIdEs }));
            _puntos = puntos.ToDictionary(k => k.Key, k => (k.Value[0], k.Value[1]));
            _mapasEs = mapas;
            _mapasPorId = porIdEs;
        }
        catch (Exception ex)
        {
            Registro.Escribir("Nombres de puntos de ruta: " + ex.Message);
            // Sin conexión: los nombres guardados, aunque tengan más de 30 días; y si no hay, no se dan por cargados (se reintenta
            // la próxima vez). Antes, sin conexión al abrir, los nombres de los eventos se quedaban sin traducir toda la sesión.
            if (File.Exists(ruta) && ArchivoSeguro.Leer(ruta, t => JsonSerializer.Deserialize<NombresGuardados>(t)) is { } viejo)
            { _puntos = viejo.Puntos.ToDictionary(k => k.Key, k => (k.Value[0], k.Value[1])); _mapasEs = viejo.Mapas; _mapasPorId = viejo.PorId; }
        }
    }

    private sealed class NombresGuardados
    {
        public Dictionary<int, string[]> Puntos { get; set; } = new();
        public Dictionary<string, string> Mapas { get; set; } = new();
        public Dictionary<int, string> PorId { get; set; } = new();
    }

    // ---------------- 0.3.1 ----------------

    private static Dictionary<string, string>? _es;

    /// <summary>Tabla de nombres en español (internal para las pruebas).</summary>
    internal static Dictionary<string, string> TablaEs
    {
        get
        {
            if (_es is not null) return _es;
            try
            {
                var ruta = Rutas.Contenido("eventos-es.json");
                _es = File.Exists(ruta) ? LeerTablaEs(File.ReadAllText(ruta)) : new();
            }
            catch (Exception ex) { Registro.Escribir("eventos-es.json: " + ex.Message); _es = new(); }
            return _es;
        }
    }

    internal static Dictionary<string, string> LeerTablaEs(string json) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(json)!.Where(k => !k.Key.StartsWith('_')).ToDictionary(k => k.Key, k => k.Value);

    /// <summary>Nombre para mostrar: en español si lo hay (tabla propia o nombre de mapa de la API) o el original.</summary>
    public static string Nombre(Fase f, bool ingles = false) => Nombre(f.Nombre, ingles);

    public static string Nombre(string original, bool ingles = false)
    {
        if (ingles) return original;
        if (TablaEs.TryGetValue(original, out var es)) return es;
        var mapa = MapaEs(original);
        return mapa.Length > 0 ? mapa : original;
    }

    /// <summary>Id del cofre de meta de la API para un mapa («Dragon's Stand» → «dragons_stand»).</summary>
    public static string ClaveCofre(string mapa)
    {
        var n = mapa.ToLowerInvariant().Replace("'", "").Replace(":", "");
        if (n.StartsWith("the ")) n = n[4..];
        return string.Join('_', n.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Si hoy ya reclamaste el cofre de la meta de ese mapa (API: account/mapchests).</summary>
    public static bool CofreHecho(Grupo g, IEnumerable<string>? cofres = null)
    {
        var lista = cofres ?? Estado.Cuenta?.CofresMapaHoy;
        if (lista is null) return false;
        var clave = ClaveCofre(g.Nombre);
        // Antes nunca coincidía con lo que de verdad se guarda (con espacios), y en Eventos la meta no salía hecha en todo el día
        return lista.Select(c => c.Replace(' ', '_')).Any(c => c.StartsWith(clave + "_", StringComparison.OrdinalIgnoreCase) || c.StartsWith("the_" + clave + "_", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Fases que no son un evento en sí (descansos o el ciclo de día y noche).</summary>
    public static bool EsRelleno(Fase f) => f.Nombre is "Reset" or "Night" or "Day" or "Dawn" or "Dusk" or "Prep" or "(continued)" || f.Nombre.StartsWith("Preparation", StringComparison.OrdinalIgnoreCase);

    /// <summary>Hecho hoy: jefe del mundo según la API o cofre de la meta del mapa reclamado.</summary>
    /// <remarks>
    /// Solo cuenta para lo que empieza antes del próximo reinicio diario (lo de mañana aún no lo has hecho: antes salía con ✔ y
    /// se ocultaba). Y el jefe del mundo solo en los grupos de jefes: «Death-Branded Shatterer» de Jahai salía hecho al matar
    /// al Destructor de Tyria central.
    /// </remarks>
    public static bool Hecho(Ocurrencia o)
    {
        var proximo = Api.CuentaGuardada.UltimosReinicios(DateTime.UtcNow).diario.AddDays(1);
        if (o.InicioUtc >= proximo) return false;
        bool deJefes = o.Grupo.Id is "core-wb" or "core-hwb" || ClaveJefe(o.Fase) == "drakkar";
        return (deJefes && HechoHoy(o.Fase)) || (!EsRelleno(o.Fase) && o.Grupo.Categoria != "Core Tyria" && CofreHecho(o.Grupo));
    }

    /// <summary>«Tren de jefes»: los próximos jefes del mundo que aún no hiciste hoy, en orden.</summary>
    public static List<Ocurrencia> Tren(DateTime ahoraUtc, int cuantos = 8, Func<Fase, bool>? hecho = null)
    {
        hecho ??= HechoHoy;
        var jefes = Grupos.Where(g => g.Id is "core-wb" or "core-hwb");
        var proximo = Api.CuentaGuardada.UltimosReinicios(ahoraUtc).diario.AddDays(1);
        return Proximos(ahoraUtc, 6, jefes).Where(o => (o.InicioUtc >= ahoraUtc.AddMinutes(-3) || o.EnCurso(ahoraUtc)) && !(o.InicioUtc < proximo && hecho(o.Fase)))   // 0.9.12: y los que siguen en marcha
            .GroupBy(o => o.Fase.Nombre).Select(g => g.First()).OrderBy(o => o.InicioUtc).Take(cuantos).ToList();
    }

    /// <summary>
    /// 0.9.6: los favoritos se guardan como «grupo:número de fase» de la wiki. Si la wiki reordena las fases de un grupo, el número
    /// apunta a otro evento: con el nombre guardado de cada favorito se vuelve a encontrar (en su grupo y, si no, en cualquiera).
    /// Los favoritos sin nombre (de antes) se apuntan con el de ahora. Devuelve si cambió algo (para guardar).
    /// </summary>
    public static bool RepararFavoritos(HashSet<string> favoritos, Dictionary<string, string> nombres, IReadOnlyList<Grupo> grupos)
    {
        if (grupos.Count == 0) return false;
        var fases = grupos.SelectMany(g => g.Fases.Values.Where(f => f.Nombre.Length > 0).Select(f => (clave: $"{g.Id}:{f.Clave}", grupo: g.Id, nombre: f.Nombre))).ToList();
        var porClave = fases.ToDictionary(f => f.clave, f => f.nombre);
        // 0.9.9: se calcula a dónde va cada favorito de una vez y luego se cambia todo junto. Antes se movían de uno en uno: si dos
        // favoritos se intercambiaban en la wiki, ninguno se movía (el sitio del otro ya era favorito) y al quitar uno se iba el otro
        var destino = new Dictionary<string, (string clave, string nombre)>();
        var ocupadas = new HashSet<string>();
        foreach (var fav in favoritos.OrderBy(f => f, StringComparer.Ordinal))
        {
            var actual = porClave.GetValueOrDefault(fav);
            if (!nombres.TryGetValue(fav, out var guardado)) { if (actual is not null) { destino[fav] = (fav, actual); ocupadas.Add(fav); } continue; }
            if (actual == guardado) { destino[fav] = (fav, guardado); ocupadas.Add(fav); }
        }
        foreach (var fav in favoritos.Where(f => !destino.ContainsKey(f)).OrderBy(f => f, StringComparer.Ordinal))
        {
            var guardado = nombres.GetValueOrDefault(fav);
            var grupo = fav.Split(':')[0];
            var nueva = guardado is null ? null
                : fases.Where(f => f.nombre == guardado && !ocupadas.Contains(f.clave)).OrderByDescending(f => f.grupo == grupo).Select(f => f.clave).FirstOrDefault();
            // Ya no existe con ese nombre (o no se sabe cuál era): se queda donde estaba, sin tocar su nombre
            var (clave, nombre) = nueva is not null ? (nueva, guardado!) : (fav, guardado ?? porClave.GetValueOrDefault(fav) ?? "");
            destino[fav] = (clave, nombre);
            ocupadas.Add(clave);
        }
        var nuevosFav = destino.Values.Select(d => d.clave).ToHashSet();
        var nuevosNombres = destino.Values.Where(d => d.nombre.Length > 0).GroupBy(d => d.clave).ToDictionary(g => g.Key, g => g.First().nombre);
        bool cambio = !nuevosFav.SetEquals(favoritos) || nuevosNombres.Count != nombres.Count || nuevosNombres.Any(kv => nombres.GetValueOrDefault(kv.Key) != kv.Value);
        if (!cambio) return false;
        favoritos.Clear(); favoritos.UnionWith(nuevosFav);
        nombres.Clear(); foreach (var (k, v) in nuevosNombres) nombres[k] = v;
        return true;
    }

    /// <summary>Busca eventos por nombre (en español o inglés) o por mapa.</summary>
    public static bool Coincide(Ocurrencia o, string texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return true;
        var t = texto.Trim();
        return o.Fase.Nombre.Contains(t, StringComparison.OrdinalIgnoreCase) || Nombre(o.Fase).Contains(t, StringComparison.OrdinalIgnoreCase)
            || o.Grupo.Nombre.Contains(t, StringComparison.OrdinalIgnoreCase) || MapaEs(o.Grupo.Nombre).Contains(t, StringComparison.OrdinalIgnoreCase)
            || (Lugar(o.Fase.Chat)?.mapa.Contains(t, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    /// <summary>Calendario .ics con las próximas veces de tus favoritos (para Google Calendar, Outlook…).</summary>
    public static string Ics(IEnumerable<string> favoritos, DateTime desdeUtc, int dias = 7, IEnumerable<Grupo>? grupos = null, int avisoMin = 5)
    {
        var fav = favoritos.ToHashSet();
        const string N = "\r\n";
        var sb = new System.Text.StringBuilder();
        sb.Append("BEGIN:VCALENDAR" + N + "VERSION:2.0" + N + "PRODID:-//Alfa Wars//Eventos GW2//ES" + N + "CALSCALE:GREGORIAN" + N);
        foreach (var o in Proximos(desdeUtc, dias * 24, grupos).Where(o => fav.Contains(o.Clave) && o.InicioUtc < desdeUtc.AddDays(dias)))
        {
            var antes = sb.Length;
            static string F(DateTime d) => d.ToString("yyyyMMdd'T'HHmmss'Z'", System.Globalization.CultureInfo.InvariantCulture);
            static string E(string t) => t.Replace(@"\", @"\\").Replace(",", @"\,").Replace(";", @"\;").Replace("\r\n", @"\n").Replace("\n", @"\n").Replace("\r", @"\n");
            var lugar = Lugar(o.Fase.Chat) is { } l ? $"{l.mapa} · {l.punto}" : MapaEs(o.Grupo.Nombre);
            sb.Append("BEGIN:VEVENT" + N)
              .Append($"UID:{new string(o.Clave.Select(ch => char.IsAsciiLetterOrDigit(ch) ? ch : '-').ToArray())}-{F(o.InicioUtc)}@alfawars" + N)
              .Append($"DTSTAMP:{F(desdeUtc)}" + N + $"DTSTART:{F(o.InicioUtc)}" + N + $"DTEND:{F(o.FinUtc)}" + N)
              .Append($"SUMMARY:GW2 · {E(Nombre(o.Fase))}" + N)
              .Append($"LOCATION:{E(lugar)}" + N)
              .Append(o.Fase.Chat is null ? "" : $"DESCRIPTION:Punto de ruta {E(o.Fase.Chat)}" + N)
              .Append("BEGIN:VALARM" + N + $"TRIGGER:-PT{Math.Max(1, avisoMin)}M" + N + "ACTION:DISPLAY" + N + "DESCRIPTION:GW2" + N + "END:VALARM" + N)
              .Append("END:VEVENT" + N);
            var bloque = Plegar(sb.ToString(antes, sb.Length - antes), N);
            sb.Length = antes; sb.Append(bloque);
        }
        return sb.Append("END:VCALENDAR" + N).ToString();
    }

    /// <summary>
    /// Parte las líneas de más de 75 bytes como pide el formato de calendario (RFC 5545), sin cortar una letra con tilde por la
    /// mitad. Antes un «LOCATION» largo podía hacer que algún calendario rechazara el archivo.
    /// </summary>
    internal static string Plegar(string texto, string N)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var linea in texto.Split(N))
        {
            if (linea.Length == 0) continue;
            int bytes = 0; bool primera = true;
            var actual = new System.Text.StringBuilder();
            foreach (var r in linea.EnumerateRunes())
            {
                int b = r.Utf8SequenceLength;
                if (bytes + b > (primera ? 75 : 74)) { sb.Append(actual).Append(N).Append(' '); actual.Clear(); bytes = 0; primera = false; }
                actual.Append(r.ToString()); bytes += b;
            }
            sb.Append(actual).Append(N);
        }
        return sb.ToString();
    }

    /// <summary>Si ya hiciste hoy esa fase (solo se sabe para los jefes del mundo, con la API).</summary>
    public static bool HechoHoy(Fase f) =>
        ClaveJefe(f) is string k && Estado.Cuenta?.JefesHoy.Any(j => j.Replace(' ', '_').Equals(k, StringComparison.OrdinalIgnoreCase)) == true;
}
