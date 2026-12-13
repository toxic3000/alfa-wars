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

    private static readonly HashSet<string> NoSonGuias = new(StringComparer.OrdinalIgnoreCase)
    {
        "datos-indice.json", "desbloqueos.json", "eventos.json", "eventos-es.json", "eventos-sitios.json", "forja.json", "fuentes-wiki.json", "mapas-puntos.json", "misiones.json", "novedades.json", "recetas-aprender.json", "tiendas-monedas.json",
    };

    public static List<Guia> CargarTodas(params string[] carpetas)
    {
        var guias = new List<Guia>();
        foreach (var carpeta in carpetas.Where(Directory.Exists))
            foreach (var archivo in Directory.EnumerateFiles(carpeta, "*.json", SearchOption.AllDirectories))
            {
                // 0.9.13: los datos que vienen con Alfa Wars no son guías (antes se leían ~1,4 MB al arrancar para nada)
                if (carpeta == Rutas.GuiasIncluidas && NoSonGuias.Contains(Path.GetFileName(archivo))) continue;   // 0.9.16: solo en las que vienen con Alfa Wars
                try
                {
                    var g = JsonSerializer.Deserialize<Guia>(File.ReadAllText(archivo), Opciones);
                    if (g is null) continue;
                    Sanear(g, Path.GetFileNameWithoutExtension(archivo));
                    if (g.Pasos.Count > 0) guias.Add(g);
                }
                catch { /* una guía rota no debe tumbar la app */ }
            }
        return guias.OrderBy(g => g.Titulo).ToList();
    }

    /// <summary>
    /// Arregla lo que suele salir mal al escribir una guía a mano: un paso vacío (una coma de más), textos en null, «Llegar» con
    /// mayúscula o un radio de 0. Antes un paso vacío o un título en null hacía fallar el panel 10 veces por segundo al llegar a él,
    /// y «Llegar» con mayúscula no avanzaba nunca.
    /// </summary>
    internal static void Sanear(Guia g, string nombreArchivo)
    {
        g.Pasos ??= new();
        g.Pasos.RemoveAll(p => p is null);
        g.Titulo ??= ""; g.Descripcion ??= ""; g.Autor ??= "";
        if (string.IsNullOrWhiteSpace(g.Id)) g.Id = nombreArchivo;
        if (g.Titulo.Length == 0) g.Titulo = nombreArchivo;
        foreach (var p in g.Pasos)
        {
            p.Texto ??= "";
            p.Tipo = (p.Tipo ?? "llegar").Trim().ToLowerInvariant();
            if (p.Radio <= 0) p.Radio = 8;
            if (p.Tipo == "llegar" && p.Destino is not { Length: 3 })
                Api.Registro.Escribir($"Guía «{g.Titulo}»: el paso «{p.Texto}» es de llegar pero su destino no tiene 3 números [x, y, z]; solo avanza con «Siguiente»");
        }
    }
}

