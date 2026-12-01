using System.Text.Json;
using AlfaWars.Api;

namespace AlfaWars.Datos;

/// <summary>Un nivel de una pista de maestría: su nombre, los puntos de maestría y la experiencia que cuesta.</summary>
public sealed record NivelMaestria(string Nombre, int Puntos, int Exp);

/// <summary>Una pista de maestría (de /v2/masteries, pública): Planeo, Montura de raptor, Pesca…</summary>
public sealed record PistaMaestria(int Id, string Region, string Nombre, int Orden, List<NivelMaestria> Niveles);

/// <summary>El siguiente nivel de una pista que aún no has terminado.</summary>
public sealed record SiguienteMaestria(PistaMaestria Pista, int Hechos, NivelMaestria Nivel);

/// <summary>Tus maestrías de una región (expansión): los puntos y cada pista con los niveles que llevas.</summary>
public sealed record RegionMaestrias(string Region, int Ganados, int Gastados, List<(PistaMaestria pista, int hechos)> Pistas)
{
    public int SinGastar => Math.Max(0, Ganados - Gastados);
    public int NivelesHechos => Pistas.Sum(p => Math.Min(p.hechos, p.pista.Niveles.Count));
    public int NivelesTotal => Pistas.Sum(p => p.pista.Niveles.Count);
    public bool Terminada => Pistas.Count > 0 && NivelesHechos >= NivelesTotal;

    /// <summary>Los puntos de maestría que te faltan para terminar todas las pistas de la región.</summary>
    public int PuntosParaTodo => Pistas.Sum(p => p.pista.Niveles.Skip(p.hechos).Sum(n => n.Puntos));

    /// <summary>Los puntos que te faltan por conseguir (lo que cuesta terminarla menos lo que ya tienes sin gastar).</summary>
    public int PuntosPorConseguir => Math.Max(0, PuntosParaTodo - SinGastar);

    /// <summary>El siguiente nivel de cada pista sin terminar, en el orden del juego.</summary>
    public List<SiguienteMaestria> Siguientes =>
        Pistas.Where(p => p.hechos < p.pista.Niveles.Count).OrderBy(p => p.pista.Orden)
            .Select(p => new SiguienteMaestria(p.pista, p.hechos, p.pista.Niveles[p.hechos])).ToList();

    /// <summary>Los siguientes niveles que puedes pagar ya con tus puntos sin gastar (lo más barato primero). Falta la experiencia, que la API no da.</summary>
    public List<SiguienteMaestria> TeLlegaPara =>
        Siguientes.Where(s => s.Nivel.Puntos <= SinGastar).OrderBy(s => s.Nivel.Puntos).ThenBy(s => s.Pista.Orden).ToList();
}

/// <summary>
/// 2.1: tus maestrías. La API da los puntos por región (account/mastery/points, ya en la lectura de la cuenta), los niveles que llevas
/// de cada pista (account/masteries) y lo que cuesta cada nivel (masteries, público). Con eso: qué te falta, cuántos puntos tienes sin
/// gastar y para qué te llegan. La experiencia de la pista que entrenas no la da la API: por eso se dice «te llega para», no «puedes ya».
/// </summary>
public static class Maestrias
{
    /// <summary>La región de /v2/masteries («Sky») con el nombre que usa account/mastery/points («Secrets of the Obscure»).</summary>
    public static readonly IReadOnlyDictionary<string, string> RegionDeCuenta = new Dictionary<string, string>
    {
        ["Tyria"] = "Central Tyria", ["Maguuma"] = "Heart of Thorns", ["Desert"] = "Path of Fire", ["Tundra"] = "Icebrood Saga",
        ["Jade"] = "End of Dragons", ["Sky"] = "Secrets of the Obscure", ["Wild"] = "Janthir Wilds", ["Magic"] = "Visions of Eternity",
    };

    /// <summary>Las pistas de /v2/masteries?ids=all.</summary>
    public static List<PistaMaestria> LeerPistas(JsonElement todas)
    {
        var r = new List<PistaMaestria>();
        if (todas.ValueKind != JsonValueKind.Array) return r;
        foreach (var m in todas.EnumerateArray())
        {
            if (!m.TryGetProperty("id", out var id) || !m.TryGetProperty("levels", out var lv) || lv.ValueKind != JsonValueKind.Array) continue;
            string T(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            int N(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;
            var region = T(m, "region");
            r.Add(new PistaMaestria(id.GetInt32(), RegionDeCuenta.GetValueOrDefault(region, region), T(m, "name"), N(m, "order"),
                lv.EnumerateArray().Select(l => new NivelMaestria(T(l, "name"), N(l, "point_cost"), N(l, "exp_cost"))).ToList()));
        }
        return r;
    }

    /// <summary>
    /// Los niveles que llevas de cada pista (de /v2/account/masteries). «level» es el índice (desde 0) del último nivel desbloqueado:
    /// llevas level + 1. Las pistas sin ningún nivel no salen (llevas 0). Comprobado con una cuenta real: así cuadra con los puntos gastados.
    /// </summary>
    public static Dictionary<int, int> LeerCuenta(JsonElement lista)
    {
        var r = new Dictionary<int, int>();
        if (lista.ValueKind != JsonValueKind.Array) return r;
        foreach (var x in lista.EnumerateArray())
            if (x.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.Number)
                r[id.GetInt32()] = x.TryGetProperty("level", out var l) && l.ValueKind == JsonValueKind.Number ? l.GetInt32() + 1 : 0;
        return r;
    }

    /// <summary>Tus maestrías por región, en el orden de los puntos de tu cuenta (el del juego). Las regiones sin pistas conocidas, con sus puntos.</summary>
    public static List<RegionMaestrias> Resumen(IReadOnlyList<PistaMaestria> pistas, IReadOnlyDictionary<int, int> hechos, IReadOnlyList<Maestria> puntos)
    {
        var porRegion = pistas.GroupBy(p => p.Region).ToDictionary(g => g.Key, g => g.OrderBy(p => p.Orden).ToList());
        // Los puntos, con el mismo nombre de región que las pistas (por si la API los diera con el código: «Sky»)
        string Region(string r) => RegionDeCuenta.GetValueOrDefault(r, r);
        var orden = puntos.Select(p => Region(p.Region)).Concat(porRegion.Keys).Distinct().ToList();
        return orden.Select(region =>
        {
            var pt = puntos.FirstOrDefault(p => Region(p.Region) == region);
            var ps = porRegion.GetValueOrDefault(region) ?? new();
            return new RegionMaestrias(region, pt?.Ganados ?? 0, pt?.Gastados ?? 0,
                ps.Select(p => (p, Math.Min(hechos.GetValueOrDefault(p.Id), p.Niveles.Count))).ToList());
        }).Where(r => r.Pistas.Count > 0 || r.Ganados > 0).ToList();
    }

    /// <summary>Para el plan de hoy: la región con puntos sin gastar que ya te llegan para algo (la de más puntos), o null.</summary>
    public static (RegionMaestrias region, SiguienteMaestria siguiente)? ParaElPlan(IEnumerable<RegionMaestrias> resumen) =>
        resumen.Where(r => r.TeLlegaPara.Count > 0).OrderByDescending(r => r.SinGastar)
            .Select(r => ((RegionMaestrias, SiguienteMaestria)?)(r, r.TeLlegaPara[0])).FirstOrDefault();

    /// <summary>«3/7», «terminada».</summary>
    public static string Avance(int hechos, int total) => hechos >= total ? "terminada" : $"{hechos}/{total}";

    // ---- lo último leído (para el plan y la búsqueda, que no esperan a la API) ----

    private static (string cuenta, List<RegionMaestrias> r)? _ultimo;

    /// <summary>El último resumen de esta cuenta (null si aún no se leyó en esta sesión).</summary>
    public static List<RegionMaestrias>? Ultimo(string cuenta) => _ultimo is { } u && u.cuenta == cuenta ? u.r : null;

    public static void Recordar(string cuenta, List<RegionMaestrias> r) => _ultimo = (cuenta, r);
}
