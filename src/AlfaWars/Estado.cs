using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Guias;
using AlfaWars.Objetivos;

namespace AlfaWars;

/// <summary>Estado compartido entre el panel flotante y la ventana principal.</summary>
public static class Estado
{
    public static Progreso Ajustes { get; } = Progreso.Cargar();
    public static Catalogo? Catalogo { get; set; }
    /// <summary>3.1: la carga de la enciclopedia guardada al arrancar (la espera «Preparando Alfa Wars»).</summary>
    public static Task? CargaCatalogo { get; set; }
    public static DatosCuenta? Cuenta { get; set; }
    /// <summary>Último error al leer la API (null si la última lectura fue bien).</summary>
    public static string? ErrorApi { get; set; }
    /// <summary>Último estado leído del juego (null si no está abierto).</summary>
    public static Juego.EstadoJugador? Jugador { get; set; }

    /// <summary>Se dispara cuando cambian la cuenta, el catálogo o los objetivos.</summary>
    public static event Action? Cambio;
    public static void Avisar() { _rutas.Clear(); Cambio?.Invoke(); }

    private static bool _avisoPendiente;

    /// <summary>
    /// Para lo que llega en segundo plano (precios, vendedores, la cuenta): los avisos seguidos se juntan en uno. Antes, al leer
    /// la cuenta, llegaban hasta 6 avisos en unos segundos y cada uno repintaba la ventana y recalculaba las rutas.
    /// </summary>
    public static void AvisarLuego()
    {
        // 1.6: desde otro hilo, al de la ventana: las rutas se calculan allí y vaciarlas a la vez podía romper el cálculo a medias
        if (System.Windows.Application.Current?.Dispatcher is { } d0 && !d0.CheckAccess()) { d0.BeginInvoke(AvisarLuego); return; }
        _rutas.Clear();
        if (System.Windows.Application.Current?.Dispatcher is not { } d) { Cambio?.Invoke(); return; }
        if (_avisoPendiente) return;
        _avisoPendiente = true;
        d.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, () => { _avisoPendiente = false; Avisar(); });
    }

    /// <summary>
    /// Solo cambió el aspecto del panel del juego (tamaño, ancho, opacidad): el panel se recoloca sin recalcular rutas ni repintar
    /// la ventana. Antes cada paso de un deslizador recalculaba todas las rutas y congelaba la ventana al arrastrar.
    /// </summary>
    public static event Action? PanelCambiado;
    public static void AvisarPanel() => PanelCambiado?.Invoke();

    /// <summary>La ventana principal pide al panel que use una guía.</summary>
    public static event Action<Guia>? GuiaElegida;
    public static void ElegirGuia(Guia g) => GuiaElegida?.Invoke(g);

    /// <summary>Pide al panel que vuelva a leer la API ahora.</summary>
    public static event Func<Task>? PedirActualizar;
    /// <summary>Actualizar a mano: se pide todo de nuevo, también lo que se reutiliza durante 5 minutos.</summary>
    public static Task Actualizar() { Api.ClienteGw2.OlvidarGuardadas(); return PedirActualizar?.Invoke() ?? Task.CompletedTask; }

    // ---------------- precios del Bazar ----------------

    /// <summary>Precio de venta más barato en el Bazar (cobre) de cada objeto consultado.</summary>
    public static System.Collections.Concurrent.ConcurrentDictionary<int, int> Precios { get; } = new();   // se escribe desde varios hilos
    private static readonly HashSet<int> _preciosPedidos = new();
    private static DateTime _preciosFecha = DateTime.MinValue;

    /// <summary>Pide al Bazar los precios que todavía no se conocen; devuelve true si llegaron nuevos.</summary>
    public static async Task<bool> PedirPrecios(IEnumerable<int> ids)
    {
        if (DateTime.UtcNow - _preciosFecha > TimeSpan.FromMinutes(15)) { _preciosPedidos.Clear(); _preciosFecha = DateTime.UtcNow; }
        var nuevos = ids.Where(i => i > 0 && _preciosPedidos.Add(i)).ToList();
        if (nuevos.Count == 0) return false;
        // El cliente del Bazar: si la API falla, no se apunta «no se vende» (0) — se vuelve a pedir la próxima vez
        var r = await Comercio.Bazar.Precios(nuevos);
        foreach (var i in nuevos)
            if (r.TryGetValue(i, out var p)) Precios[i] = p.Venta;   // 0 = no se vende
            else _preciosPedidos.Remove(i);
        return true;
    }

    // ---------------- rutas ----------------

    private static readonly Dictionary<int, NodoRuta> _rutas = new();
    private static readonly HashSet<int> _faltanPrecios = new();

    public static ModoRuta Modo(int objetivo) =>
        Enum.TryParse<ModoRuta>(Ajustes.Modos.GetValueOrDefault(objetivo) ?? Ajustes.ModoPorDefecto, out var m) ? m : ModoRuta.Barato;

    /// <summary>Oro que costaría el objetivo con cada modo (para compararlos).</summary>
    public static Dictionary<ModoRuta, long> CompararModos(int id)
    {
        var r = new Dictionary<ModoRuta, long>();
        if (Catalogo is null) return r;
        // Con el inventario compartido, lo que ya usan los objetivos de más prioridad no cuenta como libre (antes la comparación
        // contaba con todo tu inventario y daba menos oro que la ruta que se enseña)
        Dictionary<int, int>? reserva = null;
        if (Ajustes.CompartirInventario && Ajustes.Objetivos.Contains(id))
        {
            reserva = Cuenta is null ? new() : Cuenta.Usables();
            foreach (var o in Ajustes.Objetivos.TakeWhile(o => o != id).Where(o => !Ajustes.Conseguidos.Contains(o)))
            {
                var g0 = new GeneradorRuta(Catalogo, Cuenta, Manuales(o), Precios, Modo(o), reserva);
                _ = o < 0 ? g0.GenerarLogro(-o) : g0.Generar(o, Ajustes.Cantidad(o));
            }
        }
        foreach (var m in Enum.GetValues<ModoRuta>())
        {
            var g = new GeneradorRuta(Catalogo, Cuenta, Manuales(id), Precios, m, reserva is null ? null : new Dictionary<int, int>(reserva));
            r[m] = GeneradorRuta.OroRestante(id < 0 ? g.GenerarLogro(-id) : g.Generar(id, Ajustes.Cantidad(id)));
        }
        return r;
    }

    /// <summary>Marca como conseguidos los objetivos terminados; devuelve sus nombres para avisar.</summary>
    /// <summary>
    /// Empieza a seguir un objetivo. Si ya lo tienes, se apunta como conseguido sin avisar: antes, al seguir algo que ya tenías,
    /// salía «¡Conseguiste…!» con sonido, como si lo acabaras de lograr.
    /// </summary>
    public static void Seguir(int id)
    {
        if (Ajustes.Objetivos.Contains(id)) return;
        Ajustes.Objetivos.Add(id);
        Ajustes.Añadidos[id] = DateTime.Now;
        Ajustes.Conseguidos.Remove(id);   // de una vez anterior que lo seguiste: ahora empieza de nuevo
        _rutas.Clear();
        if (Cuenta is null) _sinComprobar.Add(id);   // 0.9.12: sin tu cuenta no se sabe si ya está hecho: se mira al leerla, sin celebrarlo
        else if (Ruta(id) is { Hecho: true }) Ajustes.Conseguidos.Add(id);
    }

    /// <summary>
    /// 0.9.12: los conseguidos que el panel aún no ha avisado. Antes, con la ventana abierta, ella los veía primero (solo en su barra de
    /// abajo) y en el juego no salía ni sonaba nada.
    /// </summary>
    private static readonly List<string> _paraElPanel = new();
    public static List<string> ParaElPanel() { var r = _paraElPanel.ToList(); _paraElPanel.Clear(); return r; }

    /// <summary>
    /// 0.9.12: objetivos que aún no se han visto con datos de tu cuenta (seguidos sin cuenta leída, o tras cambiar de clave). La primera
    /// vez que se ven, si ya estaban hechos se apuntan sin celebrarlo: antes salía «¡Conseguiste…!» por logros de hace años.
    /// </summary>
    private static readonly HashSet<int> _sinComprobar = new();
    public static void ComprobarDeNuevo() { foreach (var o in Ajustes.Objetivos) _sinComprobar.Add(o); }

    public static List<string> RevisarConseguidos()
    {
        var nuevos = new List<string>();
        if (Cuenta is null) return nuevos;
        foreach (var o in Ajustes.Objetivos.ToList())
            // 0.9.16: solo con una lectura completa y la ruta hecha (antes, una lectura a medias tras cambiar de clave lo gastaba y luego
            // celebraba un logro de hace años)
            if (_sinComprobar.Contains(o) && (Cuenta.Errores.Count == 0 || Cuenta.Completada) && Ruta(o) is { } r0 && _sinComprobar.Remove(o))
            { if (r0.Hecho && !Ajustes.Conseguidos.Contains(o)) { Ajustes.Conseguidos.Add(o); Ajustes.Guardar(); } continue; }
            else if (_sinComprobar.Contains(o)) continue;
            else if (Ruta(o) is { Hecho: true } r && !Ajustes.Conseguidos.Contains(o))
            {
                Ajustes.Conseguidos.Add(o);
                nuevos.Add(r.Nombre);
                // 1.7: se apunta con sus fechas (para «Conseguidos», aunque luego lo dejes de seguir)
                if (!Ajustes.Logrados.Any(l => l.Id == o && (DateTime.Now - l.Hasta).TotalDays < 1))
                    Ajustes.Logrados.Add(new Progreso.Logrado { Id = o, Nombre = r.Nombre, Desde = Ajustes.Añadidos.TryGetValue(o, out var desde) ? desde : null, Hasta = DateTime.Now });
                if (Ajustes.PasarAlSiguiente && Ajustes.ObjetivoActivo == o)
                    // El siguiente pendiente, sea objeto o logro (los logros van con número negativo; antes no se pasaba a ellos)
                    Ajustes.ObjetivoActivo = Ajustes.Objetivos.Where(x => x != o && !Ajustes.Conseguidos.Contains(x)).Select(x => (int?)x).FirstOrDefault() ?? o;
            }
        if (nuevos.Count > 0) Ajustes.Guardar();
        _paraElPanel.AddRange(nuevos);
        return nuevos;
    }

    /// <summary>
    /// Ruta de un objetivo con su cantidad, modo y pasos marcados a mano. Los objetivos que sigues se calculan juntos,
    /// en orden de prioridad, para que dos objetivos no cuenten el mismo material del inventario.
    /// </summary>
    /// <summary>1.6: si la ruta ya está calculada (el panel no la calcula: lo hace la ventana).</summary>
    public static bool RutaEnCache(int id) => _rutas.ContainsKey(id);

    public static NodoRuta? Ruta(int id)
    {
        if (Catalogo is null) return null;
        if (_rutas.TryGetValue(id, out var r)) return r;
        if (Ajustes.Objetivos.Contains(id))
        {
            var reserva = Cuenta is null ? new Dictionary<int, int>() : Cuenta.Usables();
            var yaPedidas = (new HashSet<int>(), new HashSet<int>());
            var cartera = Cuenta is null ? new Dictionary<int, long>() : Cuenta.Cartera.GroupBy(c => c.id).ToDictionary(g => g.Key, g => (long)g.Sum(c => c.valor));
            foreach (var o in Ajustes.Objetivos)
            {
                // Un objetivo ya conseguido no se queda con materiales de los demás (antes, uno viejo seguía apartando lo suyo primero)
                var g = new GeneradorRuta(Catalogo, Cuenta, Manuales(o), Precios, Modo(o), Ajustes.CompartirInventario && !Ajustes.Conseguidos.Contains(o) ? reserva : null,
                    Ajustes.Conseguidos.Contains(o) ? null : yaPedidas,
                    Ajustes.CompartirInventario && !Ajustes.Conseguidos.Contains(o) ? cartera : null);
                // Los logros se guardan como objetivos con id negativo
                _rutas[o] = o < 0 ? g.GenerarLogro(-o) : g.Generar(o, Ajustes.Cantidad(o));
                _faltanPrecios.UnionWith(g.PreciosQueFaltan);
            }
            return _rutas[id];
        }
        var gen = new GeneradorRuta(Catalogo, Cuenta, null, Precios, ModoRuta.Barato);
        var nodo = gen.Generar(id);
        _faltanPrecios.UnionWith(gen.PreciosQueFaltan);
        return _rutas[id] = nodo;
    }

    /// <summary>Pide los precios que las rutas echaron en falta y, si llegan, recalcula (hasta que no falte ninguno).</summary>
    public static async Task CompletarPrecios()
    {
        for (int vuelta = 0; vuelta < 4 && _faltanPrecios.Count > 0; vuelta++)
        {
            var ids = _faltanPrecios.ToList();
            _faltanPrecios.Clear();
            if (!await PedirPrecios(ids)) break;
            AvisarLuego();
        }
    }

    private static bool _consultandoVendedores;

    /// <summary>
    /// Pregunta a la wiki (a demanda) por los vendedores de los objetos que salen en tus rutas y aún no se conocen.
    /// Va por tandas pequeñas; si aparece algo nuevo, recalcula las rutas.
    /// </summary>
    public static async Task CompletarVendedores(IEnumerable<int>? extra = null)
    {
        if (Catalogo is null) return;
        // 0.9.13: si ya hay una consulta en marcha, los de esta (la ficha que abriste) se piden al acabar. Antes se perdían
        if (_consultandoVendedores) { if (extra is not null) lock (_vendedoresPendientes) _vendedoresPendientes.UnionWith(extra); return; }
        _consultandoVendedores = true;
        try
        {
            var ids = Ajustes.Objetivos.Select(Ruta).OfType<NodoRuta>()
                .SelectMany(GeneradorRuta.Recorrer).Where(n => n.Faltan > 0 && n.Id > 0).Select(n => n.Id);
            if (extra is not null) ids = extra.Concat(ids);
            // 2.5: hasta 160 de una vez (antes 40: el resto esperaba a la siguiente vez). Una sola llamada: si la API o la wiki
            // fallan, no se reintenta en bucle (revisión de la 2.5)
            if (await VendedoresWiki.Consultar(Catalogo, ids.Distinct().ToList(), MaximoWiki) > 0) AvisarLuego();
            // 0.9.16: lo que se pidió mientras tanto, aquí dentro (antes justo después, y podía empezar otra consulta a la vez)
            while (true)
            {
                List<int> pendientes;
                lock (_vendedoresPendientes) { pendientes = _vendedoresPendientes.ToList(); _vendedoresPendientes.Clear(); }
                if (pendientes.Count == 0) break;
                if (await VendedoresWiki.Consultar(Catalogo, pendientes, MaximoWiki) > 0) AvisarLuego();
            }
        }
        finally { _consultandoVendedores = false; }
    }
    private static readonly HashSet<int> _vendedoresPendientes = new();
    private const int MaximoWiki = 160;

    /// <summary>2.5: ¿hay una consulta de vendedores a la wiki en marcha? (para esperar a que acabe y volver a calcular)</summary>
    public static bool ConsultandoVendedores => _consultandoVendedores;

    /// <summary>Guarda una foto diaria del avance de cada objetivo (para el historial).</summary>
    public static void AnotarHistorial()
    {
        var hoy = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var o in Ajustes.Objetivos)
            if (Ruta(o) is { } r)
            {
                var h = Ajustes.Historial.TryGetValue(o, out var x) ? x : Ajustes.Historial[o] = new();
                h[hoy] = Math.Round(Avance(r), 4);
                Datos.Seguimiento.Adelgazar(h, DateTime.Now);   // 1.7: un año (cada día los últimos 60, después uno por semana); antes 60 días
            }
        Ajustes.Guardar();
        if (Cuenta is { } c) Datos.Instantaneas.Anotar(c, Catalogo, DateTime.Now);   // 1.7: la foto del día de tu cuenta
    }

    public static IEnumerable<string> Manuales(int objetivo) =>
        Ajustes.PasosManuales.Where(k => k.StartsWith(objetivo + ":")).Select(k => k[(k.IndexOf(':') + 1)..]);

    public static void MarcarManual(int objetivo, NodoRuta n, bool hecho)
    {
        var k = $"{objetivo}:{n.Clave}";
        if (hecho) Ajustes.PasosManuales.Add(k); else Ajustes.PasosManuales.Remove(k);
        Ajustes.Guardar();
        Avisar();
    }

    /// <summary>Tiempo hasta el reinicio diario (00:00 UTC) y semanal (lunes 07:30 UTC).</summary>
    /// <summary>
    /// La hora exacta (en tu hora) del próximo reinicio diario y semanal. Antes se sumaba lo que faltaba a la hora actual y, por
    /// los segundos, salía «a las 17:59» en vez de «a las 18:00».
    /// </summary>
    public static (DateTime diario, DateTime semanal) ProximosReinicios()
    {
        var (d, s) = Api.CuentaGuardada.UltimosReinicios(DateTime.UtcNow);
        return (DateTime.SpecifyKind(d.AddDays(1), DateTimeKind.Utc).ToLocalTime(), DateTime.SpecifyKind(s.AddDays(7), DateTimeKind.Utc).ToLocalTime());
    }

    public static (TimeSpan diario, TimeSpan semanal) Reinicios()
    {
        var ahora = DateTime.UtcNow;
        var diario = ahora.Date.AddDays(1) - ahora;
        int dias = ((int)DayOfWeek.Monday - (int)ahora.DayOfWeek + 7) % 7;
        var semanal = ahora.Date.AddDays(dias).AddHours(7.5);
        if (semanal <= ahora) semanal = semanal.AddDays(7);
        return (diario, semanal - ahora);
    }

    public static string Duracion(TimeSpan t) => t.TotalDays >= 1 ? $"{(int)t.TotalDays} d {t.Hours} h" : $"{t.Hours} h {t.Minutes:00} min";

    /// <summary>Porcentaje hecho de un árbol de ruta (por nodos cumplidos).</summary>
    public static double Avance(NodoRuta raiz)
    {
        // Un logro seguido como objetivo: su avance es el de la API (p. ej. 993 de 1000), no el de los pasos.
        if (raiz.Id == 0 && raiz.Logro is { } l && Cuenta is { } c)
        {
            if (c.LogrosHechos.Contains(l.Id)) return 1;
            if (c.AvanceLogros.TryGetValue(l.Id, out var a) && a.total > 0) return Math.Clamp(a.hechos / (double)a.total, 0, 1);
        }
        var todos = GeneradorRuta.Recorrer(raiz).Where(n => !n.Reutilizado).ToList();
        return todos.Count == 0 ? 0 : todos.Count(n => n.Hecho) / (double)todos.Count;
    }
}
