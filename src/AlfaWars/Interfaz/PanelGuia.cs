using System.Windows;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Exploracion;

namespace AlfaWars.Interfaz;

/// <summary>3.3: lo visual de dentro del juego: el cuadro pequeño (adónde ir y qué sigue) y el menú de mosaicos del lobo.</summary>
public partial class Panel
{
    private GuiaJuego? _guia;
    private MenuJuego? _menu;
    private HashSet<int>? _misionesHechas;
    private string? _misionesDe;
    private DateTime _hechosLeidos = DateTime.MinValue;
    private string _hechosDe = "";
    private bool _leyendoHechos;
    private (MapaInfo mapa, int quedan)? _seguir;
    private string _seguirDe = "";
    private DateTime? _terminadoDesde;

    private static int NivelPersonaje => AlfaWars.Estado.Cuenta?.Personajes.FirstOrDefault(p => p.Nombre == Explorador.Personaje)?.Nivel ?? 80;

    private void CrearGuiaJuego()
    {
        _guia = new GuiaJuego
        {
            AlHecho = () => ExpHecho_Click(this, new RoutedEventArgs()),
            AlSaltar = Explorador.Saltar,
            AlParar = Explorador.Terminar,
            AlSeguir = () => { if (_seguir is { } s) _ = Explorador.Iniciar(s.mapa, Explorador.Modo); },
            AlCopiar = p => { Textos.Copiar(p.Chat!); Avisar("⧉ Copiado. Pégalo en el chat del juego y haz clic en él"); },
        };
        _menu = new MenuJuego();
        Closed += (_, _) => { _guia?.Close(); _menu?.Close(); };
    }

    /// <summary>En cada lectura del juego: el cuadro pequeño, y el menú si está abierto.</summary>
    private void PintarGuiaJuego()
    {
        if (_guia is null || _menu is null || _superposicion is not { } s) return;
        if (!s.HayJuego || _jugador is not { } j)
        {
            if (_guia.IsVisible) _guia.Hide();
            if (_menu.IsVisible) _menu.Hide();
            return;
        }
        if (Explorador.Activo || _menu.IsVisible) _ = LeerHechos(j.Personaje);
        bool ver = !(_ajustes.OcultarConMapa && j.MapaAbierto) && !(_ajustes.OcultarEnCombate && j.EnCombate) && !_menu.IsVisible;   // con el menú abierto, el cuadro no estorba
        var paso = _ajustes.GuiaEnJuego && !EsCompetitivo(j) ? PasoGuia.Ahora(j) : null;
        bool algo = _guia.Pintar(paso, paso?.Estado == EstadoGuia.Terminado ? TextoSeguir() : null) && ver;
        // Al acabar, un rato para pulsar «Seguir» y se quita solo
        if (paso?.Estado != EstadoGuia.Terminado || _guia.IsMouseOver || (Explorador.Cita is { } ci && DateTime.UtcNow < ci.empieza)) _terminadoDesde = null;   // 3.4: esperando un evento, sigue la cuenta atrás
        else if (algo) { _terminadoDesde ??= DateTime.UtcNow; if (DateTime.UtcNow - _terminadoDesde > TimeSpan.FromSeconds(45)) { _terminadoDesde = null; Explorador.Terminar(); } }
        if (algo)
        {
            bool centro = _ajustes.GuiaX < 0;
            var r = s.AreaPx;
            // Por defecto, arriba en el centro, por debajo de la barra del enemigo que tengas elegido
            var pos = centro ? s.APuntos(r.X + r.Width / 2, r.Y + r.Height * 0.11) : s.APuntos(r.X + Math.Min(_ajustes.GuiaX, r.Width - 120), r.Y + Math.Min(_ajustes.GuiaY, r.Height - 80));
            _guia.Colocar(pos, centro, r, (x, y) => { _ajustes.GuiaX = x; _ajustes.GuiaY = y; _ajustes.Guardar(); });
        }
        if (algo != _guia.IsVisible) { if (algo) _guia.Show(); else _guia.Hide(); }
        if (_menu.IsVisible && j.MapaAbierto) _menu.Hide();
        // Los avisos que esperaban a que se viera el juego
        if (_colaAvisos.Count > 0 && _relojAviso is null && AvisosEnJuego) SiguienteAviso();
    }

    /// <summary>¿Se vería ahora un aviso en el cuadro del juego?</summary>
    private bool AvisosEnJuego => _guia is not null && _menu is { IsVisible: false } && _superposicion is { HayJuego: true } && _jugador is { MapaAbierto: false } j && !(_ajustes.OcultarEnCombate && j.EnCombate);

    /// <summary>Al acabar un mapa: el siguiente mapa donde quedan.</summary>
    private string? TextoSeguir()
    {
        if (Explorador.Mapa is not { } m || Explorador.TipoDe(Explorador.Modo) is TipoPunto.Destino) return null;
        var firma = $"{m.Id}|{Explorador.Modo}|{_hechosLeidos.Ticks}";
        if (firma != _seguirDe) { _seguirDe = firma; _seguir = Explorador.SiguienteMapa(Explorador.Modo, m.Id, NivelPersonaje); }
        return _seguir is { } s ? $"Siguiente: {s.mapa.Nombre} ({s.quedan})" : null;
    }

    /// <summary>Lo que ya tienes según la API (héroe, dominio, misiones): como mucho cada 2 minutos. Sin permiso no se pide.</summary>
    private async Task LeerHechos(string personaje)
    {
        if (_leyendoHechos || personaje.Length == 0 || AlfaWars.Estado.Cuenta is not { } c || !c.PermisosClave.Contains("progression")) return;
        if (personaje == _hechosDe && DateTime.UtcNow - _hechosLeidos < TimeSpan.FromMinutes(2)) return;
        _leyendoHechos = true;
        try
        {
            bool pj = c.PermisosClave.Contains("characters") && c.Personajes.Any(p => p.Nombre == personaje);
            var th = pj ? ClienteGw2.DesafiosHechos(personaje) : Task.FromResult<HashSet<int>?>(null);
            var tq = pj ? ClienteGw2.MisionesHechas(personaje) : Task.FromResult<HashSet<int>?>(null);
            var h = await th; var d = await ClienteGw2.DominioHechos(); var q = await tq;
            Explorador.Confirmar(personaje, h, d);
            if (q is not null || _misionesDe != personaje) { _misionesHechas = q; _misionesDe = personaje; Ahora.Misiones = (personaje, q); }
            if (_menu is { IsVisible: true }) _repintarMenu?.Invoke();
        }
        finally { _leyendoHechos = false; _hechosDe = personaje; _hechosLeidos = DateTime.UtcNow; }
    }

    // ---------------- el menú del lobo ----------------

    private Action? _repintarMenu;

    private void AlternarMenu()
    {
        if (_menu is null || _superposicion is not { } s) return;
        if (_jugador is null || !s.HayJuego)
        {
            Notificar("Alfa Wars", "El menú de Alfa Wars se abre dentro del juego, con el lobo de arriba a la izquierda. Abre Guild Wars 2 (en «Ventana a pantalla completa») y lo verás.");
            return;
        }
        if (_menu.IsVisible) { _menu.Hide(); return; }
        MenuPrincipal();
        var r = s.Lobo ?? new Rect(s.APuntos(s.AreaPx.X + 40, s.AreaPx.Y + 40), new Size(0, 0));
        _menu.Left = r.X; _menu.Top = r.Bottom + 8;
        _menu.Show();
        // Que quepa entero en el juego, esté donde esté el lobo
        _menu.UpdateLayout();
        var a = s.APuntos(s.AreaPx.X, s.AreaPx.Y); var b = s.APuntos(s.AreaPx.Right, s.AreaPx.Bottom);
        if (_menu.Top + _menu.ActualHeight > b.Y) _menu.Top = Math.Max(a.Y, Math.Min(r.Y - 8, b.Y) - _menu.ActualHeight);
        _menu.Left = Math.Max(a.X, Math.Min(_menu.Left, b.X - _menu.ActualWidth));
    }

    private (string texto, Action al)? Siguiendo() => Explorador.Activo ? (Explorador.Titulo, () => { Explorador.Terminar(); MenuPrincipal(); }) : null;

    private static string Faltan(int n, int total) => total == 0 ? "aquí no hay" : n == 0 ? "✔ todos" : n == 1 ? "queda 1 aquí" : $"quedan {n} aquí";

    private Mosaico MosaicoModo(TipoRuta modo, string nombre, MapaInfo? m)
    {
        var (n, total) = m is null ? (0, 0) : Explorador.Quedan(m.Id, modo);
        return new(VisualRuta.Icono(modo), nombre, m is null ? "busca un mapa" : Faltan(n, total), VisualRuta.Color(modo), () => IrModo(modo));
    }

    private void MenuPrincipal()
    {
        _repintarMenu = MenuPrincipal;
        var m = _jugador is null ? null : Mapas.Buscar(_jugador.MapaId);
        var evento = ProximosConSitio().FirstOrDefault()?.Nombre;
        _menu!.Pagina("¿Qué quieres hacer?", new[]
        {
            MosaicoModo(TipoRuta.Todo, "Explorar el mapa", m),
            MosaicoModo(TipoRuta.Heroe, "Puntos de héroe", m),
            MosaicoModo(TipoRuta.Dominio, "Puntos de dominio", m),
            new Mosaico("★", "Misión", MisionesQueTocan().FirstOrDefault()?.Nombre ?? "elige una", VisualRuta.Color(TipoRuta.Mision), MenuMisiones),
            new Mosaico("⏰", "Ir a un evento", evento ?? "elige uno", "#E0B04B", MenuEventos),
            new Mosaico("•••", "Más", "vistas, corazones…", "#B4C0B4", MenuMas),
        }, null, null, Siguiendo(), grande: new Mosaico("✦", "¿Qué hago ahora?", "dime cuánto tiempo tienes y elijo por ti", "#8BE04E", MenuTiempo));
    }

    // ---------------- 3.4: «¿Qué hago ahora?» ----------------

    private void MenuTiempo()
    {
        _repintarMenu = MenuTiempo;
        _menu!.Pagina("¿Cuánto tiempo tienes?", QueHago.Tiempos.Select(t => new Mosaico(t == 60 ? "1 h" : $"{t}'", t == 60 ? "1 hora" : $"{t} minutos", "", "#8BE04E", () => { _ajustes.AhoraMinutos = t; _ajustes.Guardar(); MenuIdea(null); })), null, MenuPrincipal);
    }

    private void MenuIdea(string? clave)
    {
        _repintarMenu = () => MenuIdea(clave);
        var ideas = Ahora.Ideas(_ajustes.AhoraMinutos, soloFlechas: true);   // en el juego, solo lo que se hace en el juego
        if (QueHago.Actual(ideas, clave) is not { } i) { _menu!.Pagina("¿Qué hago ahora?", Array.Empty<Mosaico>(), "No encuentro nada para ese rato: prueba con más tiempo.", MenuTiempo); return; }
        _repintarMenu = () => MenuIdea(i.Clave);
        var l = new List<Mosaico> { new(i.Icono, i.Titulo, $"{i.Porque} · unos {i.Minutos} min", i.Color, () => IrAIdea(i)) };
        if (ideas.Count > 1) l.Add(new("↻", "Otra idea", "", "#B4C0B4", () => MenuIdea(QueHago.Siguiente(ideas, i.Clave)?.Clave)));
        _menu!.Pagina("Te propongo esto", l, null, MenuTiempo, null, enFilas: true, grande: new Mosaico("➤", "Llévame", "", "#8BE04E", () => IrAIdea(i)));
    }

    private async void IrAIdea(Idea i)
    {
        _menu?.Hide();
        try { if (await Ahora.Empezar(i)) return; } catch (Exception ex) { Registro.Escribir("¿Qué hago ahora?: " + ex.Message); }
        Avisar("Eso ya no se puede hacer ahora: pide otra idea");
    }

    // ---------------- 3.4: proponer un evento ----------------

    private DateTime _noProponerHasta = DateTime.MinValue;
    private readonly HashSet<string> _propuestos = new();

    /// <summary>«Tequatl empieza en 6 min. ¿Vamos?»: solo si no estás con otra cosa. Tus favoritos o, si no tienes, un jefe como mucho cada hora.</summary>
    private void ProponerEvento(DateTime ahora)
    {
        if (!_ajustes.ProponerEventos || _guia is null || _guia.Ofreciendo || !AvisosEnJuego || _jugador is not { EnCombate: false } j || EsCompetitivo(j)) return;
        if (Explorador.Activo && Explorador.Actual is not null) return;
        if (Mapas.Buscar(j.MapaId) is null) return;   // en una instancia (una misión, una mazmorra) no se molesta
        if (_ajustes.EventosFavoritos.Count == 0 && ahora < _noProponerHasta) return;
        if (EventosGuia.ParaProponer(EventosGuia.Proximas(ahora, 0.25, NivelPersonaje), _ajustes.EventosFavoritos, ahora) is not { } c || !_propuestos.Add($"{c.O.Clave}@{c.O.InicioUtc:O}")) return;
        _noProponerHasta = ahora.AddHours(1);
        _guia.Ofrecer($"⚔ {c.Nombre} empieza {c.Cuando(ahora)}. ¿Vamos?", () => { if (!EventosGuia.Ir(c.O)) Avisar("No se sabe dónde es ese evento"); }, 30);
    }

    private void MenuMas()
    {
        _repintarMenu = MenuMas;
        var m = _jugador is null ? null : Mapas.Buscar(_jugador.MapaId);
        _menu!.Pagina("Más", new[]
        {
            MosaicoModo(TipoRuta.PuntosRuta, "Puntos de ruta", m), MosaicoModo(TipoRuta.Vistas, "Vistas", m), MosaicoModo(TipoRuta.Corazones, "Corazones", m),
            new Mosaico("▤", "Panel con todo", _ocultoPorUsuario ? "enseñar" : "ocultar", "#62A4DA", () => { _menu.Hide(); AlternarPanelAqui(); }),
            new Mosaico("⌂", "Abrir Alfa Wars", "la ventana", "#8BE04E", () => { _menu.Hide(); TraerVentana(); }),
            new Mosaico("⚙", "Ajustes", "del juego", "#B4C0B4", () => { _menu.Hide(); TraerVentana(); _ventana?.IrAComando("tab:Ajustes"); }),
        }, null, MenuPrincipal, Siguiendo());
    }

    private List<Mision> MisionesQueTocan()
    {
        var pj = AlfaWars.Estado.Cuenta?.Personajes.FirstOrDefault(p => p.Nombre == _jugador?.Personaje);
        return _misionesDe == _jugador?.Personaje ? DatosMapas.Siguientes(_misionesHechas, pj?.Raza, pj?.Nivel ?? 80).Take(4).ToList() : new();
    }

    private void MenuMisiones()
    {
        _repintarMenu = MenuMisiones;
        var tocan = MisionesQueTocan();
        var l = tocan.Select(q => new Mosaico("★", q.Nombre, string.Join(" · ", new[] { q.Temporada, Mapas.Buscar((uint)q.Paradas[0].Mapa)?.Nombre ?? "" }.Where(x => x.Length > 0)), VisualRuta.Color(TipoRuta.Mision), () =>
        {
            _menu!.Hide();
            if (!Explorador.IniciarMision(q)) Avisar("No se sabe dónde se hace esa misión");
        })).ToList();
        l.Add(new Mosaico("🔍", "Buscar otra misión", "en la ventana de Alfa Wars", "#B4C0B4", () => { _menu!.Hide(); TraerVentana(); _ventana?.IrAMisiones(); }));
        _menu!.Pagina("¿Qué misión?", l, tocan.Count > 0 ? "Las que siguen en tu historia:" : "Busca por su nombre la misión que quieres hacer.", MenuPrincipal, null, enFilas: true);
    }

    private List<Cita> ProximosConSitio() => EventosGuia.Proximas(DateTime.UtcNow, 2, NivelPersonaje, todos: true).Take(5).ToList();

    private void MenuEventos()
    {
        _repintarMenu = MenuEventos;
        var l = ProximosConSitio().Select(e => new Mosaico("⏰", e.Nombre, $"{e.Cuando(DateTime.UtcNow)} · {e.NombreMapa}", "#E0B04B", () => { _menu!.Hide(); EventosGuia.Ir(e.O); })).ToList();
        _menu!.Pagina("¿A qué evento vamos?", l, l.Count == 0 ? "No hay eventos próximos con un sitio conocido." : null, MenuPrincipal, null, enFilas: true);
    }

    /// <summary>Empieza esa ruta aquí; si en este mapa ya no te queda nada, en el más cercano donde sí.</summary>
    private async void IrModo(TipoRuta modo)
    {
        _menu?.Hide();
        await Empezar(modo);
    }

    private async Task Empezar(TipoRuta modo)
    {
        var m = _jugador is null ? null : Mapas.Buscar(_jugador.MapaId);
        if (m is null || Explorador.Quedan(m.Id, modo).quedan == 0)
        {
            var s = Explorador.SiguienteMapa(modo, m?.Id ?? (int)(_jugador?.MapaId ?? 0), NivelPersonaje);
            if (s is not null && m is not null) Avisar($"Aquí ya no te quedan: vamos a {s.Value.mapa.Nombre}");
            m = s?.mapa;
        }
        if (m is null) { Avisar("No te queda ningún mapa con eso"); return; }
        if (await Explorador.Iniciar(m, modo) == false) Avisar($"{m.Nombre} no tiene nada que explorar");
    }
}
