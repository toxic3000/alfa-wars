using System.Globalization;

namespace AlfaWars.Datos;

/// <summary>
/// 1.7: cuentas del seguimiento de tus objetivos: cuánto avanzaste en una semana, a qué ritmo vas y cuándo terminarías a ese ritmo,
/// y cómo se guarda el historial (cada día los últimos 60, después uno por semana, hasta un año: una legendaria tarda meses).
/// </summary>
public static class Seguimiento
{
    private static DateTime Dia(string k) => Fechas.TryDia(k, out var d) ? d : DateTime.MinValue;   // 1.9: una fecha ilegible no rompe nada

    /// <summary>El punto más reciente de hace al menos «n» días; si no hay, el más antiguo anterior a hoy. Null si solo hay el de hoy.</summary>
    public static (DateTime dia, double valor)? Referencia(IReadOnlyDictionary<string, double> h, DateTime hoy, int n)
    {
        var anteriores = h.Where(x => Fechas.TryDia(x.Key, out var d) && d < hoy.Date).OrderBy(x => x.Key).ToList();   // 1.9: sin las ilegibles
        if (anteriores.Count == 0) return null;
        var limite = hoy.Date.AddDays(-n);
        var r = anteriores.LastOrDefault(x => Dia(x.Key) <= limite);
        if (r.Key is null) r = anteriores[0];
        return (Dia(r.Key), r.Value);
    }

    /// <summary>
    /// Avance en la última semana (o desde el primer día guardado, si es más reciente) y, al ritmo de los últimos 30 días, cuántos días
    /// faltan para terminar. El avance va de 0 a 1.
    /// </summary>
    public static (double cambio, int dias, int? diasParaTerminar) Ritmo(IReadOnlyDictionary<string, double> h, DateTime hoy, double ahora)
    {
        double cambio = 0; int dias = 0; int? fin = null;
        if (Referencia(h, hoy, 7) is { } s) { cambio = ahora - s.valor; dias = (int)(hoy.Date - s.dia).TotalDays; }
        if (Referencia(h, hoy, 30) is { } m && (hoy.Date - m.dia).TotalDays >= 3 && ahora < 1)
        {
            double porDia = (ahora - m.valor) / (hoy.Date - m.dia).TotalDays;
            if (porDia > 1e-6) fin = (int)Math.Ceiling((1 - ahora) / porDia - 1e-6);   // sin que 50,0000001 sea 51
        }
        return (cambio, dias, fin);
    }

    /// <summary>Cada día los últimos 60; antes, el primero de cada semana; y nada de hace más de un año.</summary>
    public static void Adelgazar(SortedDictionary<string, double> h, DateTime hoy)
    {
        var reciente = hoy.Date.AddDays(-60);
        var año = hoy.Date.AddDays(-366);
        var semanas = new HashSet<(int, int)>();
        foreach (var k in h.Keys.ToList())
        {
            var d = Dia(k);
            if (d < año) { h.Remove(k); continue; }   // también las ilegibles (MinValue)
            if (d >= reciente) continue;
            var semana = (ISOWeek.GetYear(d), ISOWeek.GetWeekOfYear(d));
            if (!semanas.Add(semana)) h.Remove(k);
        }
    }

    /// <summary>«3 semanas», «5 días», «4 meses».</summary>
    public static string Plazo(int dias) => dias switch
    {
        < 14 => dias == 1 ? "1 día" : $"{dias} días",
        < 90 => $"{Math.Round(dias / 7.0)} semanas",
        _ => $"{Math.Round(dias / 30.0)} meses",
    };
}
