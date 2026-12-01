using AlfaWars.Api;

namespace AlfaWars.Datos;

/// <summary>
/// Puntos de logro como los cuenta el juego: los niveles alcanzados de cada logro, las veces que se repitieron los repetibles
/// (hasta su tope) y los puntos de los antiguos logros diarios y mensuales, que la API da aparte.
/// </summary>
public static class PuntosLogro
{
    /// <summary>Grupo «Logros históricos»: retirados y de eventos que ya no vuelven. No se pueden terminar.</summary>
    public const string GrupoHistorico = "A9F7378E-9C8A-48CC-9505-3094E661D5F6";

    /// <summary>Puntos de un logro. <paramref name="tope"/>: el máximo que da un repetible (int.MaxValue si no tiene; -1 si no se sabe).</summary>
    public static int DeLogro(Logro l, bool hecho, int actual, int repetido = 0, int tope = -1)
    {
        if (l.Niveles is null || l.PuntosNivel is null) return 0;
        int ahora = hecho ? l.Puntos : l.Niveles.Zip(l.PuntosNivel).Where(t => actual >= t.First).Sum(t => t.Second);
        // Sin saber el tope no se suman las repeticiones: mejor quedarse corto que inventar puntos
        if (repetido <= 0 || tope < 0) return ahora;
        return (int)Math.Min((long)repetido * l.Puntos + ahora, tope);
    }

    public static int Total(Catalogo cat, DatosCuenta c) =>
        cat.Logros.Sum(l => DeLogro(l, c.LogrosHechos.Contains(l.Id), c.AvanceLogros.GetValueOrDefault(l.Id).hechos,
            c.Repeticiones.GetValueOrDefault(l.Id), c.TopesRepetibles.TryGetValue(l.Id, out var t) ? t : -1))
        + c.PuntosDiarios + c.PuntosMensuales;

    /// <summary>¿Está en «Logros históricos»? (ya no se puede conseguir)</summary>
    public static bool Historico(Catalogo cat, Logro l) =>
        cat.CategoriaDe.GetValueOrDefault(l.Id) is { } c && cat.Grupos.Any(g => g.Id == GrupoHistorico && g.Categorias.Contains(c.Id));

    /// <summary>¿Puede salir en «casi completados»? Ni históricos ni los que el propio juego deja fuera de esa lista.</summary>
    public static bool ParaCasi(Catalogo cat, Logro l) => !Historico(cat, l) && l.Flags?.Contains("IgnoreNearlyComplete") != true
        && !l.Oculto;   // 0.9.12: los ocultos tampoco (el juego no los enseña hasta hacerlos: era un destripe)
}
