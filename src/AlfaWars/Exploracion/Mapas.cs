using System.IO;
using System.Net.Http;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Exploracion;

/// <summary>Los números se guardan en tu progreso de exploración: nunca se cambian ni se reordenan.</summary>
public enum TipoPunto { PuntoRuta = 0, Interes = 1, Vista = 2, Corazon = 3, Desafio = 4, Maestria = 5, /* 3.3: una misión, un evento… (no cuenta para explorar) */ Destino = 6 }

/// <summary>Un mapa jugable con lo que cuenta para completarlo.</summary>
public sealed record MapaInfo(int Id, string Nombre, string Region, int Continente, int Planta, int RegionId, int NivelMin, int NivelMax, string Tipo);

/// <summary>Un punto a descubrir o completar, en coordenadas del continente (las de la API).</summary>
public sealed record Punto(TipoPunto Tipo, int Id, string Nombre, float X, float Y, int Nivel = 0, string? Chat = null)
{
    /// <summary>3.8: a qué altura está, en metros (como la del personaje), si se sabe: la API de los mapas no la da.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public float? Altura { get; init; }

    public string Clave => $"{(int)Tipo}:{Id}";

    /// <summary>Puntos de ruta, de interés y vistas se descubren al llegar; corazones, desafíos y maestrías hay que hacerlos.</summary>
    public bool SeDescubreAlLlegar => Tipo is TipoPunto.PuntoRuta or TipoPunto.Interes;

    /// <summary>A qué distancia (unidades de continente) cuenta como «has llegado».</summary>
    public float Radio => Tipo switch
    {
        TipoPunto.Corazon => 60,    // los corazones son zonas grandes
        TipoPunto.Vista => 6,       // las vistas hay que escalarlas
        TipoPunto.Destino => 25,
        TipoPunto.Desafio or TipoPunto.Maestria => 10,
        _ => 18,
    };

    public string Icono => Tipo switch
    {
        TipoPunto.PuntoRuta => "◆", TipoPunto.Interes => "◇", TipoPunto.Vista => "▲",
        TipoPunto.Corazon => "♥", TipoPunto.Desafio => "✦", TipoPunto.Destino => "★", _ => "✧",
    };

    public static string NombreTipo(TipoPunto t, bool plural = false) => t switch
    {
        TipoPunto.PuntoRuta => plural ? "Puntos de ruta" : "Punto de ruta",
        TipoPunto.Interes => plural ? "Puntos de interés" : "Punto de interés",
        TipoPunto.Vista => plural ? "Vistas" : "Vista",
        TipoPunto.Corazon => plural ? "Corazones" : "Corazón",
        TipoPunto.Desafio => plural ? "Puntos de héroe" : "Punto de héroe",
        TipoPunto.Destino => plural ? "Destinos" : "Destino",
        _ => plural ? "Puntos de dominio" : "Punto de dominio",
    };
}

/// <summary>Mapas y sus puntos, de la API oficial. La lista se guarda 7 días; cada mapa, 30 días (se pide al usarlo).</summary>
public static class Mapas
{
    private static readonly HttpClient Http = Api.HttpApi.Crear(60);
    private static string Carpeta => Directory.CreateDirectory(Path.Combine(Rutas.Datos, "mapas")).FullName;
    private static List<MapaInfo>? _lista;
    private static readonly Dictionary<int, List<Punto>> _puntos = new();

    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    /// <summary>Todos los mapas de mundo abierto con algo que explorar.</summary>
    public static async Task<List<MapaInfo>> Lista()
    {
        if (_lista is not null) return _lista;
        var f = Path.Combine(Carpeta, "lista-2.json");   // desde la 0.8.9 guarda todas las versiones de cada mapa
        if (File.Exists(f) && DateTime.Now - File.GetLastWriteTime(f) < TimeSpan.FromDays(7))
        {
            try { return Unicos(JsonSerializer.Deserialize<List<MapaInfo>>(await File.ReadAllTextAsync(f)) ?? new()); } catch { }
        }
        JsonDocument doc;
        try { doc = JsonDocument.Parse(await Http.GetStringAsync("maps?ids=all&lang=es")); }
        catch when (File.Exists(f))
        {
            // Sin conexión: la lista vieja sirve (los mapas casi nunca cambian); antes, pasada una semana, no había lista
            return Unicos(JsonSerializer.Deserialize<List<MapaInfo>>(await File.ReadAllTextAsync(f)) ?? new());
        }
        using var _doc = doc;
        var lista = new List<MapaInfo>();
        foreach (var m in doc.RootElement.EnumerateArray())
        {
            var tipo = m.GetProperty("type").GetString() ?? "";
            if (tipo != "Public" || !m.TryGetProperty("region_id", out var reg)) continue; // solo mundo abierto
            lista.Add(new MapaInfo(m.GetProperty("id").GetInt32(), m.GetProperty("name").GetString() ?? "",
                m.TryGetProperty("region_name", out var rn) ? rn.GetString() ?? "" : "",
                m.GetProperty("continent_id").GetInt32(), m.GetProperty("default_floor").GetInt32(), reg.GetInt32(),
                m.GetProperty("min_level").GetInt32(), m.GetProperty("max_level").GetInt32(), tipo));
        }
        Datos.ArchivoSeguro.Escribir(f, JsonSerializer.Serialize(lista));
        return Unicos(lista);
    }

    private static Dictionary<int, MapaInfo> _porId = new();

    /// <summary>
    /// El mismo mapa aparece varias veces en la API (versiones de historia): la lista enseña uno por nombre y región, pero se
    /// recuerda qué número corresponde a cuál. Antes, si el juego daba otro de esos números, el mapa «no existía»: no se ofrecía
    /// explorarlo, el panel decía «Viaja a X» estando en X y no se marcaba nada solo.
    /// </summary>
    private static List<MapaInfo> Unicos(List<MapaInfo> todos)
    {
        var unicos = todos.GroupBy(m => (m.Nombre, m.Region)).Select(g => g.OrderBy(m => m.Id).First()).ToList();
        var canon = unicos.ToDictionary(m => (m.Nombre, m.Region));
        _porId = todos.GroupBy(m => m.Id).ToDictionary(g => g.Key, g => canon[(g.First().Nombre, g.First().Region)]);
        return _lista = unicos.OrderBy(m => m.Continente).ThenBy(m => m.Region).ThenBy(m => m.NivelMin).ThenBy(m => m.Nombre).ToList();
    }

    /// <summary>La lista de mapas si ya se cargó (null si no: no espera).</summary>
    public static IReadOnlyList<MapaInfo>? EnMemoria => _lista;

    public static MapaInfo? Buscar(uint id) => _porId.GetValueOrDefault((int)id) ?? _lista?.FirstOrDefault(m => m.Id == id);

    /// <summary>¿Ese número de mapa (el que da el juego) es este mapa, en cualquiera de sus versiones?</summary>
    public static bool Es(uint id, int mapa) => id == mapa || Buscar(id)?.Id == mapa;

    /// <summary>Los puntos de un mapa si ya están en el PC (sin pedir nada a la API); si no, null.</summary>
    public static List<Punto>? PuntosEnCache(int id)
    {
        if (_puntos.TryGetValue(id, out var p)) return p;
        if (DatosMapas.Mapas.TryGetValue(id, out var incluido)) return _puntos[id] = incluido.Puntos;   // 3.3
        var f = Path.Combine(Carpeta, $"{id}.json");
        if (!File.Exists(f)) return null;
        try { return _puntos[id] = JsonSerializer.Deserialize<List<Punto>>(File.ReadAllText(f)) ?? new(); } catch { return null; }
    }

    /// <summary>
    /// El id estable de un desafío de héroe a partir del de la API («0-7» → 1 000 007). Empieza en un millón para no confundirse nunca
    /// con los de antes (su orden: 1, 2, 3…). Null si no tiene la forma esperada.
    /// </summary>
    public static int? IdDesafio(string? api)
    {
        var partes = (api ?? "").Split('-');
        return partes.Length == 2 && int.TryParse(partes[0], out var a) && int.TryParse(partes[1], out var b) && a is >= 0 and < 1000 && b is >= 0 and < 1000
            ? 1_000_000 + a * 1000 + b : null;
    }

    /// <summary>Los puntos de un mapa (se piden a la API la primera vez y se guardan).</summary>
    public static async Task<List<Punto>> Puntos(MapaInfo m)
    {
        if (_puntos.TryGetValue(m.Id, out var p)) return p;
        // 3.3: los que vienen con Alfa Wars (completos y sin conexión). La API, solo para mapas nuevos que aún no estén incluidos
        if (DatosMapas.Mapas.TryGetValue(m.Id, out var incluido)) return _puntos[m.Id] = incluido.Puntos;
        var f = Path.Combine(Carpeta, $"{m.Id}.json");
        if (File.Exists(f) && DateTime.Now - File.GetLastWriteTime(f) < TimeSpan.FromDays(30))
        {
            try { return _puntos[m.Id] = JsonSerializer.Deserialize<List<Punto>>(await File.ReadAllTextAsync(f)) ?? new(); } catch { }
        }
        var lista = new List<Punto>();
        try
        {
            using var doc = JsonDocument.Parse(await Http.GetStringAsync($"continents/{m.Continente}/floors/{m.Planta}/regions/{m.RegionId}/maps/{m.Id}?lang=es"));
            var r = doc.RootElement;
            static (float, float) Xy(JsonElement e) => ((float)e.GetProperty("coord")[0].GetDouble(), (float)e.GetProperty("coord")[1].GetDouble());
            foreach (var poi in r.GetProperty("points_of_interest").EnumerateObject().Select(x => x.Value))
            {
                var t = poi.GetProperty("type").GetString() switch { "waypoint" => TipoPunto.PuntoRuta, "landmark" => TipoPunto.Interes, "vista" => TipoPunto.Vista, _ => (TipoPunto?)null };
                if (t is null) continue;
                var (x, y) = Xy(poi);
                lista.Add(new Punto(t.Value, poi.GetProperty("id").GetInt32(), poi.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "", x, y, 0,
                    poi.TryGetProperty("chat_link", out var cl) ? cl.GetString() : null));
            }
            foreach (var t in r.GetProperty("tasks").EnumerateObject().Select(x => x.Value))
            {
                var (x, y) = Xy(t);
                lista.Add(new Punto(TipoPunto.Corazon, t.GetProperty("id").GetInt32(), t.GetProperty("objective").GetString() ?? "", x, y, t.GetProperty("level").GetInt32(),
                    t.TryGetProperty("chat_link", out var cl) ? cl.GetString() : null));
            }
            // 0.9.8: los desafíos de héroe por su id de la API («0-7»), no por su orden en la lista (si la API la reordenaba, tu
            // progreso pasaba a otro desafío). El progreso guardado por orden se pasa al id con el orden de ahora (el mismo que ves hoy).
            int i = 0;
            var deOrdenAId = new Dictionary<int, int>();
            foreach (var d in r.GetProperty("skill_challenges").EnumerateArray())
            {
                var (x, y) = Xy(d);
                int orden = ++i;
                int id = d.TryGetProperty("id", out var did) && IdDesafio(did.GetString()) is int estable ? estable : orden;
                if (id != orden) deOrdenAId[orden] = id;
                lista.Add(new Punto(TipoPunto.Desafio, id, "Desafío de héroe", x, y));
            }
            if (deOrdenAId.Count > 0 && Explorador.MigrarDesafios(Estado.Ajustes.Explorados, m.Id, deOrdenAId)) Estado.Ajustes.Guardar();
            if (r.TryGetProperty("mastery_points", out var mp))
                foreach (var d in mp.EnumerateArray())
                {
                    var (x, y) = Xy(d);
                    lista.Add(new Punto(TipoPunto.Maestria, d.GetProperty("id").GetInt32(), "Punto de maestría", x, y));
                }
            // Las vistas (y algún punto) vienen sin nombre: se numeran.
            foreach (var g in lista.Where(p => p.Nombre.Length == 0).GroupBy(p => p.Tipo).ToList())
            {
                int n = 0;
                foreach (var sinNombre in g.ToList())
                    lista[lista.IndexOf(sinNombre)] = sinNombre with { Nombre = $"{Punto.NombreTipo(sinNombre.Tipo)} {++n}" };
            }
            Datos.ArchivoSeguro.Escribir(f, JsonSerializer.Serialize(lista));
        }
        catch (Exception ex)
        {
            Registro.Escribir($"Mapa {m.Id}: {ex.Message}");
            // Sin conexión: los puntos guardados, aunque sean viejos; y si no hay, no se recuerda «vacío» para toda la sesión
            // (antes el mapa salía como «¡explorado!» y no se reintentaba hasta reiniciar)
            if (File.Exists(f)) try { return _puntos[m.Id] = JsonSerializer.Deserialize<List<Punto>>(await File.ReadAllTextAsync(f)) ?? new(); } catch { }
            return new();   // 0.9.13: no la leída a medias (salía una ruta cortada y «¡explorado!» con puntos sin hacer)
        }
        return _puntos[m.Id] = lista;
    }

    // ---------------- recorrido ----------------

    /// <summary>
    /// Ordena los puntos para recorrer el mapa sin dar vueltas: primero el vecino más cercano desde donde empiezas
    /// y luego 2-opt (quita los cruces del camino).
    /// </summary>
    public static List<Punto> Ordenar(IReadOnlyList<Punto> puntos, (float x, float y)? desde) => Ordenar(puntos, desde, null);

    /// <summary>4.1: viajar a un punto de ruta que ya tienes cuesta lo mismo que andar unos 200 m (la carga y el gasto de monedas).</summary>
    public const double MetrosPorViaje = 200;

    /// <summary>
    /// 4.1: con los puntos de ruta que ya tienes (viajes), ir de un punto a otro cuesta lo que se anda o, si sale mejor, viajar al
    /// punto de ruta más cercano al destino y andar desde allí. Así, en un mapa grande, no se cruza el mapa a pie para luego volver.
    /// Sin viajes, es el orden de siempre (en línea recta y a pie).
    /// </summary>
    public static List<Punto> Ordenar(IReadOnlyList<Punto> puntos, (float x, float y)? desde, IReadOnlyList<(float x, float y)>? viajes)
    {
        if (viajes is { Count: > 0 } && puntos.Count <= 300) return OrdenarConViajes(puntos, desde, viajes);   // (con más, tardaría: el de siempre)
        if (puntos.Count <= 1) return puntos.ToList();
        if (puntos.Count == 2 && desde is { } d2) return puntos.OrderBy(p => D2(d2.x, d2.y, p.X, p.Y)).ToList();
        if (puntos.Count == 2) return puntos.ToList();
        var pendientes = puntos.ToList();
        var inicio = desde ?? (pendientes.FirstOrDefault(p => p.Tipo == TipoPunto.PuntoRuta) is { } wp ? (wp.X, wp.Y) : (pendientes[0].X, pendientes[0].Y));
        var ruta = new List<Punto>();
        var (cx, cy) = inicio;
        while (pendientes.Count > 0)
        {
            var sig = pendientes.MinBy(p => D2(cx, cy, p.X, p.Y))!;
            ruta.Add(sig); pendientes.Remove(sig);
            (cx, cy) = (sig.X, sig.Y);
        }
        // 2-opt: si invertir un tramo acorta el camino, se invierte (pocas vueltas: es rápido y suficiente)
        for (int vuelta = 0, mejoras = 1; vuelta < 8 && mejoras > 0; vuelta++)
        {
            mejoras = 0;
            for (int i = 0; i < ruta.Count - 2; i++)
                for (int j = i + 2; j < ruta.Count - 1; j++)
                {
                    double antes = D(ruta[i], ruta[i + 1]) + D(ruta[j], ruta[j + 1]);
                    double despues = D(ruta[i], ruta[j]) + D(ruta[i + 1], ruta[j + 1]);
                    if (despues + 0.01 < antes) { ruta.Reverse(i + 1, j - i); mejoras++; }
                }
            for (int i = 0; i < ruta.Count - 2; i++)
                if (D(ruta[i], ruta[^1]) + 0.01 < D(ruta[i], ruta[i + 1])) { ruta.Reverse(i + 1, ruta.Count - i - 1); mejoras++; }
        }
        return ruta;
    }

    /// <summary>
    /// 4.1: como Ordenar, pero el paso de a a b cuesta lo menor entre andar y viajar (el coste de un viaje más andar desde el punto de
    /// ruta más cercano a b). Como ir y volver ya no cuestan lo mismo, el 2-opt mira el coste del camino entero en cada cambio.
    /// </summary>
    private static List<Punto> OrdenarConViajes(IReadOnlyList<Punto> puntos, (float x, float y)? desde, IReadOnlyList<(float x, float y)> viajes)
    {
        if (puntos.Count <= 1) return puntos.ToList();
        int n = puntos.Count;
        double viaje = MetrosPorViaje / Juego.EstadoJugador.MetrosPorUnidad;   // en unidades del mapa, como las distancias
        var porViaje = puntos.Select(p => viaje + viajes.Min(w => Math.Sqrt(D2(w.x, w.y, p.X, p.Y)))).ToArray();
        // El coste de cada paso, calculado una vez (c[a, b]: de a a b); ini[b]: desde donde estás
        var c = new double[n, n];
        for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) c[a, b] = Math.Min(Math.Sqrt(D2(puntos[a].X, puntos[a].Y, puntos[b].X, puntos[b].Y)), porViaje[b]);
        var ini = desde is { } d ? puntos.Select((p, b) => Math.Min(Math.Sqrt(D2(d.x, d.y, p.X, p.Y)), porViaje[b])).ToArray() : null;
        double Total(int[] r)
        {
            double s = ini?[r[0]] ?? 0;
            for (int k = 1; k < r.Length; k++) s += c[r[k - 1], r[k]];
            return s;
        }
        var quedan = Enumerable.Range(0, n).ToList();
        var ruta = new int[n];
        for (int k = 0; k < n; k++)
        {
            int sig = k == 0
                ? (ini is not null ? quedan.MinBy(b => ini[b]) : quedan.FirstOrDefault(b => puntos[b].Tipo == TipoPunto.PuntoRuta, quedan[0]))
                : quedan.MinBy(b => c[ruta[k - 1], b]);
            ruta[k] = sig; quedan.Remove(sig);
        }
        // 2-opt con el coste del camino entero (pocas vueltas)
        double mejor = Total(ruta);
        for (int vuelta = 0, mejoras = 1; vuelta < 4 && mejoras > 0; vuelta++)
        {
            mejoras = 0;
            for (int i = 0; i < n - 1; i++)
                for (int j = i + 1; j < n; j++)
                {
                    Array.Reverse(ruta, i, j - i + 1);
                    double t = Total(ruta);
                    if (t + 0.01 < mejor) { mejor = t; mejoras++; }
                    else Array.Reverse(ruta, i, j - i + 1);
                }
        }
        // El de siempre, si con los viajes contados sale más barato (el 2-opt se queda a veces en un orden peor)
        var indice = new Dictionary<Punto, int>(ReferenceEqualityComparer.Instance);
        for (int k = 0; k < n; k++) indice.TryAdd(puntos[k], k);
        var siempre = Ordenar(puntos, desde, null).Select(p => indice[p]).ToArray();
        return (Total(siempre) <= mejor ? siempre : ruta).Select(k => puntos[k]).ToList();
    }

    private static double D(Punto a, Punto b) => Math.Sqrt(D2(a.X, a.Y, b.X, b.Y));
    private static double D2(float ax, float ay, float bx, float by) => (ax - bx) * (ax - bx) + (ay - by) * (ay - by);

    /// <summary>Largo del recorrido en metros (para estimar el tiempo).</summary>
    public static double Metros(IReadOnlyList<Punto> ruta) =>
        Enumerable.Range(0, Math.Max(0, ruta.Count - 1)).Sum(i => D(ruta[i], ruta[i + 1])) * Juego.EstadoJugador.MetrosPorUnidad;

    /// <summary>Distancia (metros) y ángulo (grados, 0 = de frente, + = derecha) desde el jugador hasta un punto.</summary>
    public static (float metros, double angulo) Rumbo(Juego.EstadoJugador j, Punto p)
    {
        float dx = p.X - j.ContX, dy = p.Y - j.ContY;   // en el continente, y crece hacia el sur
        float metros = MathF.Sqrt(dx * dx + dy * dy) * Juego.EstadoJugador.MetrosPorUnidad;
        double ang = (Math.Atan2(dx, -dy) - Math.Atan2(j.MiraX, j.MiraZ)) * 180 / Math.PI;
        while (ang > 180) ang -= 360;
        while (ang < -180) ang += 360;
        return (metros, ang);
    }

    public static bool Cerca(Juego.EstadoJugador j, Punto p) =>
        D2(j.ContX, j.ContY, p.X, p.Y) <= p.Radio * p.Radio;
}
