using System.Text.Json;

namespace AlfaWars.Api;

/// <summary>1.3: tu partida de Mundo contra Mundo: puntos de victoria, la escaramuza en curso, bajas y muertes de los tres equipos.</summary>
public sealed record PartidaMcM(string Id, DateTime Inicio, DateTime Fin, string Color,
    Dictionary<string, int> Victoria, Dictionary<string, int> Bajas, Dictionary<string, int> Muertes,
    int Escaramuza, Dictionary<string, int> PuntosEscaramuza, Dictionary<string, int> EquipoPorColor)
{
    /// <summary>Región por el número de la partida («1-x» Norteamérica, «2-x» Europa).</summary>
    public string Region => Id.StartsWith("2-") ? "eu" : "na";
    /// <summary>Tu puesto por puntos de victoria (1 a 3).</summary>
    public int Puesto => 1 + Victoria.Count(v => v.Key != Color && v.Value > Victoria.GetValueOrDefault(Color));
}

/// <summary>1.3: tu JcJ: rango, victorias y derrotas, la liga y las últimas partidas.</summary>
public sealed record ResumenJcJ(int Rango, int Victorias, int Derrotas, int Abandonos, string? Liga, string? Division, int? Rating,
    List<(DateTime fin, string resultado, string profesion, int nuestros, int suyos, string modo)> Partidas);

public sealed partial class ClienteGw2
{
    /// <summary>Los equipos de McM en español (no están en la API: lista de la wiki, API:2/wvw/guilds/:region, leída el 1-12-2026).</summary>
    public static readonly IReadOnlyDictionary<int, string> EquiposMcM = new Dictionary<int, string>
    {
        [11001] = "Mugulú", [11002] = "Descanso de Rall", [11003] = "Dominio de Tormento", [11004] = "Puerto de Yohlon", [11005] = "Tumba de Drascir",
        [11006] = "Sala del Juicio", [11007] = "Trono de Balthazar", [11008] = "Templo de Dwayna", [11009] = "Prisión de Abaddon", [11010] = "Catedral de la Sangre",
        [11011] = "Invernadero de Lutgardis", [11012] = "Bosquemusgoso",
        [12001] = "Skrittsburgo", [12002] = "Valle de la Fortuna", [12003] = "Bosques Silenciosos", [12004] = "Loma de Ettin", [12005] = "Dominio de la Angustia",
        [12006] = "Palawadan", [12007] = "Barranco de Hematites", [12008] = "Ciudadela de la Escarcha", [12009] = "Dragrimmar", [12010] = "Puerta de Grenth",
        [12011] = "Espejo de Lyssa", [12012] = "Cúpula de Melandru", [12013] = "Biblioteca de Kormir", [12014] = "Gran Aviario", [12015] = "Bava Nisos",
    };

    public static string NombreEquipo(int id) => EquiposMcM.TryGetValue(id, out var n) ? n : $"equipo {id}";

    private static Dictionary<string, int> Colores(JsonElement e) =>
        new[] { "red", "blue", "green" }.Where(c => e.TryGetProperty(c, out _)).ToDictionary(c => c, c => e.GetProperty(c).GetInt32());

    // 1.3: Hoy y Cuenta se repintan a menudo (cada minuto, con cada lectura): lo de estas tarjetas se guarda un rato y no se vuelve a pedir
    private static (int equipo, DateTime cuando, Task<PartidaMcM?> t)? _partida;
    private static (DateTime cuando, Task<Dictionary<string, DateTime>> t)? _reasignacion;
    private static (string cuenta, DateTime cuando, Task<List<string>?> t)? _nodos;
    private static (string cuenta, DateTime cuando, Task<ResumenJcJ?> t)? _jcj;
    private static (string cuenta, DateTime cuando, Task<int> t)? _equipo;

    /// <summary>1.9: si una consulta terminó sin nada (un 429, sin conexión), se vuelve a intentar a los 2 minutos, no a la hora.</summary>
    private static bool Fresca<T>(DateTime cuando, Task<T> t, TimeSpan vida) =>
        DateTime.UtcNow - cuando < (t.IsCompletedSuccessfully && t.Result is not null && !(t.Result is int n && n < 0) ? vida : TimeSpan.FromMinutes(2));

    /// <summary>
    /// Tu equipo de McM: «wvw.team_id» de /v2/account. Solo sale con el esquema de 2024-07-20 o posterior (el resto de la app pide el de
    /// 2022, que no lo trae), así que se pide aparte y una vez por cuenta y sesión. Solo necesita el permiso «account». 0 si no lo da.
    /// </summary>
    public static Task<int> Equipo(DatosCuenta c)
    {
        if (_equipo is { } e && e.cuenta == c.Cuenta && (!e.t.IsCompleted || Fresca(e.cuando, e.t, TimeSpan.FromHours(1)))) return e.t;
        var t = LeerEquipo();
        _equipo = (c.Cuenta, DateTime.UtcNow, t);
        return t;

        static async Task<int> LeerEquipo()
        {
            if (AlmacenClave.Cargar() is not { } clave) return -1;
            try
            {
                using var doc = await Pedir("account", clave, "2024-07-20T01:00:00.000Z");
                return doc.RootElement.TryGetProperty("wvw", out var w) && w.TryGetProperty("team_id", out var t) && t.ValueKind == JsonValueKind.Number ? t.GetInt32() : 0;
            }
            catch (Exception ex) { Registro.Escribir("McM (equipo): " + ex.Message); return -1; }   // −1: no se pudo leer (se reintenta pronto)
        }
    }

    /// <summary>La partida de tu equipo (pública, sin clave), guardada 3 minutos. Null si no se pudo leer o el equipo no juega.</summary>
    public static Task<PartidaMcM?> Partida(int equipo)
    {
        if (_partida is { } p && p.equipo == equipo && DateTime.UtcNow - p.cuando < TimeSpan.FromMinutes(3) && !p.t.IsFaulted) return p.t;
        var t = LeerPartidaApi(equipo);
        _partida = (equipo, DateTime.UtcNow, t);
        return t;
    }

    private static async Task<PartidaMcM?> LeerPartidaApi(int equipo)
    {
        if (equipo <= 0) return null;
        try
        {
            using var doc = await Pedir($"wvw/matches?world={equipo}", null);
            return LeerPartida(doc.RootElement, equipo);
        }
        catch (Exception ex) { Registro.Escribir("McM: " + ex.Message); return null; }
    }

    internal static PartidaMcM? LeerPartida(JsonElement r, int equipo)
    {
        string? color = null;
        var porColor = new Dictionary<string, int>();
        foreach (var c in new[] { "red", "blue", "green" })
        {
            if (!r.GetProperty("all_worlds").TryGetProperty(c, out var lista)) continue;
            var ids = lista.EnumerateArray().Select(x => x.GetInt32()).ToList();
            if (ids.Contains(equipo)) color = c;
            // el equipo de la reestructuración es el 11xxx/12xxx (los otros números son los antiguos mundos)
            porColor[c] = ids.FirstOrDefault(i => i is >= 11000 and < 13000);
        }
        if (color is null) return null;
        var esc = r.GetProperty("skirmishes").EnumerateArray().LastOrDefault();
        return new PartidaMcM(r.GetProperty("id").GetString() ?? "", r.GetProperty("start_time").GetDateTime().ToUniversalTime(), r.GetProperty("end_time").GetDateTime().ToUniversalTime(), color,
            Colores(r.GetProperty("victory_points")), Colores(r.GetProperty("kills")), Colores(r.GetProperty("deaths")),
            esc.ValueKind == JsonValueKind.Object ? esc.GetProperty("id").GetInt32() : 0,
            esc.ValueKind == JsonValueKind.Object ? Colores(esc.GetProperty("scores")) : new(), porColor);
    }

    /// <summary>Cuándo se rehacen los equipos de McM (pública): por región, «na» y «eu». Guardado 1 hora.</summary>
    public static Task<Dictionary<string, DateTime>> Reasignacion()
    {
        if (_reasignacion is { } r && DateTime.UtcNow - r.cuando < TimeSpan.FromHours(1)) return r.t;
        var t = LeerReasignacion();
        _reasignacion = (DateTime.UtcNow, t);
        return t;
    }

    private static async Task<Dictionary<string, DateTime>> LeerReasignacion()
    {
        try
        {
            using var doc = await Pedir("wvw/timers/teamAssignment", null);
            return doc.RootElement.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String)
                .ToDictionary(p => p.Name, p => p.Value.GetDateTime().ToUniversalTime());
        }
        catch (Exception ex) { Registro.Escribir("McM (reasignación): " + ex.Message); return new(); }
    }

    /// <summary>Los nodos de recolección de tu residencia (con los permisos «progression» y «unlocks»; si no, null sin preguntar a la API).</summary>
    public static Task<List<string>?> NodosCasa(DatosCuenta c)
    {
        if (_nodos is { } n && n.cuenta == c.Cuenta && (!n.t.IsCompleted || Fresca(n.cuando, n.t, TimeSpan.FromMinutes(30)))) return n.t;   // antes, con cada lectura (cada minuto)
        var t = LeerNodos(c);
        _nodos = (c.Cuenta, DateTime.UtcNow, t);
        return t;
    }

    private static async Task<List<string>?> LeerNodos(DatosCuenta c)
    {
        if (!c.PermisosClave.Contains("progression") || !c.PermisosClave.Contains("unlocks") || AlmacenClave.Cargar() is not { } clave) return null;
        try
        {
            using var doc = await Pedir("account/home/nodes", clave);
            return doc.RootElement.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0).ToList();
        }
        catch (Exception ex) { Registro.Escribir("Residencia: " + ex.Message); return null; }
    }

    private static (string cuenta, int gastados, DateTime cuando, Task<Dictionary<int, int>?> t)? _niveles;

    /// <summary>
    /// 2.1: tus maestrías por región: los puntos (de la lectura de la cuenta), los niveles de cada pista (account/masteries, guardados
    /// 10 minutos) y lo que cuesta cada uno. Con el permiso «progression»; sin él, null sin preguntar. También queda como el último leído.
    /// </summary>
    public static async Task<List<Datos.RegionMaestrias>?> ResumenMaestrias(DatosCuenta c)
    {
        if (!c.PermisosClave.Contains("progression")) return null;
        Task<Dictionary<int, int>?> tNiveles;
        // Si gastaste puntos (lo dice la lectura de la cuenta), los niveles guardados ya no valen: se vuelven a pedir
        int gastados = c.Maestrias.Sum(m => m.Gastados);
        if (_niveles is { } n && n.cuenta == c.Cuenta && n.gastados == gastados && (!n.t.IsCompleted || Fresca(n.cuando, n.t, TimeSpan.FromMinutes(10)))) tNiveles = n.t;
        else { tNiveles = LeerNiveles(); _niveles = (c.Cuenta, gastados, DateTime.UtcNow, tNiveles); }
        var tPistas = Personajes.Fichas.PistasMaestria();
        try { await Task.WhenAll(tNiveles, tPistas); } catch { }
        if (!tNiveles.IsCompletedSuccessfully || tNiveles.Result is not { } niveles || !tPistas.IsCompletedSuccessfully || tPistas.Result is not { } pistas) return null;
        var r = Datos.Maestrias.Resumen(pistas, niveles, c.Maestrias);
        Datos.Maestrias.Recordar(c.Cuenta, r);
        return r;

        static async Task<Dictionary<int, int>?> LeerNiveles()
        {
            if (AlmacenClave.Cargar() is not { } clave) return null;
            try { using var doc = await Pedir("account/masteries", clave); return Datos.Maestrias.LeerCuenta(doc.RootElement); }
            catch (Exception ex) { Registro.Escribir("Maestrías: " + ex.Message); return null; }
        }
    }

    /// <summary>Tu JcJ (con el permiso «pvp»; sin él, null sin preguntar a la API, que daría 403 y olvidaría los permisos).</summary>
    public static Task<ResumenJcJ?> JcJ(DatosCuenta c)
    {
        if (_jcj is { } j && j.cuenta == c.Cuenta && (!j.t.IsCompleted || Fresca(j.cuando, j.t, TimeSpan.FromMinutes(10)))) return j.t;   // antes hasta 5 consultas con cada lectura
        var t = LeerJcJ(c);
        _jcj = (c.Cuenta, DateTime.UtcNow, t);
        return t;
    }

    private static async Task<ResumenJcJ?> LeerJcJ(DatosCuenta c)
    {
        if (!c.PermisosClave.Contains("pvp") || AlmacenClave.Cargar() is not { } clave) return null;
        try
        {
            using var stats = await Pedir("pvp/stats", clave);
            var s = stats.RootElement;
            var agg = s.GetProperty("aggregate");
            int Leer(JsonElement e, string n) => e.TryGetProperty(n, out var v) ? v.GetInt32() : 0;
            string? liga = null, division = null; int? rating = null;
            try
            {
                using var st = await Pedir("pvp/standings", clave);
                // La temporada más reciente con datos: por su fecha de inicio (el orden de standings no está garantizado)
                using var temporadas = await Pedir("pvp/seasons?ids=all", null);
                var inicio = temporadas.RootElement.EnumerateArray().Where(x => x.TryGetProperty("id", out _) && x.TryGetProperty("start", out _))
                    .ToDictionary(x => x.GetProperty("id").GetString() ?? "", x => x.GetProperty("start").GetDateTime());
                var ultima = st.RootElement.EnumerateArray().Where(x => x.TryGetProperty("season_id", out _))
                    .OrderBy(x => inicio.GetValueOrDefault(x.GetProperty("season_id").GetString() ?? "")).LastOrDefault();
                if (ultima.ValueKind == JsonValueKind.Object && ultima.GetProperty("current") is var cur)
                {
                    rating = cur.TryGetProperty("rating", out var ra) && ra.ValueKind == JsonValueKind.Number ? ra.GetInt32() : null;
                    using var temp = await Pedir($"pvp/seasons/{Uri.EscapeDataString(ultima.GetProperty("season_id").GetString() ?? "")}?lang=es", null);
                    liga = temp.RootElement.GetProperty("name").GetString();
                    int d = cur.TryGetProperty("division", out var dv) ? dv.GetInt32() : -1;
                    var divs = temp.RootElement.GetProperty("divisions");
                    if (d >= 0 && d < divs.GetArrayLength()) division = divs[d].GetProperty("name").GetString();
                }
            }
            catch (Exception ex) { Registro.Escribir("JcJ (liga): " + ex.Message); }
            var partidas = new List<(DateTime, string, string, int, int, string)>();
            try
            {
                using var g = await Pedir("pvp/games?ids=all", clave);
                foreach (var x in g.RootElement.EnumerateArray())
                {
                    var equipo = x.GetProperty("team").GetString() ?? "";
                    var puntos = x.GetProperty("scores");
                    int nuestros = puntos.TryGetProperty(equipo.ToLowerInvariant(), out var n) ? n.GetInt32() : 0;
                    int suyos = puntos.TryGetProperty(equipo.Equals("Red", StringComparison.OrdinalIgnoreCase) ? "blue" : "red", out var o) ? o.GetInt32() : 0;
                    partidas.Add((x.GetProperty("ended").GetDateTime().ToUniversalTime(), x.GetProperty("result").GetString() ?? "",
                        x.GetProperty("profession").GetString() ?? "", nuestros, suyos, x.TryGetProperty("rating_type", out var rt) ? rt.GetString() ?? "" : ""));
                }
            }
            catch (Exception ex) { Registro.Escribir("JcJ (partidas): " + ex.Message); }
            return new ResumenJcJ(Leer(s, "pvp_rank"), Leer(agg, "wins"), Leer(agg, "losses"), Leer(agg, "desertions") + Leer(agg, "forfeits"),
                liga, division, rating, partidas.OrderByDescending(p => p.Item1).ToList());
        }
        catch (Exception ex) { Registro.Escribir("JcJ: " + ex.Message); return null; }
    }
}
