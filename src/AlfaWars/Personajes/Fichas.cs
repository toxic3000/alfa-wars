using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Personajes;

/// <summary>Una pieza de equipo de un personaje, con sus mejoras.</summary>
public sealed record Pieza(string Ranura, int Id, int[] Mejoras, int[] Infusiones, int? Prefijo, Dictionary<string, int>? Atributos,
    string Ubicacion, int[] Plantillas);

public sealed record Especializacion(int Id, int[] Rasgos);
public sealed record Build(int Plantilla, string Nombre, bool Activa, List<Especializacion> Especializaciones, int?[] Habilidades);

/// <summary>Todo lo que se sabe de un personaje (API oficial, permisos characters + builds + inventories).</summary>
public sealed record Ficha(
    string Nombre, string Profesion, string Raza, string Genero, int Nivel, int Horas, int Muertes, DateTime Creado,
    string? Gremio, int? Titulo, List<Api.Disciplina> Disciplinas,
    int HuecosUsados, int HuecosTotales, List<Pieza> Equipo, int PlantillaEquipo, List<(int tab, string nombre)> PlantillasEquipo,
    List<Build> Builds)
{
    public Build? BuildActiva => Builds.FirstOrDefault(b => b.Activa) ?? Builds.FirstOrDefault();
    /// <summary>Lo que lleva puesto ahora (plantilla de equipo activa).</summary>
    public IEnumerable<Pieza> Puesto => Equipo.Where(p => p.Ubicacion.StartsWith("Equipped") && (p.Plantillas.Length == 0 || p.Plantillas.Contains(PlantillaEquipo)));
}

/// <summary>Datos de referencia (nombres e iconos) que se piden una vez y se guardan en el PC.</summary>
public sealed record Referencia(int Id, string Nombre, string Icono, string Extra = "");

/// <summary>Lee las fichas de los personajes y resuelve nombres de objetos, prefijos, rasgos, habilidades, gremios y títulos.</summary>
public static class Fichas
{
    private static readonly HttpClient Http = new() { BaseAddress = new Uri("https://api.guildwars2.com/v2/"), Timeout = TimeSpan.FromSeconds(40) };
    private static List<Ficha>? _fichas;
    private static DateTime _fecha;

    public static async Task<List<Ficha>> Leer(bool forzar = false)
    {
        if (!forzar && _fichas is not null && DateTime.Now - _fecha < TimeSpan.FromMinutes(5)) return _fichas;
        var clave = AlmacenClave.Cargar() ?? throw new InvalidOperationException("Falta la API key");
        using var req = new HttpRequestMessage(HttpMethod.Get, "characters?ids=all");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
        req.Headers.Add("X-Schema-Version", "2022-03-23T19:00:00.000Z");
        using var res = await Http.SendAsync(req);
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        _fichas = doc.RootElement.EnumerateArray().Select(LeerFicha).ToList();
        _fecha = DateTime.Now;
        return _fichas;
    }

    private static int[] Enteros(JsonElement e, string prop) =>
        e.TryGetProperty(prop, out var a) && a.ValueKind == JsonValueKind.Array ? a.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Number).Select(x => x.GetInt32()).ToArray() : Array.Empty<int>();

    private static Ficha LeerFicha(JsonElement c)
    {
        var equipo = new List<Pieza>();
        if (c.TryGetProperty("equipment", out var eq))
            foreach (var e in eq.EnumerateArray())
            {
                int? prefijo = null; Dictionary<string, int>? attrs = null;
                if (e.TryGetProperty("stats", out var st))
                {
                    prefijo = st.GetProperty("id").GetInt32();
                    if (st.TryGetProperty("attributes", out var at)) attrs = at.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetInt32());
                }
                equipo.Add(new Pieza(e.TryGetProperty("slot", out var sl) ? sl.GetString() ?? "" : "", e.GetProperty("id").GetInt32(), Enteros(e, "upgrades"), Enteros(e, "infusions"),
                    prefijo, attrs, e.TryGetProperty("location", out var l) ? l.GetString() ?? "" : "Equipped", Enteros(e, "tabs")));
            }
        int usados = 0, totales = 0;
        if (c.TryGetProperty("bags", out var bolsas))
            foreach (var b in bolsas.EnumerateArray().Where(b => b.ValueKind == JsonValueKind.Object))
            {
                totales += b.GetProperty("size").GetInt32();
                usados += b.GetProperty("inventory").EnumerateArray().Count(x => x.ValueKind == JsonValueKind.Object);
            }
        var builds = new List<Build>();
        if (c.TryGetProperty("build_tabs", out var bt))
            foreach (var t in bt.EnumerateArray())
            {
                var b = t.GetProperty("build");
                var specs = b.GetProperty("specializations").EnumerateArray().Where(s => s.GetProperty("id").ValueKind == JsonValueKind.Number)
                    .Select(s => new Especializacion(s.GetProperty("id").GetInt32(), s.GetProperty("traits").EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetInt32() : 0).ToArray())).ToList();
                var sk = b.GetProperty("skills");
                int? N(JsonElement x) => x.ValueKind == JsonValueKind.Number ? x.GetInt32() : null;
                var hab = new[] { N(sk.GetProperty("heal")) }.Concat(sk.GetProperty("utilities").EnumerateArray().Select(N)).Append(N(sk.GetProperty("elite"))).ToArray();
                builds.Add(new Build(t.GetProperty("tab").GetInt32(), b.GetProperty("name").GetString() ?? "", t.GetProperty("is_active").GetBoolean(), specs, hab));
            }
        var tabsEquipo = c.TryGetProperty("equipment_tabs", out var et)
            ? et.EnumerateArray().Select(t => (t.GetProperty("tab").GetInt32(), t.GetProperty("name").GetString() ?? "")).ToList() : new();
        return new Ficha(c.GetProperty("name").GetString() ?? "", c.GetProperty("profession").GetString() ?? "", c.GetProperty("race").GetString() ?? "",
            c.GetProperty("gender").GetString() ?? "", c.GetProperty("level").GetInt32(), c.GetProperty("age").GetInt32() / 3600,
            c.TryGetProperty("deaths", out var d) ? d.GetInt32() : 0, c.TryGetProperty("created", out var cr) ? cr.GetDateTime() : default,
            c.TryGetProperty("guild", out var g) ? g.GetString() : null, c.TryGetProperty("title", out var ti) && ti.ValueKind == JsonValueKind.Number ? ti.GetInt32() : null,
            c.TryGetProperty("crafting", out var cf) ? cf.EnumerateArray().Select(x => new Api.Disciplina(x.GetProperty("discipline").GetString() ?? "", x.GetProperty("rating").GetInt32(), x.GetProperty("active").GetBoolean())).ToList() : new(),
            usados, totales, equipo, c.TryGetProperty("active_equipment_tab", out var ae) ? ae.GetInt32() : 1, tabsEquipo, builds);
    }

    // ---------------- referencias (nombres, iconos) con caché en el PC ----------------

    private static readonly Dictionary<string, Dictionary<int, JsonElement>> _ref = new();

    /// <summary>Detalles de la API para ids de un tipo (items, itemstats, specializations, traits, skills, titles), en español.</summary>
    public static async Task<Dictionary<int, JsonElement>> Detalles(string tipo, IEnumerable<int> ids)
    {
        var tabla = _ref.TryGetValue(tipo, out var t) ? t : _ref[tipo] = CargarDisco(tipo);
        var faltan = ids.Where(i => i > 0 && !tabla.ContainsKey(i)).Distinct().ToList();
        foreach (var lote in faltan.Chunk(150))
        {
            try
            {
                var texto = await Http.GetStringAsync($"{tipo}?lang=es&ids=" + string.Join(',', lote));
                using var doc = JsonDocument.Parse(texto);
                foreach (var e in doc.RootElement.EnumerateArray()) tabla[e.GetProperty("id").GetInt32()] = e.Clone();
            }
            catch (Exception ex) { Registro.Escribir($"Detalles de {tipo}: {ex.Message}"); }
        }
        if (faltan.Count > 0) GuardarDisco(tipo, tabla);
        return tabla;
    }

    private static string RutaDisco(string tipo) => Path.Combine(Directory.CreateDirectory(Path.Combine(Rutas.Datos, "referencias")).FullName, tipo + ".json");

    private static Dictionary<int, JsonElement> CargarDisco(string tipo)
    {
        try
        {
            var f = RutaDisco(tipo);
            if (File.Exists(f) && DateTime.Now - File.GetLastWriteTime(f) < TimeSpan.FromDays(14))
                return JsonSerializer.Deserialize<Dictionary<int, JsonElement>>(File.ReadAllText(f)) ?? new();
        }
        catch { }
        return new();
    }

    private static void GuardarDisco(string tipo, Dictionary<int, JsonElement> t)
    {
        try { Datos.ArchivoSeguro.Escribir(RutaDisco(tipo), JsonSerializer.Serialize(t)); } catch { }
    }

    public static string Nombre(Dictionary<int, JsonElement> t, int id) =>
        t.TryGetValue(id, out var e) && e.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";

    public static string Icono(Dictionary<int, JsonElement> t, int id) =>
        t.TryGetValue(id, out var e) && e.TryGetProperty("icon", out var n) ? n.GetString() ?? "" : "";

    /// <summary>Nombre y etiqueta de un gremio (público).</summary>
    public static async Task<string?> Gremio(string id)
    {
        var f = Path.Combine(Directory.CreateDirectory(Path.Combine(Rutas.Datos, "referencias")).FullName, "gremios.json");
        Dictionary<string, string> cache;
        try { cache = File.Exists(f) ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(f)) ?? new() : new(); } catch { cache = new(); }
        if (cache.TryGetValue(id, out var n)) return n;
        try
        {
            using var doc = JsonDocument.Parse(await Http.GetStringAsync($"guild/{id}"));
            n = $"{doc.RootElement.GetProperty("name").GetString()} [{doc.RootElement.GetProperty("tag").GetString()}]";
            cache[id] = n;
            Datos.ArchivoSeguro.Escribir(f, JsonSerializer.Serialize(cache));
            return n;
        }
        catch { return null; }
    }

    // ---------------- cálculos ----------------

    public static readonly string[] Armadura = { "Helm", "Shoulders", "Coat", "Gloves", "Leggings", "Boots" };
    public static readonly string[] Abalorios = { "Backpack", "Accessory1", "Accessory2", "Amulet", "Ring1", "Ring2" };
    public static readonly string[] Armas = { "WeaponA1", "WeaponA2", "WeaponB1", "WeaponB2" };

    public static string NombreRanura(string r) => r switch
    {
        "Helm" => "Casco", "Shoulders" => "Hombreras", "Coat" => "Peto", "Gloves" => "Guantes", "Leggings" => "Pantalones", "Boots" => "Botas",
        "Backpack" => "Espalda", "Accessory1" => "Accesorio 1", "Accessory2" => "Accesorio 2", "Amulet" => "Amuleto", "Ring1" => "Anillo 1", "Ring2" => "Anillo 2",
        "WeaponA1" => "Arma A (mano principal)", "WeaponA2" => "Arma A (mano secundaria)", "WeaponB1" => "Arma B (mano principal)", "WeaponB2" => "Arma B (mano secundaria)",
        "HelmAquatic" => "Casco acuático", "WeaponAquaticA" => "Arma acuática A", "WeaponAquaticB" => "Arma acuática B",
        "Sickle" => "Hoz", "Axe" => "Hacha de recolección", "Pick" => "Pico", "FishingRod" => "Caña de pescar", "Relic" => "Reliquia",
        "PowerCore" => "Núcleo de energía", "SensoryArray" => "Matriz sensorial", "ServiceChip" => "Chip de servicio",
        _ => r,
    };

    public static string NombreAtributo(string a) => a switch
    {
        "Power" => "Potencia", "Precision" => "Precisión", "Toughness" => "Dureza", "Vitality" => "Vitalidad",
        "CritDamage" or "Ferocity" => "Ferocidad", "ConditionDamage" => "Daño de condición", "ConditionDuration" or "Expertise" => "Pericia",
        "Healing" or "HealingPower" => "Poder de curación", "BoonDuration" or "Concentration" => "Concentración", "AgonyResistance" => "Resistencia a la agonía",
        _ => a,
    };

    /// <summary>
    /// Atributos que da lo que lleva puesto (prefijos e infusiones). No incluye runas, rasgos ni consumibles:
    /// la API da esos efectos como texto, no como números.
    /// </summary>
    public static Dictionary<string, int> AtributosEquipo(Ficha f, Dictionary<int, JsonElement> objetos)
    {
        var r = new Dictionary<string, int>();
        void Sumar(string a, int n) { a = a == "CritDamage" ? "Ferocity" : a == "ConditionDuration" ? "Expertise" : a == "BoonDuration" ? "Concentration" : a == "Healing" ? "HealingPower" : a;
                                      r[a] = r.GetValueOrDefault(a) + n; }
        foreach (var p in f.Puesto.Where(p => Armadura.Contains(p.Ranura) || Abalorios.Contains(p.Ranura) || p.Ranura is "WeaponA1" or "WeaponA2"))
        {
            if (p.Atributos is { } at) foreach (var (a, n) in at) Sumar(a, n);
            else if (objetos.TryGetValue(p.Id, out var o) && o.TryGetProperty("details", out var d) && d.TryGetProperty("infix_upgrade", out var ix) && ix.TryGetProperty("attributes", out var attrs))
                foreach (var x in attrs.EnumerateArray()) Sumar(x.GetProperty("attribute").GetString() ?? "", x.GetProperty("modifier").GetInt32());
            foreach (var inf in p.Infusiones)
                if (objetos.TryGetValue(inf, out var io) && io.TryGetProperty("details", out var idt) && idt.TryGetProperty("infix_upgrade", out var iix) && iix.TryGetProperty("attributes", out var ia))
                    foreach (var x in ia.EnumerateArray()) Sumar(x.GetProperty("attribute").GetString() ?? "", x.GetProperty("modifier").GetInt32());
        }
        return r;
    }

    /// <summary>Rareza de cada pieza que lleva puesta (para saber cuánto le falta para ascendido o legendario).</summary>
    public static Dictionary<string, string> Rarezas(Ficha f, Dictionary<int, JsonElement> objetos) =>
        f.Puesto.Where(p => objetos.ContainsKey(p.Id)).GroupBy(p => p.Ranura)
            .ToDictionary(g => g.Key, g => objetos[g.First().Id].GetProperty("rarity").GetString() ?? "");
}
