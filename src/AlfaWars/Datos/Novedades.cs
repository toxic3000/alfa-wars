using System.IO;
using System.Text.Json;
using AlfaWars.Api;

namespace AlfaWars.Datos;

/// <summary>Lo nuevo de una versión, contado en pocas líneas para quien la acaba de instalar.</summary>
public sealed record Novedad(string Version, string Titulo, string[] Puntos);

/// <summary>Novedades que se enseñan en Inicio tras actualizar (contenido/novedades.json, incluido en la app).</summary>
public static class Novedades
{
    private static List<Novedad>? _todas;

    public static List<Novedad> Todas
    {
        get
        {
            if (_todas is not null) return _todas;
            try
            {
                var ruta = Path.Combine(Guias.Rutas.GuiasIncluidas, "novedades.json");
                _todas = File.Exists(ruta) ? Leer(File.ReadAllText(ruta)) : new();
            }
            catch (Exception ex) { Registro.Escribir("novedades.json: " + ex.Message); _todas = new(); }
            return _todas;
        }
    }

    public static List<Novedad> Leer(string json) =>
        JsonSerializer.Deserialize<List<Novedad>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

    private static Version V(string? v) => Version.TryParse(v, out var x) ? x : new Version(0, 0);

    /// <summary>
    /// Las versiones que aún no viste, de la más nueva a la más vieja (como mucho <paramref name="maximo"/>).
    /// Si nunca viste ninguna (vienes de una versión sin novedades), solo la actual.
    /// </summary>
    public static List<Novedad> Pendientes(IEnumerable<Novedad> todas, string? vista, string actual, int maximo = 3)
    {
        var hasta = V(actual);
        var lista = todas.Where(n => V(n.Version) <= hasta).OrderByDescending(n => V(n.Version)).ToList();
        if (vista is null) return lista.Take(1).ToList();
        var desde = V(vista);
        return lista.Where(n => V(n.Version) > desde).Take(maximo).ToList();
    }
}
