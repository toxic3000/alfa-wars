using System.IO;
using System.Text.Json;
using AlfaWars.Guias;

namespace AlfaWars.Exploracion;

/// <summary>Una parada de una misión: el mapa y el sitio (o solo el mapa, si no se sabe el sitio exacto).</summary>
public sealed record Parada(int Mapa, float X, float Y, string Nombre, bool SoloMapa);

/// <summary>Una misión de la historia, con lo que pide y dónde se hace.</summary>
public sealed record Mision(int Id, string Nombre, int Nivel, string Historia, string Temporada, int Orden, string[] Razas, string[] Objetivos, int[] Antes, Parada[] Paradas);

/// <summary>
/// 3.3: los puntos de todos los mapas y las misiones de la historia, incluidos en Alfa Wars (tools/extraer_misiones.py). Antes se
/// pedía cada mapa a la API en un solo piso: 18 de 121 salían vacíos o a medias (todo el desierto de Path of Fire, por ejemplo).
/// </summary>
public static class DatosMapas
{
    public sealed record Mapa(int Id, int Continente, int Piso, double X0, double Y0, double X1, double Y1, List<Punto> Puntos);

    private static readonly Lazy<Dictionary<int, Mapa>> _mapas = new(CargarMapas);
    private static readonly Lazy<List<Mision>> _misiones = new(CargarMisiones);
    private static readonly Lazy<Dictionary<int, (int mapa, Punto punto)>> _rutas = new(() =>
        _mapas.Value.Values.SelectMany(m => m.Puntos.Where(p => p.Tipo is TipoPunto.PuntoRuta or TipoPunto.Interes or TipoPunto.Vista).Select(p => (m.Id, p)))
            .GroupBy(x => x.p.Id).ToDictionary(g => g.Key, g => g.First()));

    public static IReadOnlyDictionary<int, Mapa> Mapas => _mapas.Value;
    public static IReadOnlyList<Mision> Misiones => _misiones.Value;

    // Varias versiones del mismo sitio (copias de eventos, recuerdos): vale la que más puntos tiene
    private static readonly Lazy<HashSet<int>> _copias = new(() => _mapas.Value.Values.GroupBy(m => (m.Continente, m.X0, m.Y0, m.X1, m.Y1))
        .SelectMany(g => g.OrderByDescending(m => m.Puntos.Count).ThenBy(m => m.Id).Skip(1)).Where(m => m.Puntos.Count < 20).Select(m => m.Id).ToHashSet());

    /// <summary>¿Se puede mandar a alguien ahí? Ni copias de un mapa para un evento, ni la Niebla.</summary>
    public static bool SePuedeVisitar(int id, string nombre) => _mapas.Value.TryGetValue(id, out var m) && m.Continente == 1
        && nombre.Length > 0 && !nombre.Contains("(p", StringComparison.OrdinalIgnoreCase) && !_copias.Value.Contains(id);

    /// <summary>El sitio de un código de chat de un punto de ruta o de interés (para guiar hasta un evento).</summary>
    public static (int mapa, Punto punto)? DeChat(string? chat) =>
        Eventos.Calendario.IdDeChat(chat) is int id && _rutas.Value.TryGetValue(id, out var r) ? r : null;

    private static string Ruta(string n) => Path.Combine(Rutas.GuiasIncluidas, n);

    private static Dictionary<int, Mapa> CargarMapas()
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(Ruta("mapas-puntos.json")));
            var r = new Dictionary<int, Mapa>();
            foreach (var m in doc.RootElement.EnumerateArray())
            {
                var rect = m.GetProperty("r");
                var puntos = new List<Punto>();
                foreach (var p in m.GetProperty("p").EnumerateArray())
                    puntos.Add(new Punto((TipoPunto)p[0].GetInt32(), p[1].GetInt32(), p[2].GetString() ?? "", (float)p[3].GetDouble(), (float)p[4].GetDouble(),
                        p[5].GetInt32(), p[6].GetString() is { Length: > 0 } c ? c : null));
                int id = m.GetProperty("id").GetInt32();
                r[id] = new Mapa(id, m.GetProperty("c").GetInt32(), m.GetProperty("f").GetInt32(), rect[0].GetDouble(), rect[1].GetDouble(), rect[2].GetDouble(), rect[3].GetDouble(), puntos);
            }
            return r;
        }
        catch (Exception ex) { Api.Registro.Escribir("Mapas incluidos: " + ex.Message); return new(); }
    }

    private static List<Mision> CargarMisiones()
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(Ruta("misiones.json")));
            static string[] Textos(JsonElement e) => e.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
            return doc.RootElement.EnumerateArray().Select(m => new Mision(m.GetProperty("id").GetInt32(), m.GetProperty("n").GetString() ?? "", m.GetProperty("nivel").GetInt32(),
                m.GetProperty("h").GetString() ?? "", (m.GetProperty("t").GetString() ?? "").Replace(' ', ' '), m.GetProperty("o").GetInt32(), Textos(m.GetProperty("raza")), Textos(m.GetProperty("meta")),
                m.GetProperty("ant").EnumerateArray().Select(x => x.GetInt32()).ToArray(),
                m.GetProperty("p").EnumerateArray().Select(p => new Parada(p.GetProperty("m").GetInt32(), (float)p.GetProperty("x").GetDouble(), (float)p.GetProperty("y").GetDouble(),
                    p.GetProperty("n").GetString() ?? "", p.TryGetProperty("z", out _))).ToArray())).ToList();
        }
        catch (Exception ex) { Api.Registro.Escribir("Misiones: " + ex.Message); return new(); }
    }

    /// <summary>
    /// Las misiones que te tocan: aún no hechas, para tu raza y nivel, y con la anterior hecha. Primero las que siguen a algo que ya
    /// hiciste. <paramref name="hechas"/> null (sin clave o sin permiso): ninguna.
    /// </summary>
    public static List<Mision> Siguientes(IReadOnlyCollection<int>? hechas, string? raza, int nivel, IReadOnlyList<Mision>? todas = null)
    {
        if (hechas is null) return new();
        var h = hechas as HashSet<int> ?? hechas.ToHashSet();
        // Un personaje nuevo: el principio de la historia de su raza
        if (h.Count == 0) return raza is null ? new() : (todas ?? Misiones).Where(m => m.Antes.Length == 0 && m.Nivel <= 1 && m.Paradas.Length > 0 && m.Razas.Contains(raza)).Take(1).ToList();
        return (todas ?? Misiones).Where(m => !h.Contains(m.Id) && m.Paradas.Length > 0 && m.Nivel <= nivel
                && (m.Razas.Length == 0 || (raza is not null && m.Razas.Contains(raza))) && m.Antes.Length > 0 && m.Antes.Any(h.Contains))
            // Las ramas de la historia personal que no elegiste siguen «sin hacer»: si ya hiciste otra con la misma anterior, no te toca
            .Where(m => !(todas ?? Misiones).Any(o => o.Id != m.Id && h.Contains(o.Id) && o.Antes.Any(m.Antes.Contains) && o.Razas.SequenceEqual(m.Razas)))
            .OrderByDescending(m => m.Orden).ToList();
    }
}
