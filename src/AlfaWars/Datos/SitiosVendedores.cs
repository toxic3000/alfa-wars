using System.IO;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Exploracion;

namespace AlfaWars.Datos;

/// <summary>
/// 3.6: dónde está cada vendedor (mapa y zona), para «Llévame al vendedor». La wiki dice en qué zona está y la API dónde está la zona:
/// el destino es el centro de la zona (el vendedor está por ahí). Datos de contenido/vendedores-sitios.json (tools/extraer_sitios_vendedores.py).
/// </summary>
public static class SitiosVendedores
{
    public sealed record Sitio(int Mapa, float X, float Y, string Zona);
    private static Dictionary<string, Sitio>? _sitios;

    public static Sitio? Donde(string vendedor)
    {
        if (_sitios is null)
        {
            _sitios = new(StringComparer.OrdinalIgnoreCase);
            try
            {
                var ruta = Path.Combine(Guias.Rutas.GuiasIncluidas, "vendedores-sitios.json");
                if (File.Exists(ruta)) Cargar(File.ReadAllText(ruta));
            }
            catch (Exception ex) { Registro.Escribir("vendedores-sitios.json: " + ex.Message); }
        }
        return _sitios.TryGetValue(vendedor, out var s) ? s : null;
    }

    internal static void Cargar(string json)
    {
        _sitios = new(StringComparer.OrdinalIgnoreCase);
        using var d = JsonDocument.Parse(json);
        foreach (var p in d.RootElement.GetProperty("sitios").EnumerateObject())
        {
            var a = p.Value;
            _sitios[p.Name] = new Sitio(a[0].GetInt32(), a[1].GetSingle(), a[2].GetSingle(), a[3].GetString() ?? "");
        }
    }

    /// <summary>Te lleva hasta la zona del vendedor. False si no se sabe dónde está o su mapa no existe.</summary>
    public static bool Llevar(string vendedor)
        => Donde(vendedor) is { } s && Explorador.IniciarDestino($"{vendedor} ({s.Zona})", s.Mapa, new Punto(TipoPunto.Destino, 0, $"{vendedor} · {s.Zona}", s.X, s.Y));
}
