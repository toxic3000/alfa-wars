using System.Text.Json;

namespace AlfaWars.Personajes;

/// <summary>Algo que mejorar en el equipo puesto: de qué tipo es, en qué hueco y qué decir.</summary>
public sealed record AvisoEquipo(string Tipo, string Ranura, string Texto, int N = 1, string Corto = "");

/// <summary>
/// 2.4: la revisión del equipo de un personaje (lo que lleva puesto en su plantilla activa): huecos sin pieza, piezas sin ascender,
/// armadura sin runa, armas sin sello (dos en las de dos manos) y huecos de infusión vacíos. Solo con lo que da la API: el equipo
/// (characters, con el permiso «builds») y cada objeto (/v2/items: rareza, tipo de arma y sus huecos de infusión).
/// </summary>
public static class RevisionEquipo
{
    public const string Vacio = "vacio", Ascender = "ascender", Runa = "runa", Sello = "sello", Infusion = "infusion";

    /// <summary>Las armas de dos manos: llevan dos sellos.</summary>
    public static readonly HashSet<string> DosManos = new() { "Greatsword", "Hammer", "LongBow", "Rifle", "ShortBow", "Staff", "Harpoon", "Speargun", "Trident" };

    private static string? T(JsonElement e, string n) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    /// <summary>
    /// Los huecos de infusión que tiene un objeto (details.infusion_slots con «Infusion»). Revisión 2.4: sin el de enriquecimiento
    /// del amuleto ascendido («Enrichment»), que es aparte: antes casi todos los amuletos salían con «1 hueco de infusión vacío».
    /// </summary>
    public static int HuecosInfusion(JsonElement objeto) =>
        objeto.ValueKind == JsonValueKind.Object && objeto.TryGetProperty("details", out var d) && d.ValueKind == JsonValueKind.Object
        && d.TryGetProperty("infusion_slots", out var s) && s.ValueKind == JsonValueKind.Array
            ? s.EnumerateArray().Count(h => h.ValueKind == JsonValueKind.Object && h.TryGetProperty("flags", out var f) && f.ValueKind == JsonValueKind.Array
                && f.EnumerateArray().Any(x => x.ValueKind == JsonValueKind.String && x.GetString() == "Infusion"))
            : 0;

    /// <summary>Las infusiones puestas (sin el enriquecimiento, que va en la misma lista).</summary>
    private static int InfusionesPuestas(Pieza p, IReadOnlyDictionary<int, JsonElement> objetos) =>
        p.Infusiones.Count(i => !(objetos.TryGetValue(i, out var o) && o.TryGetProperty("details", out var d) && d.ValueKind == JsonValueKind.Object
            && d.TryGetProperty("infusion_upgrade_flags", out var fl) && fl.ValueKind == JsonValueKind.Array
            && fl.EnumerateArray().Any(x => x.ValueKind == JsonValueKind.String && x.GetString() == "Enrichment")));

    /// <summary>Cuántos sellos lleva un arma (1, o 2 si es de dos manos); 0 si no es un arma.</summary>
    public static int Sellos(JsonElement objeto) =>
        T(objeto, "type") != "Weapon" ? 0
        : objeto.TryGetProperty("details", out var d) && T(d, "type") is { } t ? (DosManos.Contains(t) ? 2 : t is "LargeBow" or "SmallBow" or "Toy" or "ToyTwoHanded" ? 0 : 1) : 1;

    /// <summary>
    /// Lo que mejorar en el equipo puesto. <paramref name="objetos"/>: los detalles de cada objeto por id (si falta uno, de esa pieza
    /// solo se mira lo que no los necesita). 
    /// </summary>
    public static List<AvisoEquipo> Revisar(IEnumerable<Pieza> puesto, IReadOnlyDictionary<int, JsonElement> objetos)
    {
        var r = new List<AvisoEquipo>();
        var porRanura = puesto.GroupBy(p => p.Ranura).ToDictionary(g => g.Key, g => g.First());
        // Huecos sin nada (la armadura, los abalorios y el arma principal; la mano izquierda puede ir vacía con un arma de dos manos)
        foreach (var ranura in Fichas.Armadura.Concat(Fichas.Abalorios).Append("WeaponA1"))
            if (!porRanura.ContainsKey(ranura)) r.Add(new(Vacio, ranura, $"{Fichas.NombreRanura(ranura)}: no llevas nada", Corto: Fichas.NombreRanura(ranura)));

        foreach (var (ranura, p) in porRanura)
        {
            if (ranura.Contains("Aquatic") || ranura.StartsWith("Sickle") || ranura.StartsWith("Axe") || ranura.StartsWith("Pick") || ranura == "PowerCore" || ranura == "Relic") continue;
            bool importa = Fichas.Armadura.Contains(ranura) || Fichas.Abalorios.Contains(ranura) || ranura.StartsWith("Weapon");
            if (!importa) continue;
            var nombre = Fichas.NombreRanura(ranura);
            // Revisión 2.4: de las piezas de la armería legendaria no se sabe si la API da sus mejoras: no se marcan
            bool armeria = p.Ubicacion.Contains("Legendary");
            if (armeria) continue;
            if (!objetos.TryGetValue(p.Id, out var o) || o.ValueKind != JsonValueKind.Object)
            {
                if (Fichas.Armadura.Contains(ranura) && p.Mejoras.Length == 0) r.Add(new(Runa, ranura, $"{nombre}: sin runa", Corto: nombre));
                continue;
            }
            if (T(o, "rarity") is { } rar && rar is not ("Ascended" or "Legendary"))
            {
                var rareza = Interfaz.Textos.Rarezas.GetValueOrDefault(rar).nombre?.ToLowerInvariant() ?? rar;
                r.Add(new(Ascender, ranura, $"{nombre}: {rareza}, aún no ascendido", Corto: $"{nombre} ({rareza})"));
            }
            // 2.7: lo que no admite mejoras («NotUpgradeable») no puede llevar runa ni sello
            bool mejorable = !(o.TryGetProperty("flags", out var fl) && fl.ValueKind == JsonValueKind.Array && fl.EnumerateArray().Any(x => x.ValueKind == JsonValueKind.String && x.GetString() == "NotUpgradeable"));
            if (mejorable && Fichas.Armadura.Contains(ranura) && p.Mejoras.Length == 0) r.Add(new(Runa, ranura, $"{nombre}: sin runa", Corto: nombre));
            if (mejorable && ranura.StartsWith("Weapon") && Sellos(o) is int s and > 0 && p.Mejoras.Length < s)
                r.Add(new(Sello, ranura, s == 2 && p.Mejoras.Length == 1 ? $"{nombre}: le falta un sello (es de dos manos: lleva dos)" : $"{nombre}: sin sello",
                    Corto: s == 2 && p.Mejoras.Length == 1 ? $"{nombre} (le falta uno: es de dos manos)" : nombre));
            int vacios = HuecosInfusion(o) - InfusionesPuestas(p, objetos);
            if (vacios > 0) r.Add(new(Infusion, ranura, vacios == 1 ? $"{nombre}: 1 hueco de infusión vacío" : $"{nombre}: {vacios} huecos de infusión vacíos", vacios, vacios == 1 ? nombre : $"{nombre} ({vacios})"));
        }
        // En el orden del juego: armadura, abalorios, armas
        var orden = Fichas.Armadura.Concat(Fichas.Abalorios).Concat(new[] { "WeaponA1", "WeaponA2", "WeaponB1", "WeaponB2" }).ToList();
        return r.OrderBy(a => orden.IndexOf(a.Ranura) is var i && i >= 0 ? i : 99).ThenBy(a => a.Tipo).ToList();
    }

    /// <summary>Una línea por tipo: («Sin runa», «Hombreras, Botas»), en el orden en que conviene arreglarlo.</summary>
    public static List<(string tipo, string titulo, string detalle)> Agrupar(IEnumerable<AvisoEquipo> avisos)
    {
        var titulos = new (string tipo, string titulo)[] { (Vacio, "Sin pieza"), (Runa, "Sin runa"), (Sello, "Sin sello"), (Infusion, "Huecos de infusión vacíos"), (Ascender, "Sin ascender") };
        var lista = avisos.ToList();
        return titulos.Where(t => lista.Any(a => a.Tipo == t.tipo))
            .Select(t => (t.tipo, t.titulo, string.Join(", ", lista.Where(a => a.Tipo == t.tipo).Select(a => a.Corto.Length > 0 ? a.Corto : a.Ranura)))).ToList();
    }

    /// <summary>Las piezas (huecos) con algo que mejorar.</summary>
    public static int Piezas(IEnumerable<AvisoEquipo> avisos) => avisos.Select(a => a.Ranura).Distinct().Count();

    /// <summary>«2 sin ascender · 1 sin runa · 3 huecos de infusión vacíos» (para la lista de personajes).</summary>
    public static string Resumen(IReadOnlyCollection<AvisoEquipo> avisos)
    {
        var partes = new List<string>();
        void P(string tipo, string uno, string varios, int n) { if (n > 0) partes.Add(n == 1 ? uno : string.Format(varios, n)); }
        P(Vacio, "1 hueco sin pieza", "{0} huecos sin pieza", avisos.Count(a => a.Tipo == Vacio));
        P(Ascender, "1 sin ascender", "{0} sin ascender", avisos.Count(a => a.Tipo == Ascender));
        P(Runa, "1 sin runa", "{0} sin runa", avisos.Count(a => a.Tipo == Runa));
        P(Sello, "1 arma sin sello", "{0} armas sin sello", avisos.Count(a => a.Tipo == Sello));
        int inf = avisos.Where(a => a.Tipo == Infusion).Sum(a => a.N);
        P(Infusion, "1 hueco de infusión vacío", "{0} huecos de infusión vacíos", inf);
        return string.Join(" · ", partes);
    }
}

/// <summary>2.4: los cumpleaños de tus personajes (cada año, el día que lo creaste, recibe un regalo al entrar con él).</summary>
public static class Cumpleanos
{
    /// <summary>El próximo cumpleaños (hoy cuenta) y los años que cumple. Un 29 de febrero, en años sin él, el 28.</summary>
    public static (DateTime dia, int anos) Proximo(DateTime creado, DateTime hoy)
    {
        hoy = hoy.Date;
        for (int y = hoy.Year; ; y++)
        {
            var dia = new DateTime(y, creado.Month, Math.Min(creado.Day, DateTime.DaysInMonth(y, creado.Month)));
            if (dia >= hoy && y > creado.Year) return (dia, y - creado.Year);
        }
    }

    /// <summary>¿Cumple años hoy? Con el día UTC, como el plan y sus reinicios (la fecha de la API es UTC).</summary>
    public static bool EsHoy(DateTime creado, DateTime ahoraUtc) =>
        creado != default && Proximo(creado.ToUniversalTime(), ahoraUtc.Date).dia == ahoraUtc.Date;

    /// <summary>«hoy cumple 4 años», «cumple 4 años mañana», «cumple 4 años en 12 días (03/02)».</summary>
    public static string Texto(DateTime creado, DateTime hoy)
    {
        var (dia, anos) = Proximo(creado, hoy);
        int dias = (dia - hoy.Date).Days;
        var a = anos == 1 ? "1 año" : $"{anos} años";
        return dias == 0 ? $"hoy cumple {a} 🎂" : dias == 1 ? $"cumple {a} mañana" : $"cumple {a} en {dias} días ({dia:dd/MM})";
    }
}
