using System.IO;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Datos;

/// <summary>
/// 1.1: los fractales del día. La API no los da (achievements/daily está apagado): salen de contenido/fractales.json, leído de la wiki
/// (la rotación de 15 días cambia a las 00:00 UTC). Las inestabilidades exactas de cada día no las publica la wiki: se dan las que
/// pueden salir en cada fractal.
/// </summary>
public static class Fractales
{
    /// <summary>El vestíbulo de los fractales (Observatorio de Bloqueo de la Niebla): ahí el panel enseña los del día.</summary>
    public const int MapaVestibulo = 872;

    private sealed class Archivo
    {
        public List<List<string>> Diarios { get; set; } = new();
        public List<List<int>> Recomendados { get; set; } = new();
        public Dictionary<string, Info> Fractales { get; set; } = new();
        public Dictionary<string, string?> Inestabilidades { get; set; } = new();
        public Dictionary<string, int> Agonia { get; set; } = new();
    }

    private sealed class Info
    {
        public string Es { get; set; } = "";
        public List<int> Escalas { get; set; } = new();
        public List<string> Inestabilidades { get; set; } = new();
    }

    /// <summary>Un fractal a una escala: su nombre, la agonía que aconseja el juego y las inestabilidades que pueden salir.</summary>
    public sealed record Fractal(string Ingles, string Nombre, int Escala, int Agonia, IReadOnlyList<string> Inestabilidades);

    private static Archivo? _datos;
    private static bool _leido;

    private static Archivo? Datos()
    {
        if (_leido) return _datos;
        _leido = true;
        try
        {
            var ruta = Path.Combine(Rutas.GuiasIncluidas, "fractales.json");
            if (File.Exists(ruta))
                _datos = JsonSerializer.Deserialize<Archivo>(File.ReadAllText(ruta), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (Exception ex) { Registro.Escribir("fractales.json: " + ex.Message); }
        return _datos;
    }

    /// <summary>Para las pruebas: datos desde un texto.</summary>
    internal static void Cargar(string json)
    {
        _datos = JsonSerializer.Deserialize<Archivo>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        _leido = true;
    }

    /// <summary>
    /// El conjunto del día (0-14), como lo calcula la wiki: día del año contado igual en años bisiestos y no bisiestos (el 29 de
    /// febrero «existe» siempre), módulo 15. Con la hora UTC: cambia a las 00:00 UTC.
    /// </summary>
    public static int Dia(DateTime utc)
    {
        int dia = utc.DayOfYear - 1;
        if (!DateTime.IsLeapYear(utc.Year) && dia >= 59) dia++;
        return dia % 15;
    }

    public static int AgoniaRecomendada(int escala) => Datos()?.Agonia.GetValueOrDefault(escala.ToString()) ?? 0;

    private static Fractal? Crear(Archivo d, string ingles, int escala) =>
        d.Fractales.TryGetValue(ingles, out var i)
            ? new Fractal(ingles, i.Es, escala, d.Agonia.GetValueOrDefault(escala.ToString()),
                i.Inestabilidades.Select(x => d.Inestabilidades.GetValueOrDefault(x) ?? x).ToList())
            : null;

    /// <summary>Los tres T4 del día (cada uno a su escala de nivel 4) y los tres recomendados. Null si no hay datos.</summary>
    public static (List<Fractal> t4, List<Fractal> recomendados)? Hoy(DateTime utc)
    {
        if (Datos() is not { Diarios.Count: 15, Recomendados.Count: 15 } d) return null;
        int n = Dia(utc);
        var t4 = d.Diarios[n].Select(f => d.Fractales.TryGetValue(f, out var i) && i.Escalas.Count > 0 ? Crear(d, f, i.Escalas.Max()) : null).OfType<Fractal>().ToList();
        var rec = d.Recomendados[n].Select(e => d.Fractales.FirstOrDefault(x => x.Value.Escalas.Contains(e)) is { Key: { } f } ? Crear(d, f, e) : null).OfType<Fractal>().ToList();
        return (t4, rec);
    }

    /// <summary>Cuándo cambian (las 00:00 UTC siguientes), en tu hora.</summary>
    public static DateTime Cambio(DateTime utc) => utc.Date.AddDays(1).ToLocalTime();
}
