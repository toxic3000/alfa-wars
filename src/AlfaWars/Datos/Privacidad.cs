using System.Text.RegularExpressions;

namespace AlfaWars.Datos;

/// <summary>
/// Modo para retransmitir (0.9.5): los nombres de tus personajes se cambian por «Personaje 1», «Personaje 2»… en lo que se enseña.
/// Solo al enseñar: por dentro (rutas, búsquedas, lo que lleva cada uno) se sigue usando el nombre de verdad.
/// </summary>
public static class Privacidad
{
    /// <summary>El texto con los nombres de <paramref name="personajes"/> cambiados («Personaje N», por su orden en la cuenta).</summary>
    public static string Texto(string? texto, IReadOnlyList<string> personajes)
    {
        if (string.IsNullOrEmpty(texto) || personajes.Count == 0) return texto ?? "";
        // Los más largos primero («Toxica Dos» antes que «Toxica») y solo palabras enteras
        foreach (var (nombre, i) in personajes.Select((n, i) => (n, i)).Where(x => x.n.Length > 0).OrderByDescending(x => x.n.Length))
            texto = Regex.Replace(texto, $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(nombre)}(?![\p{{L}}\p{{N}}])", $"Personaje {i + 1}");
        return texto;
    }

    /// <summary>Con el modo para retransmitir activado, el texto sin nombres de personajes; si no, tal cual.</summary>
    public static string Texto(string? texto) =>
        Estado.Ajustes.OcultarCuenta && Estado.Cuenta is { } c ? Texto(texto, c.Personajes.Select(p => p.Nombre).ToList()) : texto ?? "";
}
