using System.IO;
using System.Text.Json;

namespace AlfaWars.Guias;

public sealed class Guia
{
    public string Id { get; set; } = "";
    public string Titulo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Autor { get; set; } = "";
    public List<Paso> Pasos { get; set; } = new();
    public override string ToString() => Titulo;
}

public sealed class Paso
{
    public string Texto { get; set; } = "";
    public string? Nota { get; set; }
    public uint? Mapa { get; set; }
    /// <summary>Destino [x, y, z] en metros, tal como lo copia el botón "Grabar punto".</summary>
    public float[]? Destino { get; set; }
    /// <summary>Distancia en metros a la que el paso se da por cumplido.</summary>
    public float Radio { get; set; } = 8;
    /// <summary>"llegar": avanza al llegar. "manual": botón Siguiente.
    /// "logro": avanza cuando la API marca hecho el logro <see cref="Logro"/>.
    /// "objeto": avanza cuando tienes <see cref="Cantidad"/> del objeto <see cref="Objeto"/>.</summary>
    public string Tipo { get; set; } = "llegar";
    public int? Logro { get; set; }
    public int? Objeto { get; set; }
    public int Cantidad { get; set; } = 1;
}

public static class CargadorGuias
{
    private static readonly JsonSerializerOptions Opciones = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static List<Guia> CargarTodas(params string[] carpetas)
    {
        var guias = new List<Guia>();
        foreach (var carpeta in carpetas.Where(Directory.Exists))
            foreach (var archivo in Directory.EnumerateFiles(carpeta, "*.json", SearchOption.AllDirectories))
            {
                try
                {
                    var g = JsonSerializer.Deserialize<Guia>(File.ReadAllText(archivo), Opciones);
                    if (g is { Pasos.Count: > 0 }) guias.Add(g);
                }
                catch { /* una guía rota no debe tumbar la app */ }
            }
        return guias.OrderBy(g => g.Titulo).ToList();
    }
}

