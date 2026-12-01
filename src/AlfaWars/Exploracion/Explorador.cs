using AlfaWars.Guias;
using AlfaWars.Juego;

namespace AlfaWars.Exploracion;

/// <summary>La exploración en curso: qué mapa, en qué orden, qué falta. El progreso se guarda por personaje y mapa.</summary>
public static class Explorador
{
    private static Progreso A => Estado.Ajustes;

    public static MapaInfo? Mapa { get; private set; }
    public static List<Punto> Ruta { get; private set; } = new();
    private static readonly HashSet<string> _saltados = new();

    public static bool Activo => Mapa is not null;

    /// <summary>Personaje para el que se guarda el progreso (el del juego o el último que se vio).</summary>
    public static string Personaje
    {
        get
        {
            var p = Estado.Jugador?.Personaje;
            if (!string.IsNullOrEmpty(p)) { if (A.UltimoPersonaje != p) { A.UltimoPersonaje = p; A.Guardar(); } return p; }
            return string.IsNullOrEmpty(A.UltimoPersonaje) ? "(sin personaje)" : A.UltimoPersonaje;
        }
    }

    public static HashSet<string> Hechos(int mapa, string? personaje = null)
    {
        var k = $"{personaje ?? Personaje}|{mapa}";
        return A.Explorados.TryGetValue(k, out var h) ? h : A.Explorados[k] = new();
    }

    public static bool Incluido(TipoPunto t) => !A.TiposOcultos.Contains(t.ToString());

    /// <summary>
    /// 0.9.8: pasa los desafíos de héroe marcados por su orden («4:3») a su id estable («4:1000009») en todos tus personajes para ese
    /// mapa. Lo ya pasado no se toca. Devuelve si cambió algo.
    /// </summary>
    public static bool MigrarDesafios(Dictionary<string, HashSet<string>> explorados, int mapa, IReadOnlyDictionary<int, int> deOrdenAId)
    {
        bool cambio = false;
        var fin = $"|{mapa}";
        foreach (var (k, hechos) in explorados.Where(x => x.Key.EndsWith(fin, StringComparison.Ordinal)))
            foreach (var (orden, id) in deOrdenAId)
                if (hechos.Remove($"{(int)TipoPunto.Desafio}:{orden}")) { hechos.Add($"{(int)TipoPunto.Desafio}:{id}"); cambio = true; }
        return cambio;
    }

    // El panel pregunta esto 10 veces por segundo mientras exploras: los hechos se buscan una vez por pregunta, no una por punto
    // (antes se montaba el texto «personaje|mapa» y se buscaba para cada uno de los 100–200 puntos, miles de veces por segundo)
    // Lo que dejaste para el final vuelve cuando no queda nada más (antes no volvía nunca y el mapa salía como «¡explorado!» con puntos sin hacer)
    public static Punto? Actual { get { if (Mapa is not { } m) return null; var h = Hechos(m.Id); return Ruta.FirstOrDefault(p => !h.Contains(p.Clave) && !_saltados.Contains(p.Clave)) ?? Ruta.FirstOrDefault(p => !h.Contains(p.Clave)); } }
    public static Punto? Despues { get { if (Mapa is not { } m) return null; var h = Hechos(m.Id); return Ruta.Where(p => !h.Contains(p.Clave) && !_saltados.Contains(p.Clave)).Skip(1).FirstOrDefault(); } }

    public static (int hechos, int total) Cuenta(int mapa, IEnumerable<Punto> puntos)
    {
        // 1.1: solo mirar (antes creaba una entrada vacía por cada mapa: el panel lo pregunta en cada mapa que visitas)
        var h = A.Explorados.TryGetValue($"{Personaje}|{mapa}", out var ya) ? ya : new HashSet<string>();
        var ocultos = A.TiposOcultos;
        int hechos = 0, total = 0;
        foreach (var p in puntos)
        {
            if (ocultos.Count > 0 && ocultos.Contains(p.Tipo.ToString())) continue;
            if (p.Tipo == TipoPunto.Maestria) continue;   // el juego no los cuenta para completar el mapa
            total++;
            if (h.Contains(p.Clave)) hechos++;
        }
        return (hechos, total);
    }

    public static event Action? Cambio;

    /// <summary>Empieza (o sigue) la exploración de un mapa, ordenando desde donde estás si estás en él.</summary>
    /// <returns>true si empezó; false si no se pudieron leer sus puntos; null si mientras tanto se pidió otro mapa (o se paró).</returns>
    public static async Task<bool?> Iniciar(MapaInfo m)
    {
        // 0.9.13: cada petición lleva su número; si mientras se descargaban los puntos de A entraste en B (que ya estaba en el PC),
        // al llegar A no te devuelve a A (antes: estabas en B y el panel decía «Viaja a A»)
        int n = ++_peticion;
        var puntos = await Mapas.Puntos(m);
        if (n != _peticion) return null;
        if (puntos.Count == 0) return false;   // no se pudieron leer: mejor nada que un «¡explorado!» falso
        Mapa = m;
        A.ExplorandoMapa = m.Id; A.Guardar();
        _saltados.Clear();
        Recalcular(puntos);
        return true;
    }
    private static int _peticion;
    private static (float x, float y)? _ultimaPos;

    /// <summary>Vuelve a ordenar lo que falta desde tu posición actual.</summary>
    public static void Recalcular(IReadOnlyList<Punto>? puntos = null)
    {
        if (Mapa is null) return;
        var todos = puntos ?? _todos;
        var h = Hechos(Mapa.Id);
        var j = Estado.Jugador;
        (float, float)? desde = j is not null && Mapas.Es(j.MapaId, Mapa.Id) ? (j.ContX, j.ContY) : null;
        _ordenadoDesdeAqui = desde is not null;
        var pendientes = todos.Where(p => Incluido(p.Tipo) && !h.Contains(p.Clave)).ToList();
        Ruta = Mapas.Ordenar(pendientes, desde).Concat(todos.Where(p => Incluido(p.Tipo) && h.Contains(p.Clave))).ToList();
        // Ruta guarda también los hechos (al final) para poder deshacer
        _todos = todos.ToList();
        Cambio?.Invoke();
    }

    private static List<Punto> _todos = new();
    private static bool _ordenadoDesdeAqui;
    public static IReadOnlyList<Punto> Todos => _todos;

    public static void Terminar() { _peticion++; Mapa = null;   // 0.9.16: una descarga en marcha ya no vuelve a empezar la exploración que paraste
        Ruta = new(); A.ExplorandoMapa = null; A.Guardar(); Cambio?.Invoke(); }

    public static void Marcar(Punto p, bool hecho)
    {
        if (Mapa is null) return;
        var h = Hechos(Mapa.Id);
        if (hecho) h.Add(p.Clave); else h.Remove(p.Clave);
        A.Guardar();
        Cambio?.Invoke();
    }

    public static void MarcarEn(int mapa, Punto p, bool hecho)
    {
        var h = Hechos(mapa);
        if (hecho) h.Add(p.Clave); else h.Remove(p.Clave);
        A.Guardar();
        if (Mapa?.Id == mapa) Cambio?.Invoke();
    }

    public static void Saltar() { if (Actual is { } p) { _saltados.Add(p.Clave); Cambio?.Invoke(); } }
    public static void Hecho() { if (Actual is { } p) Marcar(p, true); }

    public static void Reiniciar(int mapa)
    {
        Hechos(mapa).Clear();
        A.Guardar();
        _saltados.Clear();
        if (Mapa?.Id == mapa) Recalcular(_todos);
    }

    /// <summary>
    /// Se llama con cada lectura del juego: marca los puntos que se descubren al llegar si estás encima.
    /// Devuelve los que se acaban de marcar (para avisar).
    /// </summary>
    public static List<Punto> Actualizar(EstadoJugador j)
    {
        var nuevos = new List<Punto>();
        if (Mapa is null) return nuevos;
        // 0.9.13: fuera del mapa, al volver se reordena desde donde aparezcas (antes seguía el orden de la primera vez)
        if (!Mapas.Es(j.MapaId, Mapa.Id)) { _ordenadoDesdeAqui = false; _ultimaPos = null; return nuevos; }
        // 0.9.13: un salto grande de una lectura a otra es un punto de ruta: se reordena desde ahí (antes la flecha seguía
        // apuntando al siguiente del orden viejo, a lo mejor a un kilómetro, con puntos sin hacer al lado)
        if (_ultimaPos is { } u && MathF.Sqrt((j.ContX - u.x) * (j.ContX - u.x) + (j.ContY - u.y) * (j.ContY - u.y)) > 150) _ordenadoDesdeAqui = false;
        _ultimaPos = (j.ContX, j.ContY);
        // La primera vez que estás en el mapa (al retomar o al elegirlo desde otro sitio), la ruta se ordena desde ti: antes
        // empezaba por el primer punto de ruta de la lista, que podía estar en la otra punta
        if (!_ordenadoDesdeAqui) Recalcular(_todos);
        var h = Hechos(Mapa.Id);
        foreach (var p in Ruta)
            // Antes las vistas se marcaban al pasar por debajo (las coordenadas del mapa no tienen altura): ahora con «Hecho»
            if (!h.Contains(p.Clave) && p.SeDescubreAlLlegar && Mapas.Cerca(j, p))
            {
                h.Add(p.Clave);
                nuevos.Add(p);
            }
        if (nuevos.Count > 0) { A.Guardar(); Cambio?.Invoke(); }
        return nuevos;
    }

    /// <summary>Al arrancar: retoma la exploración que dejaste a medias.</summary>
    public static async Task Retomar()
    {
        if (A.ExplorandoMapa is not int id) return;
        var lista = await Mapas.Lista();
        if (lista.FirstOrDefault(m => m.Id == id) is { } m) await Iniciar(m);
    }
}
