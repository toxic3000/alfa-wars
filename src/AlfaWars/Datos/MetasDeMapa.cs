using AlfaWars.Eventos;
using AlfaWars.Objetivos;

namespace AlfaWars.Datos;

/// <summary>
/// 2.9: lo que piden tus rutas y sale jugando un metaevento concreto (las monedas de mapa de Heart of Thorns, los cofres diarios
/// del héroe…), con su metaevento del calendario. Así el plan y la armería dicen «Chak Gerent empieza en 25 min» cuando te hace falta.
/// </summary>
public static class MetasDeMapa
{
    /// <summary>Lo que se consigue en el metaevento de un mapa: id del objeto → clave de la fase del calendario y el mapa.</summary>
    public static readonly IReadOnlyDictionary<int, (string fase, string mapa)> PorObjeto = new Dictionary<int, (string, string)>
    {
        [69434] = ("hot-vb:1", "Umbral Verdeante"),          // Botella de aceite de aeronave: «Night and the Enemy»
        [69432] = ("hot-ab:2", "Valle Áurico"),              // Montón de polvo áurico: Octovine
        [69392] = ("hot-td:2", "Profundidades Enredadas"),   // Chispa de línea ley: Chak Gerent
    };

    /// <summary>Los cofres diarios del héroe, por el mapa de su nombre («Umbral Verdeante: Cofre de elección del héroe»).</summary>
    public static readonly IReadOnlyDictionary<string, string> CofrePorMapa = new Dictionary<string, string>
    {
        ["Umbral Verdeante"] = "hot-vb:1", ["Valle Áurico"] = "hot-ab:2", ["Profundidades Enredadas"] = "hot-td:2", ["Defensa del Dragón"] = "hot-ds:1",
    };

    /// <summary>La fase del calendario y el mapa de un paso de ruta, si sale de un metaevento conocido.</summary>
    public static (string fase, string mapa)? DeNodo(NodoRuta n)
    {
        if (PorObjeto.TryGetValue(n.Id, out var x)) return x;
        if (n.Nombre.Contains("Cofre de elección del héroe", StringComparison.OrdinalIgnoreCase)
            && n.Nombre.Split(':')[0].Trim() is var mapa && CofrePorMapa.TryGetValue(mapa, out var f)) return (f, mapa);
        return null;
    }

    /// <summary>Lo que falta de una ruta y sale de un metaevento: (objeto, cuántos, fase, mapa), sumado por objeto.</summary>
    public static List<(NodoRuta nodo, int faltan, string fase, string mapa)> DeRuta(NodoRuta raiz) =>
        GeneradorRuta.Recorrer(raiz).Where(n => n != raiz && n.Faltan > 0 && !n.Reutilizado).Select(n => (n, m: DeNodo(n))).Where(x => x.m is not null)
            .GroupBy(x => x.n.Id).Select(g => (g.First().n, g.Sum(x => x.n.Faltan), g.First().m!.Value.fase, g.First().m!.Value.mapa)).ToList();

    /// <summary>
    /// El próximo de esos metaeventos que empieza dentro de <paramref name="ventana"/> (o el que está en marcha, si empezó hace poco):
    /// la ocurrencia y lo que te da para la ruta. Null si ninguno.
    /// </summary>
    /// <param name="hecho">Revisión 2.9: si ya lo hiciste hoy (el cofre del día); solo cuenta para los cofres del héroe: las monedas de mapa
    /// se siguen consiguiendo después. Se mira antes de elegir (antes, uno hecho tapaba al siguiente).</param>
    public static (Ocurrencia o, NodoRuta nodo, int faltan, string mapa)? Proximo(IEnumerable<(NodoRuta nodo, int faltan, string fase, string mapa)> utiles,
        DateTime ahoraUtc, TimeSpan ventana, IReadOnlyList<Ocurrencia>? proximas = null, Func<Ocurrencia, bool>? hecho = null)
    {
        proximas ??= Calendario.Proximos(ahoraUtc, Math.Max(2, ventana.TotalHours + 1));
        return utiles.Select(u => (o: proximas.FirstOrDefault(o => o.Clave == u.fase && o.InicioUtc + TimeSpan.FromMinutes(5) >= ahoraUtc
                    && !(EsCofre(u.nodo) && hecho?.Invoke(o) == true)), u))
            .Where(x => x.o is not null && x.o.InicioUtc - ahoraUtc <= ventana)
            .OrderBy(x => x.o!.InicioUtc).Select(x => ((Ocurrencia, NodoRuta, int, string)?)(x.o!, x.u.nodo, x.u.faltan, x.u.mapa)).FirstOrDefault();
    }

    /// <summary>Un cofre diario del héroe (se da una vez al día por mapa).</summary>
    public static bool EsCofre(NodoRuta n) => n.Nombre.Contains("Cofre de elección del héroe", StringComparison.OrdinalIgnoreCase);

    /// <summary>«empieza en 25 min», «empezó hace 3 min», «empieza ya».</summary>
    public static string Cuando(Ocurrencia o, DateTime ahoraUtc)
    {
        var falta = o.InicioUtc - ahoraUtc;
        if (falta <= TimeSpan.Zero) { var hace = (int)Math.Floor(-falta.TotalMinutes); return hace == 0 ? "empieza ya" : $"empezó hace {hace} min"; }
        var m = Math.Max(1, (int)Math.Ceiling(falta.TotalMinutes));   // revisión 2.9: como los favoritos (nunca «en 0 min» antes de empezar)
        return m >= 60 ? $"empieza en {m / 60} h {m % 60:00} min" : $"empieza en {m} min";
    }
}
