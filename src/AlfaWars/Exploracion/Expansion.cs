namespace AlfaWars.Exploracion;

/// <summary>3.8: qué expansión hace falta para entrar en un mapa (con el nombre que usa la API) y si la tienes.</summary>
public static class Expansion
{
    // Por región de la API: las de una expansión entera
    private static readonly Dictionary<int, string> PorRegion = new()
    {
        [10] = "HeartOfThorns", [20] = "HeartOfThorns",      // Corazón de Maguuma y Anillo de Fuego (Draconis Mons)
        [12] = "PathOfFire", [37] = "EndOfDragons", [48] = "SecretsOfTheObscure", [18] = "JanthirWilds", [58] = "VisionsOfEternity",
    };

    // Mapas del Mundo Viviente en regiones del juego básico
    private static readonly Dictionary<int, string> PorMapa = new()
    {
        [1178] = "HeartOfThorns", [1185] = "HeartOfThorns", [1203] = "HeartOfThorns",   // Escarchamarga, Lago Doric y Desembarco de la Sirena
        [1310] = "PathOfFire", [1330] = "PathOfFire", [1343] = "PathOfFire", [1370] = "PathOfFire", [1371] = "PathOfFire",   // Picos del Trueno, Grothmar, Bjora, Ojo del Norte y Bosquellovizna
    };

    /// <summary>La que pide ese mapa, o null si vale con el juego básico.</summary>
    public static string? De(MapaInfo m) => PorMapa.GetValueOrDefault(m.Id) ?? PorRegion.GetValueOrDefault(m.RegionId);

    /// <summary>
    /// ¿Puedes entrar? Si no se sabe qué tienes (sin clave, o la API no lo dijo), se supone que sí: peor sería esconderte medio juego.
    /// Los episodios del Mundo Viviente van aparte y la API no dice cuáles tienes.
    /// </summary>
    public static bool Tienes(string? pide, IReadOnlyCollection<string>? tuyas) => pide is null || tuyas is null || tuyas.Count == 0
        || tuyas.Contains(pide) || pide == "HeartOfThorns" && tuyas.Contains("PathOfFire");   // Path of Fire incluye Heart of Thorns
}
