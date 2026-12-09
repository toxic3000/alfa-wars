using System.IO;
using System.Text.Json;
using AlfaWars.Api;

namespace AlfaWars.Exploracion;

/// <summary>
/// 3.6: qué mapas tienes explorados del todo según tus logros «Explorador» de la API (cada parte del logro es una zona de un mapa).
/// La API no dice qué mapas tienes al 100 %: si exploraste todas las zonas de un mapa, se da por completo. Datos de
/// contenido/exploradores.json (tools/extraer_exploradores.py).
/// </summary>
public static class Exploradores
{
    public sealed record Parte(int Logro, int Mapa, int[] Bits);
    private sealed class Archivo { public List<Parte> Mapas { get; set; } = new(); }

    private static Dictionary<int, List<Parte>>? _porMapa;

    private static Dictionary<int, List<Parte>> PorMapa()
    {
        if (_porMapa is not null) return _porMapa;
        _porMapa = new();
        try
        {
            var ruta = Path.Combine(Guias.Rutas.GuiasIncluidas, "exploradores.json");
            if (File.Exists(ruta)) Cargar(File.ReadAllText(ruta));
        }
        catch (Exception ex) { Registro.Escribir("exploradores.json: " + ex.Message); }
        return _porMapa;
    }

    /// <summary>Para las pruebas: datos desde un texto.</summary>
    internal static void Cargar(string json)
    {
        var a = JsonSerializer.Deserialize<Archivo>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        _porMapa = a.Mapas.GroupBy(p => p.Mapa).ToDictionary(g => g.Key, g => g.ToList());
    }

    /// <summary>¿Exploraste todas las zonas de ese mapa? null si no se sabe (sin datos del mapa o sin logros de la cuenta).</summary>
    public static bool? Completo(int mapa, DatosCuenta? cuenta)
    {
        if (cuenta is null || cuenta.LogrosHechos.Count == 0 && cuenta.PasosHechos.Count == 0) return null;
        if (!PorMapa().TryGetValue(mapa, out var partes)) return null;
        foreach (var p in partes)
        {
            if (cuenta.LogrosHechos.Contains(p.Logro)) continue;   // el logro entero hecho: todas sus zonas
            if (!cuenta.PasosHechos.TryGetValue(p.Logro, out var hechos) || !p.Bits.All(hechos.Contains)) return false;
        }
        return true;
    }

    /// <summary>¿Hay datos de este mapa? (si no, solo vale lo que marques tú)</summary>
    public static bool Conocido(int mapa) => PorMapa().ContainsKey(mapa);
}
