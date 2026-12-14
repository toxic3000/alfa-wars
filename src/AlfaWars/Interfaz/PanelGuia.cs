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
            AlSaltar = () => { _crono.Pausa(); Explorador.Saltar(); },
            AlParar = () => { Ahora.Cola.Clear(); _espera = null; Explorador.Terminar(); },
            AlFijar = FijarSitio,
            AlVuelta = VueltaHecha,   // 4.0
            AlSeguir = () => { if (Ahora.Cola.Count > 0) _ = SeguirPlan(); else if (_seguir is { } s) _ = Explorador.Iniciar(s.mapa, Explorador.Modo); },
            // 3.7: el aviso sale en el propio cuadro del juego (el del panel no se ve con el juego delante) y explica que el código
            // corto es normal: se convierte en enlace al enviarlo
            AlCopiar = p =>
            {
                if (Textos.CodigoChat(p.Chat) is not { } chat) return;
                // 4.1.1: sin chat también se llega: con el mapa abierto, el aro dorado marca este mismo punto de ruta
                AvisarCopiado(Textos.Copiar(chat) ? Textos.ComoPegar(chat, p.Nombre) + "\nSin chat: abre el mapa (M) y haz doble clic en el aro dorado." : "No se pudo copiar: otro programa está usando el portapapeles. Pulsa otra vez.");
            },
            AlVotar = Votar,
        };
        _menu = new MenuJuego();
        Closed += (_, _) => { _guia?.Close(); _menu?.Close(); _grabadora.Parar(); };
        Explorador.PuntoPasado += PuntoHecho;
        Closed += (_, _) => Explorador.PuntoPasado -= PuntoHecho;
    }

    /// <summary>3.7: lo de copiar un punto de ruta, donde se vea: en el cuadro del juego (14 s, que hay que leerlo) o en el panel.</summary>
    private void AvisarCopiado(string texto)
    {
        if (!IsVisible && _guia is not null) _guia.Aviso(texto, TimeSpan.FromSeconds(14));
        else Avisar(texto.Replace("\n", " · "));
    }

    private EstadoGuia? _estadoAntes;
    private DateTime? _citaPorEmpezar;

    /// <summary>
    /// 4.1.1: lo que se anuncia (en el cuadro y con sonido, si lo tienes): al entrar en el mapa del destino después de viajar,
    /// y cuando empieza el evento al que vas (solo si lo viste antes de empezar: no al elegir uno que ya va).
    /// </summary>
    private void Anunciar(PasoGuia? paso)
    {
        if (_guia is null) return;
        if (paso is { Estado: EstadoGuia.Ir } && _estadoAntes == EstadoGuia.OtroMapa && Explorador.Mapa is { } m)
        { _guia.Aviso(PasoGuia.AlLlegar(m.Nombre, paso), TimeSpan.FromSeconds(10)); Sonar(); }
        _estadoAntes = paso?.Estado;
        if (paso is null || Explorador.Cita is not { } c) { _citaPorEmpezar = null; return; }
        var ahora = DateTime.UtcNow;
        if (ahora < c.empieza) _citaPorEmpezar = c.empieza;
        else if (_citaPorEmpezar == c.empieza && ahora < c.acaba)
        {
            _citaPorEmpezar = null;
            _guia.Aviso(PasoGuia.AlEmpezar(Explorador.NombreDestino ?? "el evento", paso.Estado == EstadoGuia.Terminado), TimeSpan.FromSeconds(10)); Sonar(true);
        }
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
        _guia.Escalar(Escala); _menu.Escalar(Escala);   // 3.9
        bool ver = !(_ajustes.OcultarConMapa && j.MapaAbierto) && !(_ajustes.OcultarEnCombate && j.EnCombate) && !_menu.IsVisible;   // con el menú abierto, el cuadro no estorba
        var paso = _ajustes.GuiaEnJuego && !EsCompetitivo(j) ? PasoGuia.Ahora(j) : null;
        // 4.0: por tu vuelta grabada, al llegar al final la vuelta se cuenta sola y vuelves a empezar
        if (paso?.Estado == EstadoGuia.Terminado && Objetivos.Farmeo.GuiandoVueltaMia) { VueltaHecha(); paso = PasoGuia.Ahora(j); }
        MirarJuego(j, paso);   // 3.8
        Anunciar(paso);   // 4.1.1
        if (Ahora.LimiteCumplido()) { Ahora.Limite = null; _ = SeguirPlan(); }   // 3.9: en un plan, lo que tocaba de esta ruta ya está
        bool algo = _guia.Pintar(paso, paso?.Estado == EstadoGuia.Terminado ? TextoSeguir() : null) && ver;
        // Al acabar, un rato para pulsar «Seguir» y se quita solo
        if (paso?.Estado != EstadoGuia.Terminado || _guia.IsMouseOver || (Explorador.Cita is { } ci && (DateTime.UtcNow < ci.empieza || !Explorador.SitioExacto && DateTime.UtcNow < ci.empieza.AddMinutes(8) && DateTime.UtcNow < ci.acaba))) _terminadoDesde = null;   // 3.4: esperando un evento, sigue la cuenta atrás
        else if (algo)
        {
            _terminadoDesde ??= DateTime.UtcNow;
            // 3.5: con un plan de sesión, las flechas pasan solas a lo siguiente (5 s para ver el «✔»)
            // 4.0: en un farmeo no: has llegado al principio de la vuelta, no al final (sigue con «🌾 Vuelta hecha»)
            if (Objetivos.Farmeo.Guiando) _terminadoDesde = null;
            else if (Ahora.Cola.Count > 0) { if (DateTime.UtcNow - _terminadoDesde > TimeSpan.FromSeconds(5)) { _terminadoDesde = null; _ = SeguirPlan(); } }
            else if (DateTime.UtcNow - _terminadoDesde > TimeSpan.FromSeconds(45)) { _terminadoDesde = null; Explorador.Terminar(); }
        }
        if (algo)
        {
            bool centro = _ajustes.GuiaX < 0;
            var r = s.AreaPx;
            // Por defecto, arriba en el centro, por debajo de la barra del enemigo que tengas elegido
            var pos = centro ? s.APuntos(r.X + r.Width / 2, r.Y + r.Height * 0.11) : s.APuntos(r.X + Math.Min(_ajustes.GuiaX, r.Width - 120), r.Y + Math.Min(_ajustes.GuiaY, r.Height - 80));
            _guia.Colocar(pos, centro, r, (x, y) => { _ajustes.GuiaX = x; _ajustes.GuiaY = y; _ajustes.Guardar(); });
        }
        // 3.5: cerca del primer punto de cada ruta, ¿te llevó bien la flecha?
        _votoDe = Explorador.Mapa is { } mv && paso is { Estado: EstadoGuia.Ir, Metros: < 25 } ? $"{mv.Id}|{Explorador.Modo}" : null;
        _votoPaso = paso;
        _guia.PedirVoto(_votoDe is not null && !_ajustes.FlechasVotadas.Contains(_votoDe));
        if (algo != _guia.IsVisible) { if (algo) _guia.Show(); else _guia.Hide(); }
        if (_menu.IsVisible && j.MapaAbierto) _menu.Hide();
        // Los avisos que esperaban a que se viera el juego
        if (_colaAvisos.Count > 0 && _relojAviso is null && AvisosEnJuego) SiguienteAviso();
    }

    private string? _votoDe;
    private PasoGuia? _votoPaso;

    /// <summary>3.5: 👍 / 👎. Un 👎 guarda el mapa, el punto, la distancia y hacia dónde apuntaba (en tu PC, para el informe de salud).</summary>
    private void Votar(bool bien)
    {
        if (_votoDe is not { } clave) return;
        _ajustes.FlechasVotadas.Add(clave);
        Usos.Contar(bien ? "flecha 👍" : "flecha 👎");
        if (!bien && _votoPaso is { } p && _jugador is { } j)
        {
            var linea = $"{DateTime.Now:yyyy-MM-dd HH:mm}|{Explorador.Mapa?.Nombre} ({j.MapaId})|{p.Donde}|{p.Metros:0} m|apuntaba {p.Angulo:0}°|estabas en {j.ContX:0},{j.ContY:0}";
            _ajustes.FlechasMal.Insert(0, linea);
            if (_ajustes.FlechasMal.Count > 50) _ajustes.FlechasMal.RemoveAt(_ajustes.FlechasMal.Count - 1);
            Registro.Escribir("Flecha 👎: " + linea);
            _grabadora.Apuntar(j, p, Explorador.Actual, DateTime.UtcNow, "👎 La flecha apuntaba mal");   // 3.8
        }
        _ajustes.Guardar();
        _guia?.PedirVoto(false);
        Avisar(bien ? "¡Gracias!" : "Gracias: queda apuntado en Ajustes → Salud, para arreglarlo");
    }

    /// <summary>3.5: la primera vez que abres el mapa con una ruta en marcha, se calibra solo (sin buscarlo en Ajustes).</summary>
    private void PreguntarCalibrar(bool delante)
    {
        if (_ajustes.CalibrarPreguntado || !delante || _jugador is not { MapaAbierto: true } || !Explorador.Activo || !_ajustes.RutaEnJuego
            || _superposicion is not { } s || s.Calibrando || !CalibrarPosible) return;
        _ajustes.CalibrarPreguntado = true; _ajustes.Guardar();
        Usos.Contar("calibrar solo");
        s.EmpezarCalibrar((texto, ajuste) => Dispatcher.BeginInvoke(() =>
        {
            if (ajuste is double v) { _ajustes.RutaAjuste = v; _ajustes.Guardar(); Avisar("✔ La ruta ya cuadra con tu mapa"); }
        }), primeraVez: true);
    }

    /// <summary>¿Se vería ahora un aviso en el cuadro del juego?</summary>
    private bool AvisosEnJuego => _guia is not null && _menu is { IsVisible: false } && _superposicion is { HayJuego: true } && _jugador is { MapaAbierto: false } j && !(_ajustes.OcultarEnCombate && j.EnCombate);

    /// <summary>4.0: una vuelta de farmeo hecha, desde el juego (antes solo se podía apuntar en la ventana).</summary>
    private void VueltaHecha()
    {
        Objetivos.Farmeo.OtraVuelta();
        Usos.Contar("vuelta en el juego");
        var a = Objetivos.Farmeo.Cuenta(AlfaWars.Estado.Cuenta);
        Avisar($"🌾 Vuelta {_ajustes.FarmeoVueltas} apuntada" + (a is { VueltasMas: > 0 } ? $" · te faltan unas {a.VueltasMas}" : ""));
    }

    private bool _siguiendoPlan;
    private async Task SeguirPlan()
    {
        if (_siguiendoPlan) return;
        _siguiendoPlan = true;
        try { Avisar(await Ahora.SiguienteDelPlan() is { } i ? $"🗺 Siguiente del plan: {i.Titulo}" : "🗺 Plan terminado. ¡Bien hecho!"); }
        finally { _siguiendoPlan = false; }
    }

    /// <summary>Al acabar un mapa: el siguiente mapa donde quedan.</summary>
    private string? TextoSeguir()
    {
        if (Ahora.Cola.Count > 0) return $"Siguiente del plan: {Ahora.Cola[0].Titulo}";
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
            if (q is not null && _crono.MisionHecha(q, DateTime.UtcNow)) _ajustes.Guardar();   // 3.8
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
        _menu.Escalar(Escala);   // 3.9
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
        _menu!.Pagina(_ajustes.Silencio ? "¿Qué quieres hacer?  🔕" : "¿Qué quieres hacer?", new[]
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
        if (QueHago.Actual(ideas, clave) is not { } i) { _menu!.Pagina("¿Qué hago ahora?", Array.Empty<Mosaico>(), _ajustes.Juegas is { } jg && !jg.Contains("abierto")
            ? "No encuentro nada con flechas para ese rato. Lo que marcaste que juegas (fractales, McM, JcJ) te lo propongo en la ventana de Alfa Wars."
            : "No encuentro nada para ese rato: prueba con más tiempo.", MenuTiempo); return; }
        _repintarMenu = () => MenuIdea(i.Clave);
        var l = new List<Mosaico> { new(i.Icono, i.Titulo, $"{i.Porque} · {i.Cuanto}", i.Color, () => IrAIdea(i)) };
        if (ideas.Count > 1) l.Add(new("↻", "Otra idea", "", "#B4C0B4", () => { Ahora.Saltada(i); MenuIdea(QueHago.Siguiente(ideas, i.Clave)?.Clave); }));
        l.Add(new("✕", "No me interesa", $"no te lo propongo en {QueHago.DiasSinProponer} días", "#B4C0B4", () => { Ahora.NoInteresa(i); MenuIdea(null); }));
        if (_ajustes.AhoraMinutos >= 60 && QueHago.Plan(ideas, _ajustes.AhoraMinutos) is { Count: >= 2 } plan)
            l.Add(new("🗺", "Plan de 1 hora", Ahora.TextoPlan(plan), "#62A4DA", async () =>
            {
                _menu?.Hide();
                try { if (await Ahora.EmpezarPlan(plan)) return; } catch (Exception ex) { Registro.Escribir("Plan de sesión: " + ex.Message); }
                Avisar("Eso ya no se puede hacer ahora: pide otra idea");
            }));
        _menu!.Pagina("Te propongo esto", l, null, MenuTiempo, null, enFilas: true, grande: new Mosaico("➤", "Llévame", "", "#8BE04E", () => IrAIdea(i)));
    }

    private async void IrAIdea(Idea i)
    {
        _menu?.Hide();
        Ahora.Elegida(i); Ahora.Cola.Clear();
        try { if (await Ahora.Empezar(i)) return; } catch (Exception ex) { Registro.Escribir("¿Qué hago ahora?: " + ex.Message); }
        Avisar("Eso ya no se puede hacer ahora: pide otra idea");
    }

    // ---------------- 3.4: proponer un evento ----------------

    private DateTime _noProponerHasta = DateTime.MinValue;
    private readonly HashSet<string> _propuestos = new();
    // 3.5: como mucho 3 por partida (cada vez que abres GW2); 2 ignoradas seguidas, hasta mañana
    private uint _partida; private int _propuestasPartida;
    private bool _ofertaPendiente, _ofertaAceptada;
    internal const int MaxPropuestas = 3, MaxIgnoradas = 2;

    /// <summary>3.5: ¿se puede proponer algo más? (lo usa también el resto de avisos que preguntan)</summary>
    internal static bool QuedanPropuestas(Guias.Progreso a, int estaPartida, DateTime ahora)
    {
        if (a.PropuestasDia != ahora.ToString("yyyy-MM-dd")) return estaPartida < MaxPropuestas && !a.Silencio;
        return !a.Silencio && estaPartida < MaxPropuestas && a.PropuestasIgnoradas < MaxIgnoradas;
    }

    /// <summary>3.5: la propuesta de antes ¿la aceptaste o la dejaste pasar?</summary>
    private void ContarRespuesta(DateTime ahora)
    {
        if (!_ofertaPendiente || _guia is null || _guia.Ofreciendo) return;
        _ofertaPendiente = false;
        var dia = ahora.ToString("yyyy-MM-dd");
        if (_ajustes.PropuestasDia != dia) { _ajustes.PropuestasDia = dia; _ajustes.PropuestasIgnoradas = 0; }
        _ajustes.PropuestasIgnoradas = _ofertaAceptada ? 0 : _ajustes.PropuestasIgnoradas + 1;
        _ajustes.Guardar();
        if (_ajustes.PropuestasIgnoradas == MaxIgnoradas) Avisar("Vale: hoy no te propongo más eventos. Siguen en el lobo → Ir a un evento");
    }

    /// <summary>«Tequatl empieza en 6 min. ¿Vamos?»: solo si no estás con otra cosa. Tus favoritos o, si no tienes, un jefe como mucho cada hora.</summary>
    private void ProponerEvento(DateTime ahora)
    {
        ContarRespuesta(ahora);
        if (_jugador is { ProcesoId: > 0 } jp && jp.ProcesoId != _partida) { _partida = jp.ProcesoId; _propuestasPartida = 0; }
        if (!QuedanPropuestas(_ajustes, _propuestasPartida, ahora)) return;
        if (!_ajustes.ProponerEventos || _guia is null || _guia.Ofreciendo || !AvisosEnJuego || _jugador is not { EnCombate: false } j || EsCompetitivo(j)) return;
        if (Explorador.Activo && Explorador.Actual is not null) return;
        if (Mapas.Buscar(j.MapaId) is null) return;   // en una instancia (una misión, una mazmorra) no se molesta
        if (_ajustes.EventosFavoritos.Count == 0 && ahora < _noProponerHasta) return;
        if (EventosGuia.ParaProponer(EventosGuia.Proximas(ahora, 0.25, NivelPersonaje), _ajustes.EventosFavoritos, ahora) is not { } c || !_propuestos.Add($"{c.O.Clave}@{c.O.InicioUtc:O}")) return;
        _noProponerHasta = ahora.AddHours(1);
        _propuestasPartida++; _ofertaPendiente = true; _ofertaAceptada = false;
        Usos.Contar("propuesta");
        _guia.Ofrecer($"⚔ {c.Nombre} empieza {c.Cuando(ahora)}. ¿Vamos?", () => { _ofertaAceptada = true; Usos.Contar("propuesta aceptada"); if (!EventosGuia.Ir(c.O)) Avisar("No se sabe dónde es ese evento"); }, 30);
    }

    private void MenuMas()
    {
        _repintarMenu = MenuMas;
        var m = _jugador is null ? null : Mapas.Buscar(_jugador.MapaId);
        _menu!.Pagina("Más", new Mosaico?[]
        {
            MosaicoModo(TipoRuta.PuntosRuta, "Puntos de ruta", m), MosaicoModo(TipoRuta.Vistas, "Vistas", m), MosaicoModo(TipoRuta.Corazones, "Corazones", m),
            new Mosaico(_ajustes.Silencio ? "🔕" : "🔔", _ajustes.Silencio ? "Silencio" : "Avisos", _ajustes.Silencio ? "solo cuando lo pida" : "activados", "#62A4DA", () =>
            {
                _ajustes.Silencio = !_ajustes.Silencio; _ajustes.Guardar(); Usos.Contar(_ajustes.Silencio ? "silencio" : "avisos");
                if (_ajustes.Silencio) { _colaAvisos.Clear(); _guia?.QuitarOferta(); }
                MenuMas();
            }),
            _grabadora.Grabando ? new Mosaico("■", "Parar de grabar", "grabando…", "#FF6B6B", () => { PararGrabacion(); _menu.Hide(); })
                : new Mosaico("⏺", "Grabar partida", "para repetirla", "#FF6B6B", () => { EmpezarGrabacion(); _menu.Hide(); }),
            new Mosaico("⛳", "Tus rutas", _ajustes.MisRutas.Count == 0 ? "de tus partidas" : $"{_ajustes.MisRutas.Count} guardadas", "#C9A86A", MenuMisRutas),   // 3.9
            Objetivos.Farmeo.Actual is not null ? new Mosaico("🌾", "Vuelta hecha", $"llevas {_ajustes.FarmeoVueltas}", "#C9A86A", () => { VueltaHecha(); _menu.Hide(); }) : null,   // 4.0
            new Mosaico("✓", "Probar", "prueba guiada", "#62A4DA", () => { EmpezarPrueba(); _menu.Hide(); }),
            new Mosaico("⌂", "Abrir Alfa Wars", "la ventana", "#8BE04E", () => { _menu.Hide(); TraerVentana(); }),
            new Mosaico("⚙", "Ajustes", "del juego", "#B4C0B4", () => { _menu.Hide(); TraerVentana(); _ventana?.IrAComando("tab:Ajustes"); }),
        }.OfType<Mosaico>(), null, MenuPrincipal, Siguiendo());
    }

    /// <summary>3.9: las rutas que guardaste de tus partidas grabadas.</summary>
    private void MenuMisRutas()
    {
        _repintarMenu = MenuMisRutas;
        var l = _ajustes.MisRutas.Take(8).Select(r => new Mosaico("⛳", r.Nombre, $"{r.Paradas.Count} paradas · {r.Minutos} min", "#C9A86A", () =>
        {
            _menu!.Hide(); Ahora.Cola.Clear();
            if (Explorador.IniciarMia(r)) { Usos.Contar("ruta tuya"); Avisar($"⛳ {r.Nombre}: sigue las flechas"); } else Avisar("No se reconocen los mapas de esa ruta");
        }));
        _menu!.Pagina("Tus rutas", l, _ajustes.MisRutas.Count == 0
            ? "Graba una vuelta (Más → Grabar partida). Luego, en la ventana de Alfa Wars: Ajustes → Salud → Repetir → «Guardar como ruta tuya»."
            : null, MenuMas, Siguiendo());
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
