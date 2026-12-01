using System.Text.Json;

namespace AlfaWars.Datos;

/// <summary>Una legendaria que se guarda en la armería: a qué hueco va (su grupo) y cuántas copias caben (max_count).</summary>
public sealed record PiezaLegendaria(int Id, string Nombre, string Icono, string Grupo, int Max);

/// <summary>Un hueco de la armería (la cabeza de armadura ligera, los anillos, la espada…): cuántos caben y cuántos cubres.</summary>
public sealed record GrupoArmeria(string Grupo, string Seccion, string Nombre, int Huecos, int Tienes, List<PiezaLegendaria> Piezas)
{
    public int Cubiertos => Math.Min(Tienes, Huecos);
    public bool Lleno => Tienes >= Huecos;
}

/// <summary>
/// 2.2: tu armería legendaria. Qué huecos cubren las legendarias que tienes (armadura de cada peso, abalorios, mejoras y armas)
/// y cuáles te faltan. Los grupos salen de /v2/legendaryarmory (público, con cuántas copias caben de cada una) y del tipo de
/// cada objeto; lo tuyo, de account/legendaryarmory (ya en la lectura de la cuenta, en «Armería legendaria»).
/// </summary>
public static class Armeria
{
    /// <summary>«¡Equipamiento legendario desbloqueado!»: un aviso viejo que la API guarda como accesorio legendario. No es un hueco.</summary>
    public const int AvisoViejo = 95093;

    public const string Armadura = "Armadura", Abalorios = "Abalorios", Mejoras = "Mejoras", Armas = "Armas", Acuatico = "Bajo el agua";

    public static readonly IReadOnlyDictionary<string, string> Pesos = new Dictionary<string, string>
        { ["Light"] = "ligera", ["Medium"] = "media", ["Heavy"] = "pesada" };

    public static readonly IReadOnlyDictionary<string, string> PiezasArmadura = new Dictionary<string, string>
        { ["Helm"] = "Cabeza", ["Shoulders"] = "Hombros", ["Coat"] = "Pecho", ["Gloves"] = "Manos", ["Leggings"] = "Piernas", ["Boots"] = "Pies" };

    public static readonly IReadOnlyDictionary<string, string> TiposArma = new Dictionary<string, string>
    {
        ["Axe"] = "Hacha", ["Dagger"] = "Daga", ["Mace"] = "Maza", ["Pistol"] = "Pistola", ["Scepter"] = "Cetro", ["Sword"] = "Espada",
        ["Focus"] = "Foco", ["Shield"] = "Escudo", ["Torch"] = "Antorcha", ["Warhorn"] = "Cuerno de guerra",
        ["Greatsword"] = "Mandoble", ["Hammer"] = "Martillo", ["LongBow"] = "Arco largo", ["Rifle"] = "Rifle", ["ShortBow"] = "Arco corto",
        ["Staff"] = "Báculo", ["Harpoon"] = "Lanza", ["Speargun"] = "Fusil de arpón", ["Trident"] = "Tridente",
    };

    /// <summary>Las armas que solo se usan bajo el agua.</summary>
    private static readonly HashSet<string> ArmasAcuaticas = new() { "Speargun", "Trident" };

    /// <summary>El grupo (hueco) de una legendaria por su tipo: «Armor:Light:Helm», «Ring», «Weapon:Sword»…, o null si no ocupa ninguno.</summary>
    public static string? GrupoDe(string tipo, string? subtipo, string? peso) => tipo switch
    {
        "Armor" when subtipo == "HelmAquatic" && peso is not null => $"Armor:{peso}:HelmAquatic",
        "Armor" when subtipo is not null && PiezasArmadura.ContainsKey(subtipo) && peso is not null && Pesos.ContainsKey(peso) => $"Armor:{peso}:{subtipo}",
        "Trinket" when subtipo is "Ring" or "Accessory" or "Amulet" => subtipo,
        "Back" => "Back",
        "Relic" => "Relic",
        "UpgradeComponent" when subtipo is "Rune" or "Sigil" => subtipo,
        "Weapon" when subtipo is not null && TiposArma.ContainsKey(subtipo) => "Weapon:" + subtipo,
        _ => null,
    };

    /// <summary>Las legendarias de la armería, con /v2/legendaryarmory?ids=all (id y max_count) y sus objetos (/v2/items).</summary>
    public static List<PiezaLegendaria> LeerPiezas(JsonElement armeria, IEnumerable<JsonElement> objetos)
    {
        var max = new Dictionary<int, int>();
        if (armeria.ValueKind == JsonValueKind.Array)
            foreach (var x in armeria.EnumerateArray())
                if (x.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.Number)
                    max[id.GetInt32()] = x.TryGetProperty("max_count", out var m) && m.ValueKind == JsonValueKind.Number ? Math.Max(1, m.GetInt32()) : 1;
        static string? T(JsonElement e, string n) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        var r = new List<PiezaLegendaria>();
        foreach (var o in objetos)
        {
            if (o.ValueKind != JsonValueKind.Object || !o.TryGetProperty("id", out var idE) || idE.ValueKind != JsonValueKind.Number) continue;
            int id = idE.GetInt32();
            if (id == AvisoViejo || !max.TryGetValue(id, out var mx)) continue;
            var det = o.TryGetProperty("details", out var d) ? d : default;
            if (GrupoDe(T(o, "type") ?? "", T(det, "type"), T(det, "weight_class")) is not { } g) continue;
            r.Add(new PiezaLegendaria(id, T(o, "name") ?? $"Legendaria {id}", T(o, "icon") ?? "", g, mx));
        }
        return r;
    }

    /// <summary>La sección y el nombre de un grupo: («Armadura», «Cabeza ligera»), («Armas», «Espada»)…</summary>
    public static (string seccion, string nombre) Nombre(string grupo)
    {
        var p = grupo.Split(':');
        return p[0] switch
        {
            "Armor" when p.Length == 3 && p[2] == "HelmAquatic" => (Acuatico, $"Casco acuático ({Pesos.GetValueOrDefault(p[1], p[1])})"),
            "Armor" when p.Length == 3 => (Armadura, $"{PiezasArmadura.GetValueOrDefault(p[2], p[2])} ({Pesos.GetValueOrDefault(p[1], p[1])})"),
            "Ring" => (Abalorios, "Anillos"),
            "Accessory" => (Abalorios, "Accesorios"),
            "Amulet" => (Abalorios, "Amuleto"),
            "Back" => (Abalorios, "Espalda"),
            "Rune" => (Mejoras, "Runas"),
            "Sigil" => (Mejoras, "Sellos"),
            "Relic" => (Mejoras, "Reliquia"),
            "Weapon" when p.Length == 2 && ArmasAcuaticas.Contains(p[1]) => (Acuatico, TiposArma.GetValueOrDefault(p[1], p[1])),
            "Weapon" when p.Length == 2 => (Armas, TiposArma.GetValueOrDefault(p[1], p[1])),
            _ => ("", grupo),
        };
    }

    /// <summary>
    /// Los huecos de la armería con lo que tienes (id → copias en la armería). Un hueco caben tantas como la legendaria que más
    /// copias admite de su grupo: 2 anillos, 7 runas, 8 sellos, 4 espadas (dos manos en dos juegos)…
    /// </summary>
    public static List<GrupoArmeria> Grupos(IReadOnlyList<PiezaLegendaria> piezas, IReadOnlyDictionary<int, int> tuyas) =>
        piezas.GroupBy(p => p.Grupo).Select(g =>
        {
            var (sec, nom) = Nombre(g.Key);
            // Runas y sellos: un juego entero es de la misma (7 runas distintas no son un juego); lo demás se suma (dos anillos distintos sí)
            int tienes = g.Key is "Rune" or "Sigil" ? g.Max(p => Math.Min(tuyas.GetValueOrDefault(p.Id), p.Max))
                : g.Sum(p => Math.Min(tuyas.GetValueOrDefault(p.Id), p.Max));
            return new GrupoArmeria(g.Key, sec, nom, g.Max(p => p.Max), tienes, g.OrderBy(p => p.Nombre).ToList());
        }).Where(g => g.Seccion != "").OrderBy(g => Orden(g.Grupo)).ThenBy(g => g.Nombre).ToList();

    private static int Orden(string g)
    {
        var p = g.Split(':');
        if (p[0] == "Armor" && p.Length == 3)
            return (p[1] switch { "Light" => 0, "Medium" => 10, _ => 20 }) + (p[2] == "HelmAquatic" ? 9 : PiezasArmadura.Keys.ToList().IndexOf(p[2]));
        return p[0] switch { "Ring" => 30, "Accessory" => 31, "Amulet" => 32, "Back" => 33, "Rune" => 40, "Sigil" => 41, "Relic" => 42, _ => 50 };
    }

    /// <summary>Lo tuyo: copias de cada legendaria en la armería (de las ubicaciones de la cuenta).</summary>
    public static Dictionary<int, int> Tuyas(Api.DatosCuenta c) =>
        c.Ubicaciones.Where(u => u.Key != AvisoViejo).Select(u => (u.Key, n: u.Value.Where(l => l.lugar == Api.DatosCuenta.Armeria).Sum(l => l.n)))
            .Where(x => x.n > 0).ToDictionary(x => x.Key, x => x.n);

    /// <summary>Cuántas legendarias distintas tienes en la armería (sin el aviso viejo).</summary>
    public static int Cuantas(Api.DatosCuenta c) => Tuyas(c).Count;

    /// <summary>Resumen de una sección: huecos cubiertos de los que hay («Armadura: 3 de 18»).</summary>
    public static (int cubiertos, int huecos) Seccion(IEnumerable<GrupoArmeria> grupos, string seccion)
    {
        var g = grupos.Where(x => x.Seccion == seccion).ToList();
        return (g.Sum(x => x.Cubiertos), g.Sum(x => x.Huecos));
    }

    /// <summary>
    /// Un peso de armadura entero: cuántas piezas de las 6 tienes. Con una legendaria de cada pieza ya cambias de estadísticas
    /// cuando quieras, en todos los personajes de ese peso.
    /// </summary>
    public static (int tienes, int total) Peso(IEnumerable<GrupoArmeria> grupos, string peso)
    {
        var g = grupos.Where(x => x.Seccion == Armadura && x.Grupo.StartsWith($"Armor:{peso}:")).ToList();
        return (g.Count(x => x.Tienes > 0), g.Count);
    }

    /// <summary>Las legendarias que podrían ser la siguiente: las de huecos que aún no llenas (sin las de bajo el agua), una vez cada una.</summary>
    public static List<PiezaLegendaria> Candidatas(IEnumerable<GrupoArmeria> grupos, IReadOnlyDictionary<int, int> tuyas) =>
        grupos.Where(g => !g.Lleno && g.Seccion != Acuatico).SelectMany(g => g.Piezas).Where(p => tuyas.GetValueOrDefault(p.Id) < p.Max).DistinctBy(p => p.Id).ToList();

    // ---- 2.8: lo que más te sirve (según tus personajes) ----

    /// <summary>El peso de armadura de cada profesión («Light», «Medium», «Heavy»).</summary>
    public static readonly IReadOnlyDictionary<string, string> PesoDe = new Dictionary<string, string>
    {
        ["Guardian"] = "Heavy", ["Warrior"] = "Heavy", ["Revenant"] = "Heavy",
        ["Engineer"] = "Medium", ["Ranger"] = "Medium", ["Thief"] = "Medium",
        ["Elementalist"] = "Light", ["Mesmer"] = "Light", ["Necromancer"] = "Light",
    };

    /// <summary>Un personaje, para ver qué huecos de la armería aprovecharía: su profesión, su nivel y los tipos de arma que lleva (en cualquier plantilla).</summary>
    public sealed record UsoPersonaje(string Profesion, int Nivel, IReadOnlyCollection<string> Armas);

    /// <summary>
    /// 2.8: cuántos de tus personajes de nivel 80 aprovecharían cada hueco (grupo): la armadura, los de su peso; los abalorios,
    /// las runas, los sellos y la reliquia, todos; cada arma, los que llevan ese tipo en alguna plantilla de equipo.
    /// </summary>
    public static Dictionary<string, int> Uso(IEnumerable<GrupoArmeria> grupos, IEnumerable<UsoPersonaje> personajes)
    {
        var pjs = personajes.Where(p => p.Nivel >= 80).ToList();
        var r = new Dictionary<string, int>();
        foreach (var g in grupos)
        {
            var p = g.Grupo.Split(':');
            r[g.Grupo] = p[0] switch
            {
                "Armor" when p.Length == 3 => pjs.Count(x => PesoDe.GetValueOrDefault(x.Profesion) == p[1]),
                "Weapon" when p.Length == 2 => pjs.Count(x => x.Armas.Contains(p[1])),
                _ => pjs.Count,
            };
        }
        return r;
    }

    /// <summary>Una recomendación: qué (un peso de armadura entero, o un tipo de arma), cuántos personajes lo usarían y lo que te falta de ello.</summary>
    public sealed record Util(string Nombre, int Personajes, string Falta, List<string> Grupos);

    /// <summary>
    /// 2.8: lo que más te sirve de lo que te falta: cada peso de armadura (como un bloque de 6 piezas) y cada tipo de arma, por
    /// cuántos de tus personajes lo usarían. Sin lo de bajo el agua ni lo que ya tienes lleno, y sin lo que no usaría nadie.
    /// </summary>
    public static List<Util> MasUtil(IReadOnlyList<GrupoArmeria> grupos, IReadOnlyDictionary<int, int> tuyas, IReadOnlyDictionary<string, int> uso, int n = 4)
    {
        var r = new List<Util>();
        foreach (var (peso, nombre) in Pesos)
        {
            var piezas = grupos.Where(g => g.Seccion == Armadura && g.Grupo.StartsWith($"Armor:{peso}:")).ToList();
            var faltan = piezas.Where(g => !g.Lleno).ToList();
            if (faltan.Count == 0) continue;
            int u = uso.GetValueOrDefault(faltan[0].Grupo);
            if (u > 0) r.Add(new Util("Armadura " + nombre, u, faltan.Count == piezas.Count ? $"{piezas.Count} piezas" : $"te faltan {faltan.Count} de {piezas.Count} piezas", faltan.Select(g => g.Grupo).ToList()));
        }
        foreach (var g in grupos.Where(g => g.Seccion == Armas && !g.Lleno))
            if (uso.GetValueOrDefault(g.Grupo) is int u and > 0)
                r.Add(new Util(g.Nombre, u, g.Tienes > 0 ? $"tienes {g.Cubiertos} de {g.Huecos}" : "", new() { g.Grupo }));
        return r.OrderByDescending(x => x.Personajes).ThenBy(x => x.Nombre.StartsWith("Armadura") ? 0 : 1).ThenBy(x => x.Nombre).Take(n).ToList();
    }

    /// <summary>Lo que te queda para una legendaria (calculado con su ruta): cuánto llevas hecho, el oro que falta y los días mínimos.</summary>
    /// <param name="Bloqueos">Lo que no se compra: se consigue jugando (colecciones, mapas, modos…).</param>
    /// <param name="Comprable">Nada se consigue jugando y tu cartera cubre las monedas que piden los vendedores (esquirlas, karma…): solo falta el oro.</param>
    /// <param name="Metas">2.9: lo que falta y sale de un metaevento conocido (objeto, cuántos, fase del calendario, mapa).</param>
    public sealed record Cercania(PiezaLegendaria Pieza, double Hecho, long Oro, int Dias, List<string> Bloqueos, bool Comprable = false,
        List<(string objeto, int faltan, string fase, string mapa)>? Metas = null)
    {
        /// <summary>El porcentaje que se enseña (y por el que se ordena, para que lo que se ve y el orden cuadren).</summary>
        public int Porcentaje => (int)Math.Round(Hecho * 100);
    }

    private static IOrderedEnumerable<Cercania> Ordenar(IEnumerable<Cercania> todas) =>
        todas.OrderByDescending(c => c.Porcentaje).ThenBy(c => c.Bloqueos.Count).ThenBy(c => c.Oro).ThenBy(c => c.Dias).ThenBy(c => c.Pieza.Nombre);

    /// <summary>
    /// Las más cercanas, la mejor de cada sección (armadura, abalorios, mejoras, armas): antes salían tres piezas de la misma
    /// armadura, que cuestan lo mismo. Primero lo que más llevas hecho; a igualdad, lo que menos pide jugando, oro y días.
    /// </summary>
    /// <param name="uso">2.8: cuántos de tus personajes usarían cada hueco (si se sabe): de cada tipo, primero las que alguno usaría
    /// (antes salía de arma un arco corto que no lleva ninguno de tus personajes).</param>
    public static List<Cercania> MasCerca(IEnumerable<Cercania> todas, int n = 4, IReadOnlyDictionary<string, int>? uso = null) =>
        Ordenar(Ordenar(todas).GroupBy(c => Nombre(c.Pieza.Grupo).seccion)
            .Select(g => g.OrderByDescending(c => uso is not null && uso.TryGetValue(c.Pieza.Grupo, out var u) && u == 0 ? 0 : 1).First())).Take(n).ToList();

    /// <summary>
    /// Para el plan de hoy: una legendaria que se termina comprando (con tu oro y las monedas de tu cartera) y para la que ya te llega el oro (la que más
    /// llevas hecha; a igualdad, la más barata). Sin las que ya sigues como objetivo: esas ya salen en tu plan.
    /// </summary>
    public static Cercania? ParaElPlan(IEnumerable<Cercania> todas, long oro, IReadOnlyCollection<int> sigues) =>
        todas.Where(c => c.Comprable && c.Bloqueos.Count == 0 && c.Oro > 0 && c.Oro <= oro && c.Dias <= 1 && !sigues.Contains(c.Pieza.Id))
            .OrderByDescending(c => c.Porcentaje).ThenBy(c => c.Oro).ThenBy(c => c.Pieza.Nombre).FirstOrDefault();
}
