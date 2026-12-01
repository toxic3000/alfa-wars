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
/// <summary>Leyendas (1.4: código del juego, 1-8, solo retornado) y mascotas terrestres (solo guardabosques).</summary>
public sealed record Build(int Plantilla, string Nombre, bool Activa, List<Especializacion> Especializaciones, int?[] Habilidades, int[]? Leyendas = null, int[]? Mascotas = null,
    int?[]? HabilidadesAgua = null, int[]? LeyendasAgua = null, int[]? MascotasAgua = null);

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
    private static readonly HttpClient Http = Api.HttpApi.Crear(40);
    private static List<Ficha>? _fichas;
    private static DateTime _fecha;

    public static async Task<List<Ficha>> Leer(bool forzar = false)
    {
        if (!forzar && _fichas is not null && DateTime.Now - _fecha < TimeSpan.FromMinutes(5)) return _fichas;
        var clave = AlmacenClave.Cargar() ?? throw new InvalidOperationException("Falta la clave de API");
        byte[] bytes;
        DeLaCopia = null;
        // La lectura de la cuenta ya pidió lo mismo hace menos de 5 minutos: se reutiliza (esa consulta tarda 3-6 s)
        if (!forzar && ClienteGw2.SirveLaGuardada("characters?ids=all", clave, DateTime.UtcNow, out var guardados)) bytes = guardados;
        else
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, "characters?ids=all");
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
                req.Headers.Add("X-Schema-Version", "2022-03-23T19:00:00.000Z");
                using var res = await Http.SendAsync(req);
                res.EnsureSuccessStatusCode();
                bytes = await res.Content.ReadAsByteArrayAsync();
                ClienteGw2.GuardarRespuesta("characters?ids=all", clave, bytes, DateTime.UtcNow);
            }
            // 0.9.11: con la clave revocada o sin permiso se dice (antes salía la copia con «la API no responde»)
            catch (Exception ex) when (File.Exists(RutaCopia) && ex is not HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.BadRequest })
            {
                // Plan B: la API no responde — los personajes de la última vez que se leyeron
                bytes = File.ReadAllBytes(RutaCopia);
                DeLaCopia = File.GetLastWriteTime(RutaCopia);
            }
        }
        if (DeLaCopia is null)
        {
            // Copia para cuando no haya conexión (venga de la API o de la lectura de la cuenta)
            var copia = bytes;
            _ = Task.Run(() =>
            {
                try { File.WriteAllBytes(RutaCopia + ".tmp", copia); File.Move(RutaCopia + ".tmp", RutaCopia, true); }
                catch (Exception ex) { Api.Registro.Escribir("personajes.json: " + ex.Message); }
            });
        }
        using var doc = JsonDocument.Parse(bytes);
        _fichas = doc.RootElement.EnumerateArray().Select(LeerFicha).ToList();
        _fecha = DateTime.Now;
        return _fichas;
    }

    /// <summary>Si los personajes vienen de la copia guardada (la API no respondió), de cuándo es.</summary>
    public static DateTime? DeLaCopia { get; private set; }
    private static string RutaCopia => Path.Combine(Rutas.Datos, "personajes.json");

    /// <summary>Al cambiar o borrar la clave: los personajes de la otra cuenta no se enseñan como tuyos.</summary>
    public static void Olvidar() { _fichas = null; }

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
                // 1.4: leyendas («Legend3» → 3, el código del juego; un hueco vacío cuenta como 0 para no mover la otra), mascotas y lo de bajo el agua
                static int[]? Leyendas(JsonElement b, string campo) => b.TryGetProperty(campo, out var lg) && lg.ValueKind == JsonValueKind.Array
                    ? lg.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String && int.TryParse((x.GetString() ?? "").Replace("Legend", ""), out var n) ? n : 0).ToArray() : null;
                static int[]? Mascotas(JsonElement b, string campo) => b.TryGetProperty("pets", out var pe) && pe.ValueKind == JsonValueKind.Object && pe.TryGetProperty(campo, out var pt) && pt.ValueKind == JsonValueKind.Array
                    ? pt.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetInt32() : 0).ToArray() : null;
                int?[]? agua = b.TryGetProperty("aquatic_skills", out var aq) && aq.ValueKind == JsonValueKind.Object
                    ? new[] { N(aq.GetProperty("heal")) }.Concat(aq.GetProperty("utilities").EnumerateArray().Select(N)).Append(N(aq.GetProperty("elite"))).ToArray() : null;
                builds.Add(new Build(t.GetProperty("tab").GetInt32(), b.GetProperty("name").GetString() ?? "", t.GetProperty("is_active").GetBoolean(), specs, hab,
                    Leyendas(b, "legends"), Mascotas(b, "terrestrial"), agua, Leyendas(b, "aquatic_legends"), Mascotas(b, "aquatic")));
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
    private static readonly HashSet<(string, int)> _noExisten = new();
    private static readonly Dictionary<string, Dictionary<int, JsonElement>> _respaldo = new();

    /// <summary>Detalles de la API para ids de un tipo (items, itemstats, specializations, traits, skills, titles), en español.</summary>
    public static async Task<Dictionary<int, JsonElement>> Detalles(string tipo, IEnumerable<int> ids)
    {
        var tabla = _ref.TryGetValue(tipo, out var t) ? t : _ref[tipo] = CargarDisco(tipo);
        // Los ids que la API no devuelve (objetos retirados) se recuerdan en la sesión: antes se volvían a pedir en cada visita
        // a Cuenta y se reescribía en disco la tabla entera cada vez
        var faltan = ids.Where(i => i > 0 && !tabla.ContainsKey(i) && !_noExisten.Contains((tipo, i))).Distinct().ToList();
        int antes = tabla.Count;
        foreach (var lote in faltan.Chunk(150))
        {
            try
            {
                var texto = await Http.GetStringAsync($"{tipo}?lang=es&ids=" + string.Join(',', lote));
                using var doc = JsonDocument.Parse(texto);
                foreach (var e in doc.RootElement.EnumerateArray()) tabla[e.GetProperty("id").GetInt32()] = e.Clone();
                foreach (var i in lote) if (!tabla.ContainsKey(i)) _noExisten.Add((tipo, i));
            }
            catch (System.Net.Http.HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                foreach (var i in lote) _noExisten.Add((tipo, i));   // «ninguno existe»
            }
            catch (Exception ex)
            {
                Registro.Escribir($"Detalles de {tipo}: {ex.Message}");
                // Sin conexión: lo de la tabla vieja (de más de 14 días), mejor que nada (antes salían sin nombre ni icono)
                if (_respaldo.TryGetValue(tipo, out var r)) foreach (var i in lote) if (r.TryGetValue(i, out var e)) tabla.TryAdd(i, e);
            }
        }
        if (tabla.Count > antes) GuardarDisco(tipo, tabla);
        return tabla;
    }

    private static string RutaDisco(string tipo) => Path.Combine(Directory.CreateDirectory(Path.Combine(Rutas.Datos, "referencias")).FullName, tipo + ".json");

    private static Dictionary<int, JsonElement> CargarDisco(string tipo)
    {
        try
        {
            var f = RutaDisco(tipo);
            if (File.Exists(f))
            {
                var t = JsonSerializer.Deserialize<Dictionary<int, JsonElement>>(File.ReadAllText(f)) ?? new();
                if (DateTime.Now - File.GetLastWriteTime(f) < TimeSpan.FromDays(14)) return t;
                _respaldo[tipo] = t;   // vieja: se vuelve a pedir, y se usa solo si la API no responde
            }
        }
        catch { }
        return new();
    }

    private static void GuardarDisco(string tipo, Dictionary<int, JsonElement> t)
    {
        try { Datos.ArchivoSeguro.Escribir(RutaDisco(tipo), JsonSerializer.Serialize(t)); } catch { }
    }

    private static DatosBuild? _datosBuild;

    /// <summary>
    /// 1.4: lo que hace falta para leer códigos de build: las profesiones (código y paleta de habilidades, con el esquema de 2019 que
    /// la trae) y los rasgos mayores de cada especialización. Públicos; se guardan en el PC 14 días.
    /// </summary>
    /// <summary>Null si no están completos (sin conexión y sin copia): nunca se compara ni se copia con datos a medias.</summary>
    public static async Task<DatosBuild?> DatosBuild(bool renovar = false)
    {
        if (!renovar && _datosBuild is { } ya) return ya;
        if (!renovar && DateTime.UtcNow - _datosBuildFallo < TimeSpan.FromMinutes(2)) return null;   // sin conexión: no reintentar a cada clic
        var d = new DatosBuild();
        using (var prof = await Publico("professions?ids=all&lang=es&v=2019-12-19T00:00:00.000Z", "profesiones-paleta", renovar))
            if (prof is not null) foreach (var e in prof.RootElement.EnumerateArray()) d.CargarProfesion(e);
        using (var specs = await Publico("specializations?ids=all&lang=es", "especializaciones-todas", renovar))
            if (specs is not null) foreach (var e in specs.RootElement.EnumerateArray()) d.CargarEspecializacion(e);
        if (d.Profesiones.Count < 9 || d.Rasgos.Count == 0) { _datosBuildFallo = DateTime.UtcNow; return null; }
        return _datosBuild = d;
    }

    private static DateTime _datosBuildFallo;

    private static (DateTime cuando, Task<List<Datos.PistaMaestria>?> t)? _pistas;

    /// <summary>2.1: las pistas de maestría y lo que cuesta cada nivel (públicas, en español; guardadas en el PC 14 días).</summary>
    public static Task<List<Datos.PistaMaestria>?> PistasMaestria()
    {
        if (_pistas is { } p && (!p.t.IsCompleted || (p.t.IsCompletedSuccessfully && p.t.Result is { Count: > 0 }) || DateTime.UtcNow - p.cuando < TimeSpan.FromMinutes(2))) return p.t;
        var t = Leer();
        _pistas = (DateTime.UtcNow, t);
        return t;

        static async Task<List<Datos.PistaMaestria>?> Leer()
        {
            using var doc = await Publico("masteries?ids=all&lang=es", "maestrias");
            return doc is null ? null : Datos.Maestrias.LeerPistas(doc.RootElement) is { Count: > 0 } l ? l : null;
        }
    }

    private static (DateTime cuando, Task<List<Datos.PiezaLegendaria>?> t)? _legendarias;

    /// <summary>2.2: las legendarias de la armería, con su hueco y cuántas copias caben (públicas, en español; guardadas 14 días).</summary>
    public static Task<List<Datos.PiezaLegendaria>?> PiezasLegendarias()
    {
        if (_legendarias is { } p && (!p.t.IsCompleted || (p.t.IsCompletedSuccessfully && p.t.Result is { Count: > 0 }) || DateTime.UtcNow - p.cuando < TimeSpan.FromMinutes(2))) return p.t;
        var t = Leer();
        _legendarias = (DateTime.UtcNow, t);
        return t;

        static async Task<List<Datos.PiezaLegendaria>?> Leer()
        {
            using var lista = await Publico("legendaryarmory?ids=all", "armeria");
            if (lista is null || lista.RootElement.ValueKind != JsonValueKind.Array) return null;
            var ids = lista.RootElement.EnumerateArray().Where(x => x.TryGetProperty("id", out var i) && i.ValueKind == JsonValueKind.Number)
                .Select(x => x.GetProperty("id").GetInt32()).OrderBy(x => x).ToList();
            var docs = new List<JsonDocument>();
            try
            {
                // De 200 en 200 (lo que deja la API). El nombre del archivo lleva la primera id: si la lista cambia, se pide de nuevo
                for (int i = 0; i < ids.Count; i += 200)
                {
                    var trozo = ids.Skip(i).Take(200).ToList();
                    // Revisión 2.2: el archivo lleva una huella de sus ids (si entra una legendaria nueva en medio, se pide de nuevo)
                    var huella = trozo.Aggregate(17L, (h, x) => unchecked(h * 31 + x)).ToString("x");
                    var d = await Publico("items?lang=es&ids=" + string.Join(",", trozo), $"armeria-objetos-{huella}");
                    if (d is null) return null;   // a medias no: faltarían huecos enteros hasta reiniciar
                    docs.Add(d);
                }
                var r = Datos.Armeria.LeerPiezas(lista.RootElement, docs.Where(d => d.RootElement.ValueKind == JsonValueKind.Array).SelectMany(d => d.RootElement.EnumerateArray()));
                return r.Count > 0 ? r : null;
            }
            finally { foreach (var d in docs) d.Dispose(); }
        }
    }

    /// <summary>Una consulta pública entera guardada en el PC (14 días; si la API no responde, la guardada aunque sea vieja).</summary>
    private static async Task<JsonDocument?> Publico(string ruta, string archivo, bool renovar = false)
    {
        var f = RutaDisco(archivo);
        try { if (!renovar && File.Exists(f) && DateTime.Now - File.GetLastWriteTime(f) < TimeSpan.FromDays(14)) return JsonDocument.Parse(File.ReadAllText(f)); } catch { }
        try
        {
            var texto = await Http.GetStringAsync(ruta);
            var doc = JsonDocument.Parse(texto);
            try { Datos.ArchivoSeguro.Escribir(f, texto); } catch { }
            return doc;
        }
        catch (Exception ex)
        {
            Registro.Escribir($"{archivo}: {ex.Message}");
            try { return File.Exists(f) ? JsonDocument.Parse(File.ReadAllText(f)) : null; } catch { return null; }
        }
    }

    /// <summary>La habilidad de cambio de cada leyenda (por su código del juego), para su nombre e icono (de /v2/legends, 1-12-2026).</summary>
    public static readonly IReadOnlyDictionary<int, int> LeyendaHabilidad = new Dictionary<int, int>
        { [1] = 28085, [2] = 28134, [3] = 28419, [4] = 28494, [5] = 41858, [6] = 28195, [7] = 62749, [8] = 76610 };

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
            // La joya de los abalorios exóticos (p. ej. +32 potencia): antes no se sumaba y salían ~200 puntos de menos con 6 exóticos.
            // Las runas y los sellos van aparte (sus efectos son por piezas o texto)
            if (Abalorios.Contains(p.Ranura))
                foreach (var m in p.Mejoras)
                    if (objetos.TryGetValue(m, out var mo) && mo.TryGetProperty("details", out var md) && md.TryGetProperty("infix_upgrade", out var mix) && mix.TryGetProperty("attributes", out var ma))
                        foreach (var x in ma.EnumerateArray()) Sumar(x.GetProperty("attribute").GetString() ?? "", x.GetProperty("modifier").GetInt32());
            foreach (var inf in p.Infusiones)
                if (objetos.TryGetValue(inf, out var io) && io.TryGetProperty("details", out var idt) && idt.TryGetProperty("infix_upgrade", out var iix) && iix.TryGetProperty("attributes", out var ia))
                    foreach (var x in ia.EnumerateArray()) Sumar(x.GetProperty("attribute").GetString() ?? "", x.GetProperty("modifier").GetInt32());
        }
        return r;
    }

    // ---------------- totales como en el panel de héroe ----------------

    /// <summary>A nivel 80, cada personaje tiene 1000 de potencia, precisión, dureza y vitalidad de base.</summary>
    public const int Base80 = 1000;

    private static readonly (string texto, string atributo)[] TextosAtributo =
    {
        ("poder de curación", "HealingPower"), ("daño de condición", "ConditionDamage"), ("potencia", "Power"), ("precisión", "Precision"),
        ("dureza", "Toughness"), ("vitalidad", "Vitality"), ("ferocidad", "Ferocity"), ("pericia", "Expertise"), ("concentración", "Concentration"),
        ("curación", "HealingPower"),
    };

    /// <summary>Lo que da «+N a todas las estadísticas»: los nueve atributos (según la wiki oficial).</summary>
    private static readonly string[] TodosLosAtributos = { "Power", "Precision", "Toughness", "Vitality", "Ferocity", "HealingPower", "ConditionDamage", "Expertise", "Concentration" };

    /// <summary>Claves de los porcentajes de duración que dan algunas runas (no son atributos: van a los derivados).</summary>
    public const string PorcentajeCondiciones = "%Condiciones", PorcentajeVentajas = "%Ventajas";

    /// <summary>
    /// Una bonificación de runa como la da la API en español («+25 de potencia», «+125 de curación», «+8 a todas las estadísticas»,
    /// «+5 % de duración de bendición»). Las que no cambian un atributo ni la duración de condiciones o ventajas
    /// («+10 % de duración de furia», «+25 % de velocidad de movimiento») dan null.
    /// </summary>
    internal static List<(string atributo, int n)>? LeerBonificacion(string texto)
    {
        var t = texto.Trim().ToLowerInvariant();
        var p = System.Text.RegularExpressions.Regex.Match(t, @"^\+(\d+)\s*%\s+de\s+duración\s+de\s+(condición|condiciones|bendición|bendiciones|ventajas?)\.?$");
        if (p.Success) return new() { (p.Groups[2].Value.StartsWith("condici") ? PorcentajeCondiciones : PorcentajeVentajas, int.Parse(p.Groups[1].Value)) };
        var m = System.Text.RegularExpressions.Regex.Match(t, @"^\+(\d+)\s+(?:de|a)\s+(.+?)\.?$");
        if (!m.Success) return null;
        int n = int.Parse(m.Groups[1].Value);
        var resto = m.Groups[2].Value;
        if (resto.StartsWith("todas las estadísticas") || resto.StartsWith("todos los atributos")) return TodosLosAtributos.Select(a => (a, n)).ToList();
        foreach (var (nombre, a) in TextosAtributo)
            if (resto == nombre) return new() { (a, n) };
        return null;
    }

    /// <summary>Atributos que dan las runas de la armadura puesta: cada runa da sus bonificaciones según cuántas iguales lleves (hasta 6).</summary>
    public static Dictionary<string, int> Runas(Ficha f, Dictionary<int, JsonElement> objetos)
    {
        var r = new Dictionary<string, int>();
        var runas = f.Puesto.Where(p => Armadura.Contains(p.Ranura)).SelectMany(p => p.Mejoras)
            .Where(id => objetos.TryGetValue(id, out var o) && o.TryGetProperty("details", out var d) && d.TryGetProperty("bonuses", out _));
        foreach (var g in runas.GroupBy(id => id))
        {
            var bon = objetos[g.Key].GetProperty("details").GetProperty("bonuses").EnumerateArray().Select(b => b.GetString() ?? "").ToList();
            foreach (var texto in bon.Take(Math.Min(6, g.Count())))
                foreach (var (a, n) in LeerBonificacion(texto) ?? new())
                    r[a] = r.GetValueOrDefault(a) + n;
        }
        return r;
    }

    /// <summary>
    /// Atributos totales como en el panel de héroe: base de nivel 80 + equipo (prefijos e infusiones) + runas.
    /// Sin rasgos, ventajas ni comida. Por debajo de nivel 80 no se suma la base (cambia con cada nivel).
    /// </summary>
    public static Dictionary<string, int> AtributosTotales(Ficha f, Dictionary<int, JsonElement> objetos)
    {
        var r = AtributosEquipo(f, objetos);
        r.Remove("AgonyResistance");
        foreach (var (a, n) in Runas(f, objetos)) if (!a.StartsWith('%')) r[a] = r.GetValueOrDefault(a) + n;
        if (f.Nivel >= 80)
            foreach (var a in new[] { "Power", "Precision", "Toughness", "Vitality" }) r[a] = r.GetValueOrDefault(a) + Base80;
        return r;
    }

    /// <summary>Salud de base a nivel 80 según la profesión (alta, media o baja).</summary>
    public static int SaludBase(string profesion) => profesion switch
    {
        "Warrior" or "Necromancer" => 9212,
        "Engineer" or "Ranger" or "Mesmer" or "Revenant" => 5922,
        _ => 1645,
    };

    public sealed record Derivados(double Critico, double DanoCritico, int Salud, int Armadura, double DuracionCondiciones, double DuracionVentajas);

    /// <summary>
    /// Lo que el panel de héroe calcula a partir de los atributos (fórmulas del juego a nivel 80):
    /// crítico 5 % + (precisión − 1000) / 21; daño crítico 150 % + ferocidad / 15; salud base + vitalidad × 10;
    /// armadura = defensa de las piezas + dureza; duración de condiciones = pericia / 15 (+ el % de las runas); de ventajas = concentración / 15 (+ runas).
    /// </summary>
    public static Derivados Calcular(Ficha f, Dictionary<string, int> totales, Dictionary<int, JsonElement> objetos)
    {
        int defensa = f.Puesto.Where(p => Armadura.Contains(p.Ranura))
            .Sum(p => objetos.TryGetValue(p.Id, out var o) && o.TryGetProperty("details", out var d) && d.TryGetProperty("defense", out var df) && df.ValueKind == JsonValueKind.Number ? df.GetInt32() : 0);
        int T(string a) => totales.GetValueOrDefault(a);
        var runas = Runas(f, objetos);
        return new Derivados(
            Math.Clamp(5 + (T("Precision") - Base80) / 21.0, 0, 100),
            150 + T("Ferocity") / 15.0,
            SaludBase(f.Profesion) + T("Vitality") * 10,
            defensa + T("Toughness"),
            Math.Min(100, T("Expertise") / 15.0 + runas.GetValueOrDefault(PorcentajeCondiciones)),
            Math.Min(100, T("Concentration") / 15.0 + runas.GetValueOrDefault(PorcentajeVentajas)));
    }

    /// <summary>Rareza de cada pieza que lleva puesta (para saber cuánto le falta para ascendido o legendario).</summary>
    public static Dictionary<string, string> Rarezas(Ficha f, Dictionary<int, JsonElement> objetos) =>
        f.Puesto.Where(p => objetos.ContainsKey(p.Id)).GroupBy(p => p.Ranura)
            .ToDictionary(g => g.Key, g => objetos[g.First().Id].GetProperty("rarity").GetString() ?? "");
}
