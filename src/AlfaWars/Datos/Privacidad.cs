using System.Text.RegularExpressions;

namespace AlfaWars.Datos;

/// <summary>
/// Modo para retransmitir (0.9.5): los nombres de tus personajes se cambian por «Personaje 1», «Personaje 2»… en lo que se enseña.
/// Solo al enseñar: por dentro (rutas, búsquedas, lo que lleva cada uno) se sigue usando el nombre de verdad.
/// </summary>
public static class Privacidad
{
    // 0.9.9: una sola expresión para todos los nombres, compilada y guardada mientras la lista de personajes no cambie. Antes se
    // construía una por personaje en cada texto (y con más de 15 personajes la caché de .NET no daba abasto: Oro se trababa)
    private static (string clave, Regex re, Dictionary<string, string> alias)? _cache;
    private static readonly object _bloqueo = new();

    /// <summary>El texto con los nombres de <paramref name="personajes"/> cambiados («Personaje N», por su orden en la cuenta).</summary>
    public static string Texto(string? texto, IReadOnlyList<string> personajes)
    {
        if (string.IsNullOrEmpty(texto) || personajes.Count == 0) return texto ?? "";
        var (re, alias) = Expresion(personajes);
        return re is null ? texto : re.Replace(texto, m => alias[m.Value]);
    }

    private static (Regex? re, Dictionary<string, string> alias) Expresion(IReadOnlyList<string> personajes)
    {
        var clave = string.Join("\u0001", personajes);
        lock (_bloqueo)
        {
            if (_cache is { } c && c.clave == clave) return (c.re, c.alias);
            var alias = new Dictionary<string, string>();
            for (int i = 0; i < personajes.Count; i++)
                if (personajes[i].Length > 0) alias.TryAdd(personajes[i], $"Personaje {i + 1}");
            if (alias.Count == 0) return (null, alias);
            // Los más largos primero («Toxica Dos» antes que «Toxica») y solo palabras enteras
            var patron = @"(?<![\p{L}\p{N}])(?:" + string.Join("|", alias.Keys.OrderByDescending(n => n.Length).Select(Regex.Escape)) + @")(?![\p{L}\p{N}])";
            var re = new Regex(patron, RegexOptions.Compiled | RegexOptions.CultureInvariant);
            _cache = (clave, re, alias);
            return (re, alias);
        }
    }

    /// <summary>Con el modo para retransmitir activado, el texto sin nombres de personajes; si no, tal cual.</summary>
    public static string Texto(string? texto) =>
        Estado.Ajustes.OcultarCuenta && Estado.Cuenta is { } c ? Texto(texto, c.Personajes.Select(p => p.Nombre).ToList()) : texto ?? "";

    /// <summary>
    /// El nombre de UN personaje tal como se enseña. Con el modo para retransmitir: su «Personaje N», o «tu personaje» si no está en la
    /// lista (sin clave, sin permiso «characters», o uno nuevo o renombrado). Nunca el nombre de verdad: es lo que sale en directo.
    /// </summary>
    public static string Personaje(string? nombre, bool ocultar, IReadOnlyList<string> personajes)
    {
        if (!ocultar) return nombre ?? "";
        var r = Texto(nombre, personajes);
        return string.IsNullOrEmpty(nombre) || r == nombre ? "tu personaje" : r;
    }

    public static string Personaje(string? nombre) =>
        Personaje(nombre, Estado.Ajustes.OcultarCuenta, Estado.Cuenta?.Personajes.Select(p => p.Nombre).ToList() ?? new List<string>());
}

/// <summary>Para enseñar nombres de personaje en un desplegable con el modo para retransmitir (el valor sigue siendo el de verdad).</summary>
public sealed class AlPrivado : System.Windows.Data.IValueConverter
{
    public object Convert(object v, Type t, object p, System.Globalization.CultureInfo c) => Privacidad.Personaje(v as string);
    public object ConvertBack(object v, Type t, object p, System.Globalization.CultureInfo c) => throw new NotSupportedException();
}
