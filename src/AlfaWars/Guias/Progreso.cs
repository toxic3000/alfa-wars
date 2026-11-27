using System.IO;
using System.Text.Json;

namespace AlfaWars.Guias;

/// <summary>Recuerda en qué guía y paso va cada personaje.</summary>
public sealed class Progreso
{
    public Dictionary<string, Marca> PorPersonaje { get; set; } = new();
    public double PanelX { get; set; } = 40;
    public double PanelY { get; set; } = 200;

    // Objetivos (objetos que el jugador quiere conseguir) y ajustes del panel
    public List<int> Objetivos { get; set; } = new();
    public int? ObjetivoActivo { get; set; }
    public double Opacidad { get; set; } = 0.95;
    public bool OcultarConMapa { get; set; } = true;
    public bool PanelPlegado { get; set; }

    public sealed record Marca(string Guia, int Paso);

    private static string Ruta => Path.Combine(Rutas.Datos, "progreso.json");

    public static Progreso Cargar()
    {
        try { return JsonSerializer.Deserialize<Progreso>(File.ReadAllText(Ruta)) ?? new(); }
        catch { return new(); }
    }

    public void Guardar() =>
        File.WriteAllText(Ruta, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
}

public static class Rutas
{
    public static string Datos => Crear(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlfaWars"));
    public static string GuiasUsuario => Crear(Path.Combine(Datos, "guias"));
    public static string GuiasIncluidas => Path.Combine(AppContext.BaseDirectory, "contenido");
    private static string Crear(string r) { Directory.CreateDirectory(r); return r; }
}


