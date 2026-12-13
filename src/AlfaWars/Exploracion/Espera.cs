using AlfaWars.Juego;

namespace AlfaWars.Exploracion;

/// <summary>3.8: mientras esperas a un evento: algo corto y cerca que dé tiempo a hacer, y cuándo hay que volver.</summary>
public static class Espera
{
    /// <summary>A pie y con cuestas, 4 m/s. 3.9: si ya se midió tu velocidad, la tuya.</summary>
    internal const double APie = 240;
    /// <summary>Lo que lleva cada cosa al llegar, en minutos.</summary>
    internal static double Hacerlo(TipoPunto t) => t switch { TipoPunto.Desafio => 2, TipoPunto.Vista => 1, TipoPunto.Maestria => 1.5, _ => 0.2 };
    internal static double Minutos(double metros, double metrosMinuto = APie) => metros / Math.Max(60, metrosMinuto);

    /// <summary>Lo mejor que da tiempo a hacer y volver con 2 minutos de margen. Null si no hay nada (o falta poco para el evento).</summary>
    public static (Punto punto, double metros)? Mejor(EstadoJugador j, IEnumerable<Punto> pendientes, double faltan, double metrosMinuto = APie)
    {
        if (faltan < 5) return null;
        return pendientes.Where(p => p.Tipo is TipoPunto.Desafio or TipoPunto.Vista or TipoPunto.PuntoRuta or TipoPunto.Interes or TipoPunto.Maestria)
            .Select(p => (p, m: (double)Mapas.Rumbo(j, p).metros))
            .Where(x => 2 * Minutos(x.m, metrosMinuto) + Hacerlo(x.p.Tipo) + 2 <= faltan)
            .OrderBy(x => x.p.Tipo switch { TipoPunto.Desafio or TipoPunto.Maestria => 0, TipoPunto.Vista => 1, _ => 2 }).ThenBy(x => x.m)
            .Select(x => ((Punto, double)?)x).FirstOrDefault();
    }

    /// <summary>¿Hay que volver ya? Cuando lo que falta es lo que se tarda en llegar y un minuto más.</summary>
    public static bool Volver(double metrosAlEvento, double faltan, double metrosMinuto = APie) => faltan <= Minutos(metrosAlEvento, metrosMinuto) + 1.5;
}
