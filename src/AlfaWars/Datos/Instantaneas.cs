using System.Globalization;
using System.IO;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Datos;

/// <summary>
/// Una foto del día de tu cuenta (la API solo da cómo estás ahora: la historia la guarda Alfa Wars). Lo de la cartera es null si la
/// clave no tiene el permiso «wallet» (no se inventa un 0). Cuenta: de qué cuenta es (solo en tu PC; no se enseña).
/// </summary>
public sealed record Instantanea(int Puntos, long? Oro, int? Karma, int? Laureles, int? Aclamacion, int Logros, int RangoMcM, int Fractales, int Horas)
{
    public string Cuenta { get; init; } = "";
    /// <summary>2.1: puntos de maestría ganados (todas las regiones). Null en las fotos de antes de la 2.1 o sin el permiso «progression».</summary>
    public int? Maestria { get; init; }
    /// <summary>2.2: legendarias en la armería. Null en las fotos de antes de la 2.2 o sin los permisos «inventories» y «unlocks».</summary>
    public int? Legendarias { get; init; }
}

/// <summary>Fechas de los historiales («yyyy-MM-dd»), siempre con el calendario gregoriano, sea cual sea el idioma de Windows.</summary>
public static class Fechas
{
    public static string Clave(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    /// <summary>La fecha de una clave; DateTime.MinValue si no se puede leer (nunca lanza).</summary>
    public static DateTime Dia(string k) => TryDia(k, out var d) ? d : DateTime.MinValue;

    /// <summary>
    /// 1.9: sin excepción. Las fechas guardadas por versiones anteriores con un calendario no gregoriano (Windows en tailandés: «2569-11-30»)
    /// no valen: una fecha de más allá de mañana no puede ser de un historial.
    /// </summary>
    public static bool TryDia(string k, out DateTime d) =>
        DateTime.TryParseExact(k.Length >= 10 ? k[..10] : k, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) && d <= DateTime.Today.AddDays(1);
}

/// <summary>
/// 1.7: una foto al día de tu cuenta (puntos de logro, oro, karma, laureles, aclamación astral, logros hechos, rango de McM, nivel de
/// fractales y horas jugadas) en instantaneas.json, para ver cuánto has avanzado esta semana o este mes. Solo en tu PC; la última
/// lectura del día sustituye a la anterior (se escribe como mucho cada 10 minutos). Se guardan unos 400 días.
/// </summary>
public static class Instantaneas
{
    private static string Ruta => Path.Combine(Rutas.Datos, "instantaneas.json");
    private static SortedDictionary<string, Instantanea>? _dias;
    private static DateTime _escrita = DateTime.MinValue;
    private static string _diaEscrito = "";

    public static SortedDictionary<string, Instantanea> Dias => _dias ??=
        ArchivoSeguro.Leer(Ruta, t => JsonSerializer.Deserialize<SortedDictionary<string, Instantanea>>(t)) ?? new();

    /// <summary>Solo los días de esta cuenta, por fecha (cada foto se guarda como «fecha|cuenta»).</summary>
    public static SortedDictionary<string, Instantanea> DeLaCuenta(string cuenta)
    {
        var r = new SortedDictionary<string, Instantanea>(StringComparer.Ordinal);
        foreach (var (k, v) in Dias)
            if (v.Cuenta == cuenta && Fechas.TryDia(k, out var d)) r[Fechas.Clave(d)] = v;
        return r;
    }

    /// <summary>La foto de hoy con lo que sabe la cuenta.</summary>
    public static Instantanea? De(DatosCuenta c, Catalogo? cat)
    {
        if (c.Cuenta.Length == 0 || cat is null) return null;
        int? Moneda(int id) => c.SinCartera ? null : (int)Math.Min(int.MaxValue, c.Cartera.FirstOrDefault(w => w.id == id).valor);
        return new Instantanea(PuntosLogro.Total(cat, c), c.SinCartera ? null : c.Oro, Moneda(2), Moneda(3), Moneda(63), c.LogrosHechos.Count, c.RangoWvw, c.NivelFractales, c.HorasJugadas)
            { Cuenta = c.Cuenta, Maestria = c.Maestrias.Count > 0 ? c.Maestrias.Sum(m => m.Ganados) : null,
              Legendarias = c.PermisosClave.Contains("inventories") && c.PermisosClave.Contains("unlocks") && !c.Errores.Any(e => e.StartsWith("account/legendaryarmory")) ? Armeria.Cuantas(c) : null };
    }

    /// <summary>Apunta la foto de hoy (una lectura completa y nueva de la cuenta).</summary>
    public static void Anotar(DatosCuenta c, Catalogo? cat, DateTime hoy)
    {
        // 1.9: «fecha|cuenta»: con dos cuentas el mismo día, cada una tiene su foto (antes la segunda pisaba la de la primera)
        var k = Fechas.Clave(hoy) + "|" + c.Cuenta;
        // Como mucho cada 10 minutos (las lecturas son cada minuto o dos), salvo el primero de cada día o de otra cuenta
        if (k == _diaEscrito && DateTime.UtcNow - _escrita < TimeSpan.FromMinutes(10)) return;
        if (c.Guardada || (c.Errores.Count > 0 && !c.Completada) || De(c, cat) is not { } i) return;
        var dias = Dias;
        _escrita = DateTime.UtcNow; _diaEscrito = k;
        if (dias.TryGetValue(Fechas.Clave(hoy), out var deHoy) && deHoy.Cuenta == c.Cuenta) dias.Remove(Fechas.Clave(hoy));   // la de hoy de la 1.7-1.8 (solo con la fecha), si era de esta cuenta
        if (dias.TryGetValue(k, out var ya) && ya == i) return;
        dias[k] = i;
        // Unos 400 días por cuenta
        foreach (var vieja in dias.Where(d => d.Value.Cuenta == c.Cuenta).Select(d => d.Key).SkipLast(400).ToList()) dias.Remove(vieja);
        try { ArchivoSeguro.Escribir(Ruta, JsonSerializer.Serialize(dias)); } catch (Exception ex) { Registro.Escribir("instantaneas.json: " + ex.Message); }
    }

    /// <summary>Solo para las pruebas.</summary>
    internal static void Usar(SortedDictionary<string, Instantanea> dias) => _dias = dias;

    /// <summary>La foto más reciente de hace al menos «n» días (o la más antigua que haya) y su fecha.</summary>
    public static (DateTime dia, Instantanea foto)? Hace(IReadOnlyDictionary<string, Instantanea> dias, DateTime hoy, int n)
    {
        var limite = Fechas.Clave(hoy.Date.AddDays(-n));
        var antes = dias.Keys.Where(k => string.CompareOrdinal(k, limite) <= 0).DefaultIfEmpty(dias.Keys.FirstOrDefault()).Max();
        if (antes is null || !dias.TryGetValue(antes, out var f)) return null;
        return (Fechas.Dia(antes), f);
    }
}
