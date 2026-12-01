using AlfaWars.Api;

namespace AlfaWars.Datos;

/// <summary>
/// 1.2: el plan de la temporada de la Bóveda del Brujo: cuánto queda, cuánta aclamación astral puedes ganar aún y si te alcanza para lo
/// que te queda por comprar de esta temporada antes de que cambie la tienda. La fecha de fin sale de /v2/wizardsvault (pública).
/// </summary>
public static class TemporadaBoveda
{
    /// <summary>La cartera no guarda más de 1.300 de aclamación astral.</summary>
    public const int Tope = 1300;

    public sealed record Plan(DateTime FinUtc, int Dias, int Diarias, int Semanales, int Tienes, int PorGanar, int CosteQueda, List<OfertaBoveda> PorComprar)
    {
        /// <summary>Lo que tendrías al final si no gastas nada (sin contar el tope).</summary>
        public int AlFinal => Tienes + PorGanar;
        /// <summary>Lo que te faltaría para comprarlo todo (0 si te alcanza).</summary>
        public int Faltan => Math.Max(0, CosteQueda - AlFinal);
    }

    /// <summary>Reinicios diarios (00:00 UTC) que quedan antes del fin, sin contar el día de hoy.</summary>
    public static int Diarias(DateTime ahoraUtc, DateTime finUtc) => finUtc <= ahoraUtc ? 0
        : Math.Max(0, (int)Math.Ceiling((finUtc - ahoraUtc.Date.AddDays(1)).TotalDays));   // reinicios antes del fin (si acaba a las 00:00, ese no)

    /// <summary>Reinicios semanales (lunes 07:30 UTC) que quedan antes del fin.</summary>
    public static int Semanales(DateTime ahoraUtc, DateTime finUtc)
    {
        int n = 0;
        var d = ahoraUtc.Date.AddHours(7.5);
        while (d.DayOfWeek != DayOfWeek.Monday || d <= ahoraUtc) d = d.AddDays(1).Date.AddHours(7.5);
        for (; d < finUtc; d = d.AddDays(7)) n++;
        return n;
    }

    private static int Pendiente(Boveda? b, int meta) => b is null ? 0
        : b.Tareas.Where(t => !t.Reclamada).Sum(t => t.Aclamacion) + (b.MetaReclamada ? 0 : meta);

    private static int Entera(Boveda? b) => b is null ? 0 : b.Tareas.Sum(t => t.Aclamacion) + b.MetaAclamacion;

    public static Plan? Calcular(DateTime ahoraUtc, DateTime finUtc, DatosCuenta c)
    {
        if (finUtc <= ahoraUtc) return null;
        int diarias = Diarias(ahoraUtc, finUtc), semanales = Semanales(ahoraUtc, finUtc);
        // Lo de hoy y esta semana que aún no reclamaste, más las diarias y semanales que vienen (con lo que dan hoy) y las especiales
        int porGanar = Pendiente(c.BovedaDiaria, c.BovedaDiaria?.MetaAclamacion ?? 0) + diarias * Entera(c.BovedaDiaria)
                     + Pendiente(c.BovedaSemanal, c.BovedaSemanal?.MetaAclamacion ?? 0) + semanales * Entera(c.BovedaSemanal)
                     + Pendiente(c.BovedaEspecial, 0);
        // Lo de esta temporada con límite que te queda (las de temporadas anteriores siguen en «Legado»)
        var porComprar = c.TiendaBoveda.Where(o => o.Tipo != "Legacy" && o.Limite is int && o.Quedan > 0 && o.Coste > 0)
            .OrderBy(o => o.Tipo == "Featured" ? 0 : 1).ThenByDescending(o => o.Coste).ToList();
        int coste = porComprar.Sum(o => o.Coste * o.Quedan);
        int tienes = (int)Math.Min(int.MaxValue, c.Cartera.FirstOrDefault(w => w.id == 63).valor);
        return new Plan(finUtc, (int)Math.Ceiling((finUtc - ahoraUtc).TotalDays), diarias, semanales, tienes, porGanar, coste, porComprar);
    }
}
