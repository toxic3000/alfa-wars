using AlfaWars.Guias;
using AlfaWars.Juego;

namespace AlfaWars.Exploracion;

/// <summary>3.3: qué ruta sigues: el mapa entero, solo un tipo de punto, una misión o un sitio suelto.</summary>
public enum TipoRuta { Todo, Heroe, Dominio, PuntosRuta, Vistas, Corazones, Mision, Destino }

/// <summary>La exploración en curso: qué mapa, en qué orden, qué falta. El progreso se guarda por personaje y mapa.</summary>
public static class Explorador
{
    private static Progreso A => Estado.Ajustes;

    public static MapaInfo? Mapa { get; private set; }
    public static List<Punto> Ruta { get; private set; } = new();
    private static readonly List<string> _saltados = new();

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

    // ---------------- 3.6: mapas que ya tienes al 100 % ----------------

    /// <summary>
    /// ¿Tienes ese mapa completo con ese personaje? Solo si lo dijiste tú («Ya lo tengo al 100 %»). 3.8: antes bastaba con los logros
    /// «Explorador», pero son de toda la cuenta y solo cuentan zonas: un personaje nuevo salía con todos los mapas al 100 %.
    /// </summary>
    public static bool Completo(int mapa) => Completo(mapa, Personaje);
    public static bool Completo(int mapa, string personaje)
    {
        if (A.MapasIncompletos.TryGetValue(personaje, out var no) && no.Contains(mapa)) return false;
        if (A.MapasCompletos.TryGetValue(personaje, out var si) && si.Contains(mapa)) return true;
        return false;
    }

    /// <summary>
    /// 3.8: tus logros dicen que alguien de tu cuenta exploró todas sus zonas y no has dicho nada de este personaje. Es una pista: no se
    /// propone ese mapa por su cuenta, pero sus puntos no se dan por hechos.
    /// </summary>
    public static bool Sugerido(int mapa) => Sugerido(mapa, Personaje);
    public static bool Sugerido(int mapa, string personaje) => Sugerido(mapa, personaje, Estado.Cuenta);
    internal static bool Sugerido(int mapa, string personaje, Api.DatosCuenta? cuenta) => !Completo(mapa, personaje)
        && !(A.MapasIncompletos.TryGetValue(personaje, out var no) && no.Contains(mapa)) && Exploradores.Completo(mapa, cuenta) == true;

    /// <summary>Por qué se da por completo (null si no lo está).</summary>
    public static string? PorQueCompleto(int mapa) => Completo(mapa) ? "lo marcaste tú" : null;

    /// <summary>¿Se da ese punto por hecho porque el mapa está completo? Lo que la API sabe (puntos de héroe) lo dice ella.</summary>
    private static bool PorMapa(Punto p) => CuentaParaMapa(p) && !Confirmado(p.Tipo);

    /// <summary>«Ya lo tengo al 100 %» (true) o «Aún me falta algo» (false), para el personaje de ahora.</summary>
    public static void MarcarCompleto(int mapa, bool completo)
    {
        var pj = Personaje;
        if (!A.MapasCompletos.TryGetValue(pj, out var si)) A.MapasCompletos[pj] = si = new();
        if (!A.MapasIncompletos.TryGetValue(pj, out var no)) A.MapasIncompletos[pj] = no = new();
        if (completo) { si.Add(mapa); no.Remove(mapa); }
        else { si.Remove(mapa); if (Exploradores.Completo(mapa, Estado.Cuenta) == true) no.Add(mapa); }
        A.Guardar();
        if (Mapa?.Id == mapa) Recalcular(Todos);
        Cambio?.Invoke();
    }

    /// <summary>Puntos que cuentan para completar el mapa (con el mapa completo, se dan por hechos).</summary>
    private static bool CuentaParaMapa(Punto p) => p.Tipo is not (TipoPunto.Destino or TipoPunto.Maestria);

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

    // ---------------- 3.3: rutas por tipo, misiones y destinos ----------------

    public static TipoRuta Modo { get; private set; } = TipoRuta.Todo;
    public static Mision? Mision { get; private set; }
    /// <summary>El nombre del destino suelto (un evento, por ejemplo) al que te lleva, si lo hay.</summary>
    public static string? NombreDestino { get; private set; }

    /// <summary>El tipo de punto que busca una ruta de un solo tipo (null: todos los que tengas elegidos).</summary>
    public static TipoPunto? TipoDe(TipoRuta m) => m switch
    {
        TipoRuta.Heroe => TipoPunto.Desafio, TipoRuta.Dominio => TipoPunto.Maestria, TipoRuta.PuntosRuta => TipoPunto.PuntoRuta,
        TipoRuta.Vistas => TipoPunto.Vista, TipoRuta.Corazones => TipoPunto.Corazon, TipoRuta.Mision or TipoRuta.Destino => TipoPunto.Destino, _ => null,
    };

    public static string NombreModo(TipoRuta m) => m switch
    {
        TipoRuta.Heroe => "Puntos de héroe", TipoRuta.Dominio => "Puntos de dominio", TipoRuta.PuntosRuta => "Puntos de ruta", TipoRuta.Vistas => "Vistas",
        TipoRuta.Corazones => "Corazones", TipoRuta.Mision => "Misión", TipoRuta.Destino => "Destino", _ => "Todo el mapa",
    };

    /// <summary>«Puntos de héroe · Valle de la Reina»: qué estás haciendo, en una línea.</summary>
    public static string Titulo => Modo switch
    {
        TipoRuta.Mision => Mision?.Nombre ?? "Misión",
        TipoRuta.Destino => NombreDestino ?? "Destino",
        _ => $"{NombreModo(Modo)} · {Mapa?.Nombre}",
    };

    private static bool EnRuta(TipoPunto t) => TipoDe(Modo) is { } solo ? t == solo : Incluido(t) && t is not (TipoPunto.Destino or TipoPunto.Maestria);
    /// <summary>¿Cuenta este tipo en la ruta de ahora? Con «Todo el mapa», los que tengas elegidos en Guías.</summary>
    internal static bool EnRuta(TipoRuta modo, TipoPunto t) => TipoDe(modo) is { } solo ? t == solo : Incluido(t) && t is not (TipoPunto.Destino or TipoPunto.Maestria);   // los de dominio no cuentan para el mapa: tienen su ruta

    // Lo que dice la API que ya tienes: puntos de héroe (por personaje) y de dominio (de la cuenta)
    private static (string personaje, HashSet<int> ids)? _heroe;
    private static HashSet<int>? _dominio;

    /// <summary>Lo que ya tienes según la API. Null = no se pudo leer (se queda lo de antes).</summary>
    public static void Confirmar(string personaje, HashSet<int>? heroe, HashSet<int>? dominio)
    {
        bool cambio = false;
        if (heroe is not null && !(_heroe is { } h && h.personaje == personaje && h.ids.SetEquals(heroe))) { _heroe = (personaje, heroe); cambio = true; }
        if (dominio is not null && !(_dominio is { } d && d.SetEquals(dominio))) { _dominio = dominio; cambio = true; }
        if (cambio) Cambio?.Invoke();
    }
    /// <summary>¿Se sabe por la API qué puntos de ese tipo tienes? (con qué personaje, si es de héroe)</summary>
    public static bool Confirmado(TipoPunto t) => t == TipoPunto.Maestria ? _dominio is not null : t == TipoPunto.Desafio && _heroe is { } h && h.personaje == Personaje;

    private static bool SegunApi(Punto p) => p.Tipo == TipoPunto.Desafio ? _heroe is { } h && h.ids.Contains(p.Id) && h.personaje == Personaje
        : p.Tipo == TipoPunto.Maestria && _dominio?.Contains(p.Id) == true;

    // Las paradas de una misión o un destino no se guardan: valen mientras dura la ruta
    private static readonly HashSet<string> _visitados = new();
    private static Dictionary<string, int> _mapaDeParada = new();

    private static HashSet<string>? Marcados(int mapa) => A.Explorados.TryGetValue($"{Personaje}|{mapa}", out var h) ? h : null;

    /// <summary>¿Está hecho ese punto? Porque lo marcaste (o llegaste) o porque lo dice la API.</summary>
    private static string ClaveDuda(int mapa, Punto p) => $"{Personaje}|{mapa}|{p.Clave}";
    /// <summary>3.5: lo diste por hecho al pasar por encima, pero nadie lo ha confirmado (ni tú ni la API).</summary>
    public static bool EsDuda(int mapa, Punto p) => !SegunApi(p) && A.SinConfirmar.Contains(ClaveDuda(mapa, p));

    public static bool EstaHecho(int mapa, Punto p) => p.Tipo == TipoPunto.Destino ? _visitados.Contains(p.Clave)
        : SegunApi(p) || Marcados(mapa)?.Contains(p.Clave) == true || PorMapa(p) && Completo(mapa);

    /// <summary>Lo que queda de la ruta, en orden; lo que dejaste para luego, al final.</summary>
    public static List<Punto> Pendientes()
    {
        if (Mapa is not { } m) return new();
        var h = Marcados(m.Id);   // una vez por pregunta, no una por punto: se pregunta 10 veces por segundo
        bool completo = Modo is not (TipoRuta.Mision or TipoRuta.Destino) && Completo(m.Id);   // 3.6
        var l = Ruta.Where(p => p.Tipo == TipoPunto.Destino ? !_visitados.Contains(p.Clave) : !(h?.Contains(p.Clave) == true || SegunApi(p) || completo && PorMapa(p))).ToList();
        return _saltados.Count == 0 ? l : l.Where(p => !_saltados.Contains(p.Clave)).Concat(l.Where(p => _saltados.Contains(p.Clave)).OrderBy(p => _saltados.IndexOf(p.Clave))).ToList();
    }

    // Lo que dejaste para el final vuelve cuando no queda nada más (antes no volvía nunca y el mapa salía como «¡explorado!» con puntos sin hacer)
    public static Punto? Actual => Pendientes().FirstOrDefault();
    public static Punto? Despues => Pendientes().Skip(1).FirstOrDefault();

    /// <summary>Cuánto llevas de la ruta de ahora (de ese tipo, o de las paradas de la misión).</summary>
    public static (int hechos, int total) CuentaRuta()
    {
        if (Mapa is not { } m) return (0, 0);
        return Modo == TipoRuta.Todo ? Cuenta(m.Id, _todos) : (Ruta.Count - Pendientes().Count, Ruta.Count);
    }

    /// <summary>Cuántos puntos de ese modo te quedan en un mapa, y de cuántos.</summary>
    public static (int quedan, int total) Quedan(int mapa, TipoRuta modo)
    {
        var l = (Mapas.PuntosEnCache(mapa) ?? new()).Where(p => EnRuta(modo, p.Tipo)).ToList();
        return (l.Count(p => !EstaHecho(mapa, p)), l.Count);
    }

    /// <summary>
    /// El siguiente mapa al que ir con esa ruta: el más cercano con puntos pendientes, en tu continente y para tu nivel (primero, los de
    /// tu misma región).
    /// </summary>
    public static (MapaInfo mapa, int quedan)? SiguienteMapa(TipoRuta modo, int desde, int nivel = 80)
    {
        if (Mapas.EnMemoria is not { } lista || TipoDe(modo) is TipoPunto.Destino) return null;
        // Desde una instancia, la Niebla o un sitio que no se conoce: se cuenta desde Linde de la Divinidad
        if (!DatosMapas.Mapas.TryGetValue(desde, out var aqui) || aqui.Continente != 1) aqui = DatosMapas.Mapas.GetValueOrDefault(18);
        var region = Mapas.Buscar((uint)desde)?.Region;
        (double x, double y) c0 = aqui is null ? (0, 0) : ((aqui.X0 + aqui.X1) / 2, (aqui.Y0 + aqui.Y1) / 2);
        // 3.8: ni mapas de expansiones que no tienes ni, explorando, los que tus logros dicen que ya exploraste
        var exp = Estado.Cuenta?.Expansiones;
        bool mirarLogros = modo != TipoRuta.Heroe && modo != TipoRuta.Dominio;
        return lista.Where(m => m.Id != desde && m.NivelMin <= nivel && DatosMapas.SePuedeVisitar(m.Id, m.Nombre) && Expansion.Tienes(Expansion.De(m), exp) && !(mirarLogros && Sugerido(m.Id)))
            .Select(m => (m, q: Quedan(m.Id, modo).quedan, d: DatosMapas.Mapas[m.Id])).Where(x => x.q > 0)
            .OrderByDescending(x => x.m.Region == region).ThenBy(x => Math.Pow((x.d.X0 + x.d.X1) / 2 - c0.x, 2) + Math.Pow((x.d.Y0 + x.d.Y1) / 2 - c0.y, 2))
            .Select(x => ((MapaInfo, int)?)(x.m, x.q)).FirstOrDefault();
    }

    /// <summary>
    /// Un punto de ruta por el que se llega antes: si el destino está lejos y hay uno que ahorra más de la mitad del camino. Con
    /// los que marcaste como descubiertos primero; si no has marcado ninguno en el mapa, cualquiera (tú sabes si lo tienes).
    /// </summary>
    public static Punto? Atajo(EstadoJugador j)
    {
        if (Mapa is not { } m || Actual is not { } p || !Mapas.Es(j.MapaId, m.Id)) return null;
        var (metros, _) = Mapas.Rumbo(j, p);
        if (metros < 400) return null;
        var wps = (Mapas.PuntosEnCache(m.Id) ?? new()).Where(x => x.Tipo == TipoPunto.PuntoRuta && x.Chat is not null && x.Clave != p.Clave).ToList();
        var h = Marcados(m.Id);
        if (h is not null && wps.Where(w => h.Contains(w.Clave)).ToList() is { Count: > 0 } mios) wps = mios;
        else if (Modo is TipoRuta.Todo or TipoRuta.PuntosRuta) return null;   // explorando, los puntos de ruta son justo lo que aún no tienes
        var w = wps.MinBy(w => Dist(w, p));
        return w is not null && Dist(w, p) * EstadoJugador.MetrosPorUnidad < metros * 0.5 ? w : null;
        static double Dist(Punto a, Punto b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    }

    /// <summary>Empieza una misión de la historia: te lleva hasta donde empieza (lo demás lo dice la estrella verde del juego). False si no se sabe dónde es.</summary>
    public static bool IniciarMision(Mision q)
    {
        if (Comienzo(q) is not { } c) return false;
        // 4.0: por todos sus sitios (antes, solo el primero). La wiki no da el orden: tras el comienzo, el más cercano de ese mapa
        // y, al acabar un mapa, el siguiente mapa en el orden de la wiki. Cada sitio se marca al llegar (o con «Hecho»).
        var paradas = OrdenParadas(q.Paradas.Where(x => Mapas.Buscar((uint)x.Mapa) is not null).ToList(), c);
        IniciarParadas(TipoRuta.Mision, paradas.Select((x, i) => (Mapas.Buscar((uint)x.Mapa)!.Id, x.SoloMapa, x.X, x.Y, x.Nombre, (string?)null, q.Id * 100 + i)).ToList(), q, null);
        return true;
    }

    /// <summary>4.0: el comienzo y luego, mapa a mapa (en el orden de la wiki), del sitio más cercano al siguiente. Sin repetir.</summary>
    internal static List<Parada> OrdenParadas(IReadOnlyList<Parada> todas, Parada inicio)
    {
        var quedan = todas.Where(x => !ReferenceEquals(x, inicio) && !(x.Mapa == inicio.Mapa && x.X == inicio.X && x.Y == inicio.Y)).ToList();
        var r = new List<Parada> { inicio };
        while (quedan.Count > 0)
        {
            var antes = r[^1];
            var mismo = quedan.Where(x => x.Mapa == antes.Mapa).ToList();
            // En el mismo mapa, el más cercano (los de «solo el mapa», al final); si no queda ninguno, el primero de otro mapa
            var sig = mismo.Count == 0 ? quedan[0]
                : mismo.Where(x => !x.SoloMapa).MinBy(x => antes.SoloMapa ? 0 : Viaje.Distancia(antes.X, antes.Y, x.X, x.Y)) ?? mismo[0];
            r.Add(sig); quedan.Remove(sig);
        }
        // Un mapa sin sitio exacto («llega a este mapa») no hace falta si ya hay otra parada exacta en ese mapa
        return r.Where((x, i) => !x.SoloMapa || i == 0 || !r.Any(y => y.Mapa == x.Mapa && !y.SoloMapa)).ToList();
    }

    /// <summary>3.9: una ruta tuya (de una partida grabada), parada a parada.</summary>
    public static bool IniciarMia(RutaMia r, string? nombre = null)
    {
        var l = r.Paradas.Where(p => Mapas.Buscar((uint)p.Mapa) is not null).ToList();
        if (l.Count == 0) return false;
        _cita = null; EventoDestino = null; AlturaDestino = null;
        IniciarParadas(TipoRuta.Destino, l.Select((p, i) => (p.Mapa, false, p.X, p.Y, i == l.Count - 1 ? "Final de tu ruta" : $"Parada {i + 1} de {l.Count}", (string?)null, i + 1)).ToList(), null, nombre ?? r.Nombre);
        for (int i = 0; i < l.Count; i++) if (!string.IsNullOrEmpty(l[i].Nota)) _notas[Ruta[i].Clave] = l[i].Nota!;   // 4.1
        return true;
    }

    /// <summary>4.1: las notas de las paradas de una ruta tuya («salta desde la roca»).</summary>
    private static readonly Dictionary<string, string> _notas = new();
    /// <summary>4.1: la nota de esa parada, si la ruta que sigues la tiene.</summary>
    public static string? NotaDe(Punto p) => p.Tipo == TipoPunto.Destino ? _notas.GetValueOrDefault(p.Clave) : null;

    /// <summary>Dónde empieza una misión: el primer sitio exacto de su primer mapa.</summary>
    public static Parada? Comienzo(Mision q)
    {
        var l = q.Paradas.Where(x => Mapas.Buscar((uint)x.Mapa) is not null).ToList();
        return l.FirstOrDefault(x => x.Mapa == l[0].Mapa && !x.SoloMapa) ?? l.FirstOrDefault();
    }

    /// <summary>Te lleva a un sitio suelto: el punto de ruta de un evento, por ejemplo.</summary>
    /// <param name="evento">3.8: «grupo|evento», para poder fijar su sitio estando allí.</param>
    public static bool IniciarDestino(string nombre, int mapa, Punto p, DateTime? empiezaUtc = null, DateTime? acabaUtc = null, string? evento = null)
    {
        if (Mapas.Buscar((uint)mapa) is not { } m) return false;
        _cita = empiezaUtc is { } i && acabaUtc is { } f ? (i, f) : null;
        EventoDestino = evento; AlturaDestino = p.Altura;
        IniciarParadas(TipoRuta.Destino, new() { (m.Id, false, p.X, p.Y, nombre, p.Chat, 1) }, null, nombre);
        return true;
    }

    /// <summary>3.8: el evento al que te lleva («grupo|evento») y la altura de su sitio. Con altura, el sitio es el exacto; sin ella, es su punto de ruta.</summary>
    public static string? EventoDestino { get; private set; }
    public static float? AlturaDestino { get; private set; }
    public static bool SitioExacto => AlturaDestino is not null;

    private static readonly HashSet<string> _soloMapa = new();

    // 3.4: si el destino es un evento, cuándo empieza y cuándo acaba (solo vale mientras la ruta es ese destino)
    private static (DateTime empieza, DateTime acaba)? _cita;
    public static (DateTime empieza, DateTime acaba)? Cita => Mapa is not null && Modo == TipoRuta.Destino ? _cita : null;

    private static void IniciarParadas(TipoRuta modo, List<(int mapa, bool soloMapa, float x, float y, string nombre, string? chat, int id)> paradas, Mision? q, string? nombre)
    {
        _peticion++;
        Modo = modo; Mision = q; NombreDestino = nombre;
        _visitados.Clear(); _saltados.Clear(); _soloMapa.Clear(); _notas.Clear(); _mapaDeParada = new(); _cerca = null;
        Ruta = paradas.Select(x => new Punto(TipoPunto.Destino, x.id, x.nombre, x.x, x.y, 0, x.chat) { Altura = modo == TipoRuta.Destino ? AlturaDestino : null }).ToList();
        for (int i = 0; i < paradas.Count; i++)
        {
            _mapaDeParada[Ruta[i].Clave] = paradas[i].mapa;
            if (paradas[i].soloMapa) _soloMapa.Add(Ruta[i].Clave);
        }
        _todos = Ruta.ToList();
        Mapa = Mapas.Buscar((uint)paradas[0].mapa);
        A.RutaModo = modo.ToString(); A.RutaMision = q?.Id; A.ExplorandoMapa = null; A.Guardar();
        Cambio?.Invoke();
    }

    /// <summary>
    /// 4.0: la parada de más adelante a la que acabas de llegar (índice en las pendientes), si está como mucho a 8 paradas y a
    /// 600 m de camino de la que tocaba. Así un atajo no te hace volver, pero en una vuelta que acaba donde empieza, el final no
    /// se da por hecho al salir.
    /// </summary>
    /// <summary>
    /// 4.1: cuánto camino puede saltarse un atajo: lo que recorres en unos 40 segundos a tu velocidad con la montura que llevas
    /// (a pie se queda en 600 m, como en la 4.0; con grifo o skyscale llega hasta 2 km).
    /// </summary>
    internal static double MaxSalto(IReadOnlyDictionary<string, Datos.Medida>? tiempos, byte montura) =>
        Math.Clamp(Llegar.Velocidad(tiempos, montura).metrosMinuto * 40 / 60, 600, 2000);

    internal static int? SaltoHasta(IReadOnlyList<Punto> pendientes, Func<Punto, bool> enEsteMapa, Func<Punto, bool> estasAhi, double maxMetros = 600)
    {
        double camino = 0;
        for (int i = 1; i < pendientes.Count && i <= 8; i++)
        {
            if (!enEsteMapa(pendientes[i]) || !enEsteMapa(pendientes[i - 1])) return null;
            camino += Viaje.Distancia(pendientes[i - 1].X, pendientes[i - 1].Y, pendientes[i].X, pendientes[i].Y);
            if (camino > maxMetros) return null;
            if (estasAhi(pendientes[i])) return i;
        }
        return null;
    }

    /// <summary>Lo que queda de la ruta en el mapa donde estás (una misión puede tener paradas en otros mapas), con un sitio exacto.</summary>
    public static IEnumerable<Punto> PendientesAqui(EstadoJugador j) =>
        Pendientes().TakeWhile(p => !_mapaDeParada.TryGetValue(p.Clave, out var id) || p.Tipo != TipoPunto.Destino || Mapas.Es(j.MapaId, id)).Where(p => !SoloMapa(p));

    /// <summary>La parada de ahora es «llega a este mapa» (no se sabe el sitio exacto).</summary>
    public static bool SoloMapa(Punto p) => _soloMapa.Contains(p.Clave);

    /// <summary>Al pasar de parada, el mapa es el de la siguiente.</summary>
    private static void MapaDeLaParada()
    {
        if (Actual is { } p && _mapaDeParada.TryGetValue(p.Clave, out var id) && Mapa?.Id != id) Mapa = Mapas.Buscar((uint)id) ?? Mapa;
    }

    public static (int hechos, int total) Cuenta(int mapa, IEnumerable<Punto> puntos)
    {
        // 1.1: solo mirar (antes creaba una entrada vacía por cada mapa: el panel lo pregunta en cada mapa que visitas)
        var h = A.Explorados.TryGetValue($"{Personaje}|{mapa}", out var ya) ? ya : new HashSet<string>();
        var ocultos = A.TiposOcultos;
        bool completo = Completo(mapa);   // 3.6
        int hechos = 0, total = 0;
        foreach (var p in puntos)
        {
            if (ocultos.Count > 0 && ocultos.Contains(p.Tipo.ToString())) continue;
            if (p.Tipo is TipoPunto.Maestria or TipoPunto.Destino) continue;   // el juego no los cuenta para completar el mapa
            total++;
            if (completo && PorMapa(p) || h.Contains(p.Clave) || SegunApi(p)) hechos++;
        }
        return (hechos, total);
    }

    public static event Action? Cambio;
    /// <summary>3.8: estuviste un rato en un punto de los que hay que hacer y te vas: seguramente lo hiciste (para medir cuánto tardas).</summary>
    public static event Action<Punto>? PuntoPasado;

    /// <summary>Empieza (o sigue) la exploración de un mapa, ordenando desde donde estás si estás en él.</summary>
    /// <returns>true si empezó; false si no se pudieron leer sus puntos; null si mientras tanto se pidió otro mapa (o se paró).</returns>
    public static async Task<bool?> Iniciar(MapaInfo m, TipoRuta modo = TipoRuta.Todo)
    {
        // 0.9.13: cada petición lleva su número; si mientras se descargaban los puntos de A entraste en B (que ya estaba en el PC),
        // al llegar A no te devuelve a A (antes: estabas en B y el panel decía «Viaja a A»)
        int n = ++_peticion;
        var puntos = await Mapas.Puntos(m);
        if (n != _peticion) return null;
        if (puntos.Count == 0) return false;   // no se pudieron leer: mejor nada que un «¡explorado!» falso
        Mapa = m; Modo = modo; Mision = null; NombreDestino = null;
        A.ExplorandoMapa = m.Id; A.RutaModo = modo.ToString(); A.RutaMision = null; A.Guardar();
        _saltados.Clear(); _cerca = null;
        Recalcular(puntos);
        return true;
    }
    private static int _peticion;
    private static (float x, float y)? _ultimaPos;

    /// <summary>Vuelve a ordenar lo que falta desde tu posición actual.</summary>
    public static void Recalcular(IReadOnlyList<Punto>? puntos = null)
    {
        if (Mapa is null) return;
        if (TipoDe(Modo) is TipoPunto.Destino) { _ordenadoDesdeAqui = true; Cambio?.Invoke(); return; }   // las paradas de una misión van en su orden
        var todos = puntos ?? _todos;
        var j = Estado.Jugador;
        (float, float)? desde = j is not null && Mapas.Es(j.MapaId, Mapa.Id) ? (j.ContX, j.ContY) : null;
        _ordenadoDesdeAqui = desde is not null;
        var pendientes = todos.Where(p => EnRuta(p.Tipo) && !EstaHecho(Mapa.Id, p)).ToList();
        // 4.1: con los puntos de ruta de este mapa que ya tienes, por si viajar ahorra camino
        var viajes = todos.Where(p => p.Tipo == TipoPunto.PuntoRuta && EstaHecho(Mapa.Id, p)).Select(p => (p.X, p.Y)).ToList();
        Ruta = Mapas.Ordenar(pendientes, desde, viajes).Concat(todos.Where(p => EnRuta(p.Tipo) && EstaHecho(Mapa.Id, p))).ToList();
        // Ruta guarda también los hechos (al final) para poder deshacer
        _todos = todos.ToList();
        Cambio?.Invoke();
    }

    private static List<Punto> _todos = new();
    private static bool _ordenadoDesdeAqui;
    public static IReadOnlyList<Punto> Todos => _todos;

    public static void Terminar() { _peticion++; Mapa = null;   // 0.9.16: una descarga en marcha ya no vuelve a empezar la exploración que paraste
        Ruta = new(); Modo = TipoRuta.Todo; Mision = null; NombreDestino = null; _visitados.Clear(); _notas.Clear(); A.ExplorandoMapa = null; A.RutaMision = null; A.RutaModo = "Todo"; A.Guardar(); Cambio?.Invoke(); }

    public static void Marcar(Punto p, bool hecho)
    {
        if (Mapa is null) return;
        if (p.Tipo == TipoPunto.Destino)
        {
            if (hecho) _visitados.Add(p.Clave); else _visitados.Remove(p.Clave);
            MapaDeLaParada();
            if (hecho && Actual is null) { A.RutaMision = null; A.RutaModo = "Todo"; A.Guardar(); }   // ya llegaste: al volver a abrir no te lleva otra vez
            Cambio?.Invoke();
            return;
        }
        var h = Hechos(Mapa.Id);
        if (hecho) h.Add(p.Clave); else h.Remove(p.Clave);
        A.SinConfirmar.Remove(ClaveDuda(Mapa.Id, p));   // lo dijiste tú
        A.Guardar();
        Cambio?.Invoke();
    }

    public static void MarcarEn(int mapa, Punto p, bool hecho)
    {
        var h = Hechos(mapa);
        if (hecho) h.Add(p.Clave); else h.Remove(p.Clave);
        A.SinConfirmar.Remove(ClaveDuda(mapa, p));
        A.Guardar();
        if (Mapa?.Id == mapa) Cambio?.Invoke();
    }

    public static void Saltar() { if (Actual is { } p) { _saltados.Remove(p.Clave); _saltados.Add(p.Clave); MapaDeLaParada(); Cambio?.Invoke(); } }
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
        if (TipoDe(Modo) is TipoPunto.Destino)
        {
            if (Actual is { } parada && (SoloMapa(parada) || Mapas.Cerca(j, parada) || (Cita is not null && Mapas.Rumbo(j, parada).metros < 45))   /* un jefe ocupa mucho sitio */) { nuevos.Add(parada); Marcar(parada, true); }
            // 4.0: si atajas y llegas a una parada de más adelante (cerca, no la vuelta entera), las de antes se dan por pasadas.
            // Antes la flecha te mandaba de vuelta a la que te saltaste.
            else if (Cita is null && SaltoHasta(Pendientes(), p => !_mapaDeParada.TryGetValue(p.Clave, out var id) || Mapas.Es(j.MapaId, id), p => !SoloMapa(p) && Mapas.Cerca(j, p), MaxSalto(A.Tiempos, j.Montura)) is int k)
                foreach (var p in Pendientes().Take(k + 1).ToList()) { Marcar(p, true); nuevos.Add(p); }
            return nuevos;
        }
        if (PasarDeLargo(j) is { } pasado) nuevos.Add(pasado);
        int avisados = nuevos.Count;
        var h = Hechos(Mapa.Id);
        // 3.8: la altura de lo que tienes debajo de los pies, para la próxima vez
        if (_cerca is { } en && en.desde == DateTime.MinValue && Actual is { } aqui && aqui.Clave == en.clave && Mapas.Cerca(j, aqui)) Alturas.Anotar(Mapa.Id, aqui, j.Y, j.Montura);
        foreach (var p in Ruta)
            // Antes las vistas se marcaban al pasar por debajo (las coordenadas del mapa no tienen altura): ahora con «Hecho»
            if (!h.Contains(p.Clave) && p.SeDescubreAlLlegar && Mapas.Cerca(j, p))
            {
                h.Add(p.Clave);
                nuevos.Add(p);
                Alturas.Anotar(Mapa.Id, p, j.Y, j.Montura);
            }
        if (nuevos.Count > avisados) { A.Guardar(); Cambio?.Invoke(); }
        return nuevos;
    }

    // 3.3: los puntos que hay que hacer (héroe, dominio, vistas) no se pueden dar por hechos al llegar. Si estuviste un rato encima y te
    // vas, seguramente lo hiciste: se pasa al siguiente sin pulsar nada. Si la API sabe cuáles tienes, decide ella (el punto vuelve a salir
    // al final si no te lo dio); si no, se marca hecho (se puede desmarcar en Guías).
    private static (string clave, DateTime desde)? _cerca;
    internal static Func<DateTime> Reloj = () => DateTime.UtcNow;

    /// <returns>El punto que se acaba de dar por hecho (para avisar), si lo hay.</returns>
    private static Punto? PasarDeLargo(EstadoJugador j)
    {
        if (Actual is not { Tipo: TipoPunto.Desafio or TipoPunto.Maestria or TipoPunto.Vista or TipoPunto.Corazon } p || _saltados.Contains(p.Clave)) { _cerca = null; return null; }
        var metros = Mapas.Rumbo(j, p).metros;
        // Un corazón es una zona entera y lleva su rato
        var (cerca, lejos, rato) = p.Tipo switch { TipoPunto.Corazon => (70, 120, 40), TipoPunto.Vista => (8, 35, 4), _ => (12, 35, 5) };
        bool estuviste = _cerca is { } c && c.clave == p.Clave && c.desde == DateTime.MinValue;
        if (metros <= cerca)
        {
            if (_cerca?.clave != p.Clave) _cerca = (p.Clave, Reloj());
            else if (!estuviste && Reloj() - _cerca!.Value.desde >= TimeSpan.FromSeconds(rato)) _cerca = (p.Clave, DateTime.MinValue);
        }
        else if (metros > lejos)
        {
            _cerca = null;
            if (!estuviste) return null;   // pasaste de largo en la montura
            PuntoPasado?.Invoke(p);
            // Un corazón puede quedar a medias, y lo que sabe la API lo dice ella: vuelve a salir al final
            if (p.Tipo == TipoPunto.Corazon || Confirmado(p.Tipo)) { Saltar(); return null; }
            Marcar(p, true);
            A.SinConfirmar.Add(ClaveDuda(Mapa!.Id, p)); A.Guardar();   // 3.5: «¿hecho?» hasta que lo confirmes tú o la API
            return p;
        }
        return null;
    }

    /// <summary>Al arrancar: retoma la exploración que dejaste a medias.</summary>
    public static async Task Retomar()
    {
        if (A.RutaMision is int mision && DatosMapas.Misiones.FirstOrDefault(q => q.Id == mision) is { } q) { await Mapas.Lista(); IniciarMision(q); return; }
        if (A.ExplorandoMapa is not int id) return;
        var lista = await Mapas.Lista();
        if (lista.FirstOrDefault(m => m.Id == id) is { } m) await Iniciar(m, Enum.TryParse<TipoRuta>(A.RutaModo, out var modo) && TipoDe(modo) is not TipoPunto.Destino ? modo : TipoRuta.Todo);
    }
}
