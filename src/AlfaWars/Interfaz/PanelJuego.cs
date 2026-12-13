using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AlfaWars.Eventos;

namespace AlfaWars.Interfaz;

/// <summary>Panel del juego 2.0: eventos, avisos en cola con historial, modo atravesable, escala, bloqueo y reglas para ocultarse.</summary>
public partial class Panel
{
    // ---------------- avisos en cola ----------------

    /// <summary>0.9.12: con hora de inicio si es de un evento (null si no): al enseñarlo se recalculan los minutos, o se tira si ya empezó.</summary>
    private readonly Queue<(string texto, DateTime? empiezaUtc)> _colaAvisos = new();
    private readonly List<(DateTime hora, string texto)> _historial = new();
    private DispatcherTimer? _relojAviso;

    /// <summary>Historial de los últimos avisos (para la pestaña Inicio y el tooltip del panel).</summary>
    public static IReadOnlyList<(DateTime hora, string texto)> Historial => _instancia?._historial ?? new();
    private static Panel? _instancia;

    private void Avisar(string texto) => Avisar(texto, null);
    private void Avisar(string texto, DateTime? empiezaUtc)
    {
        _historial.Insert(0, (DateTime.Now, texto));
        if (_historial.Count > 20) _historial.RemoveAt(_historial.Count - 1);
        Aviso.ToolTip = string.Join("\n", _historial.Select(h => $"{h.hora:HH:mm}  {h.texto}"));
        _colaAvisos.Enqueue((texto, empiezaUtc));
        if (_relojAviso is null) SiguienteAviso();
    }

    private void SiguienteAviso()
    {
        if (_colaAvisos.Count == 0) { Aviso.Visibility = Visibility.Collapsed; _relojAviso = null; return; }
        // 0.9.10: con el panel oculto (mapa abierto, combate, carga, Ctrl+Alt+O) los avisos esperan a que vuelva a verse. Antes se
        // gastaban sus 4 s sin que nadie los viera. Como mucho se guardan los 10 últimos
        // 3.3: salen en el juego, junto al cuadro pequeño, aunque el panel con todo esté cerrado
        bool enJuego = AvisosEnJuego;
        if (!IsVisible && !enJuego)
        {
            while (_colaAvisos.Count > 10) _colaAvisos.Dequeue();
            _relojAviso = null;
            if (!_esperandoVerse) { _esperandoVerse = true; IsVisibleChanged += AlVolverAVerse; }
            return;
        }
        // 0.9.12: un aviso de evento que esperó (panel oculto) sale con los minutos de ahora; si el evento ya empezó, no sale (antes
        // «Tequatl en 5 min» veinte minutos después)
        var (texto, empieza) = _colaAvisos.Dequeue();
        if (empieza is DateTime inicio)
        {
            var ahora = DateTime.UtcNow;
            if (inicio <= ahora) { SiguienteAviso(); return; }
            texto = System.Text.RegularExpressions.Regex.Replace(texto, @" en \d+ min", $" en {Math.Max(1, (int)Math.Round((inicio - ahora).TotalMinutes))} min");
        }
        Aviso.Text = texto + (_colaAvisos.Count > 0 ? $"   (+{_colaAvisos.Count})" : "");
        Aviso.Visibility = Visibility.Visible;
        if (enJuego && !IsVisible) _guia!.Aviso(Aviso.Text, TimeSpan.FromSeconds(_colaAvisos.Count > 2 ? 2 : 4));
        // Con cola, cada aviso dura menos para no quedarse atrás
        _relojAviso = new DispatcherTimer { Interval = TimeSpan.FromSeconds(_colaAvisos.Count > 2 ? 2 : 4) };
        _relojAviso.Tick += (_, _) => { _relojAviso!.Stop(); SiguienteAviso(); };
        _relojAviso.Start();
    }

    private bool _esperandoVerse;
    private void AlVolverAVerse(object s, DependencyPropertyChangedEventArgs e)
    {
        if (!IsVisible) return;
        IsVisibleChanged -= AlVolverAVerse; _esperandoVerse = false;
        if (_relojAviso is null) SiguienteAviso();
    }

    private void Sonar(bool fuerte = false)
    {
        if (!_ajustes.Sonidos) return;
        (fuerte ? System.Media.SystemSounds.Exclamation : System.Media.SystemSounds.Asterisk).Play();
    }

    // ---------------- eventos ----------------

    private readonly HashSet<string> _avisados = new();
    private DateTime _ultimosEventos;

    /// <summary>Los próximos eventos: tus favoritos o, si no tienes, los jefes del mundo. Avisa N minutos antes de un favorito.</summary>
    private string? _firmaEventos;

    private void PintarEventos()
    {
        var ahora = DateTime.UtcNow;
        if (ahora - _ultimosEventos < TimeSpan.FromSeconds(5)) return;
        _ultimosEventos = ahora;
        // 0.9.12: pasado el reinicio, lo de ayer deja de contar como hecho ya, no en la siguiente lectura de la cuenta (hasta 5 minutos:
        // antes no avisaba de un favorito justo después del reinicio y salía «✔ ya lo hiciste hoy»)
        if (AlfaWars.Estado.Cuenta is { } vieja && Api.CuentaGuardada.Caducar(vieja, ahora) is var caducada && !ReferenceEquals(caducada, vieja))
        { AlfaWars.Estado.Cuenta = caducada; AlfaWars.Estado.Avisar(); }
        bool hayFav = _ajustes.EventosFavoritos.Count > 0;
        CajaEventos.Visibility = _ajustes.PanelVerEventos && !_ajustes.PanelCompacto ? Visibility.Visible : Visibility.Collapsed;

        // Avisos de favoritos (aunque la caja esté oculta); sin favoritos no hay nada que buscar
        if (hayFav && !_ajustes.Silencio)   // 3.5: en silencio, nada que no pidas
        foreach (var o in Calendario.Proximos(ahora, (Math.Max(1, _ajustes.AvisoEventosMin) * 60 + 5) / 3600.0).Where(o => _ajustes.EventosFavoritos.Contains(o.Clave) && !Calendario.Hecho(o)))   // 0.9.10: no avisar de lo ya hecho hoy
        {
            var id = $"{o.Clave}@{o.InicioUtc:O}";
            if (o.InicioUtc <= ahora || !_avisados.Add(id)) continue;
            var donde = Calendario.Lugar(o.Fase.Chat) is { } l ? $" · {l.mapa}" : "";
            var texto = $"{Calendario.Nombre(o.Fase, _ajustes.NombresEnIngles)} en {Math.Max(1, (int)Math.Round((o.InicioUtc - ahora).TotalMinutes))} min{donde}";
            Avisar("⏰ " + texto, o.InicioUtc);
            if (_ajustes.SonidoEventos) Sonar(true);
            if (_ajustes.NotificarWindows && _bandeja is not null && (Visibility != Visibility.Visible || !JuegoDelante())) Notificar("Alfa Wars · evento", texto + (o.Fase.Chat is null ? "" : $"\nPunto de ruta: {o.Fase.Chat} (Ctrl+Alt+C lo copia)"));
        }
        ProponerEvento(ahora);
        PintarExtras();
        PintarMapa(ahora);
        if (CajaEventos.Visibility != Visibility.Visible) return;

        var grupos = Calendario.Grupos.Where(g => hayFav || g.Id is "core-wb" or "core-hwb");
        var lista = Calendario.Proximos(ahora, 3, grupos)
            .Where(o => !hayFav || _ajustes.EventosFavoritos.Contains(o.Clave))
            .Where(o => !Calendario.EsRelleno(o.Fase))
            .Where(o => !Calendario.Hecho(o) || o.EnCurso(ahora))
            .Take(3).ToList();
        TituloEventos.Text = hayFav ? "TUS EVENTOS" : "PRÓXIMOS JEFES DEL MUNDO";
        string Cuando(Ocurrencia o) => o.EnCurso(ahora) ? "ahora" : (o.InicioUtc - ahora).TotalMinutes < 60 ? $"{(int)Math.Ceiling((o.InicioUtc - ahora).TotalMinutes)} min" : o.InicioUtc.ToLocalTime().ToString("HH:mm");
        // Las filas solo se rehacen si cambia algo (antes, cada 5 s aunque fuera lo mismo)
        var firma = string.Join("|", lista.Select(o => o.Clave + Cuando(o))) + _ajustes.NombresEnIngles;
        if (firma == _firmaEventos && ListaEventos.Children.Count > 0) return;
        _firmaEventos = firma;
        ListaEventos.Children.Clear();
        foreach (var o in lista)
        {
            bool enCurso = o.EnCurso(ahora);
            var t = Cuando(o);
            var fila = new DockPanel { Margin = new Thickness(0, 1, 0, 1) };
            var cuando = new TextBlock { Text = t, Width = 48, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Textos.Pincel(enCurso ? "#8BE04E" : "#E0B04B") };
            DockPanel.SetDock(cuando, Dock.Left);
            fila.Children.Add(cuando);
            var donde = DondeEs(o);
            fila.Children.Add(new TextBlock { Text = Calendario.Nombre(o.Fase, _ajustes.NombresEnIngles) + (donde.Length > 0 ? $" · {donde}" : ""), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = o.Fase.Chat is null ? null : $"{o.Fase.Chat} (clic en la caja: pestaña Eventos)" });
            ListaEventos.Children.Add(fila);
        }
        if (lista.Count == 0) ListaEventos.Children.Add(new TextBlock { Text = "Nada en las próximas 3 horas.", FontSize = 11, Foreground = (Brush)FindResource("Tenue") });
    }

    /// <summary>Mapa del evento: el del punto de ruta, o el del grupo si es un mapa con nombre oficial; nunca «World bosses».</summary>
    internal static string DondeEs(Ocurrencia o)
    {
        if (Calendario.Lugar(o.Fase.Chat) is { } l) return l.mapa;
        var mapa = Calendario.MapaEs(o.Grupo.Nombre);
        return mapa != o.Grupo.Nombre || Calendario.MapaPorNombre(o.Grupo.Nombre) ? mapa : "";
    }

    private void Eventos_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_ventana is null || !_ventana.IsLoaded || !_ventana.IsVisible) AbrirVentana();
        _ventana?.IrAEventos();
    }

    // ---------------- secciones, escala, bloqueo ----------------

    /// <summary>Lo grande que se ve lo del juego: tu escala por la de la interfaz del juego (si lo pediste). 3.9: también el cuadro y el menú.</summary>
    private double Escala => Math.Clamp(_ajustes.PanelEscala * (_ajustes.EscalaSegunJuego ? _jugador?.EscalaUi ?? _escalaJuego : 1), 0.6, 1.9);

    private void AplicarPanel()
    {
        _instancia = this;
        var compacto = _ajustes.PanelCompacto;
        Estado.Visibility = EstadoApi.Visibility = FilaOro.Visibility = _ajustes.PanelVerEstado && !compacto ? Visibility.Visible : Visibility.Collapsed;
        CajaGuia.Visibility = _ajustes.PanelVerGuia || Explorador_Activo ? Visibility.Visible : Visibility.Collapsed;
        if (!_ajustes.PanelVerObjetivo) CajaObjetivo.Visibility = Visibility.Collapsed;
        int iEv = Cuerpo.Children.IndexOf(CajaEventos), iRef = Cuerpo.Children.IndexOf(_ajustes.EventosArriba ? CajaObjetivo : Aviso);
        if (_ajustes.EventosArriba ? iEv > iRef : iEv != iRef - 1)
        {
            Cuerpo.Children.Remove(CajaEventos);
            Cuerpo.Children.Insert(Cuerpo.Children.IndexOf(_ajustes.EventosArriba ? CajaObjetivo : Aviso), CajaEventos);
            CajaEventos.Margin = _ajustes.EventosArriba ? new Thickness(0, 0, 0, 8) : new Thickness(0, 8, 0, 0);
        }
        double e = Escala;
        _escalaJuego = _jugador?.EscalaUi ?? _escalaJuego;
        // Solo si cambia: antes se creaba una nueva cada vez y se recolocaba todo el panel
        double escalaAntes = Marco.LayoutTransform is ScaleTransform st ? st.ScaleX : 1;
        if (Math.Abs(escalaAntes - e) > 0.001) Marco.LayoutTransform = Math.Abs(e - 1) < 0.01 ? Transform.Identity : new ScaleTransform(e, e);
        // La escala agranda la ventana entera: el contenido conserva su ancho y no se aprieta
        Width = Math.Clamp(_ajustes.PanelAncho, 260, 600) * e;
        Candado.Visibility = _ajustes.PanelBloqueado ? Visibility.Visible : Visibility.Collapsed;
        Desvanecer(!IsMouseOver);
        AplicarAtravesable();
        ActualizarBandeja();
        _ultimosEventos = DateTime.MinValue;
        PintarEventos();
    }

    private static bool Explorador_Activo => Exploracion.Explorador.Activo;

    /// <summary>Si el panel quedó fuera de las pantallas (otro monitor, otra resolución), lo devuelve a la vista.</summary>
    private void MantenerEnPantalla()
    {
        if (_ajustes.PosicionPorPantalla.TryGetValue(ClavePantalla, out var pos) && pos.Length == 2) { Left = pos[0]; Top = pos[1]; }
        // Se mira si la esquina de arriba del panel (con un margen) cae en algún monitor de verdad. Antes se miraba el rectángulo
        // que envuelve a todos: con dos monitores de distinto tamaño, un hueco entre ellos contaba como «en pantalla» y el panel
        // quedaba donde nadie lo veía
        if (!EnAlgunMonitor(Left + 30, Top + 10))
        {
            PosicionInicial();
            GuardarPosicion();
        }
    }

    /// <summary>El área de trabajo (sin la barra de tareas) del monitor principal, en unidades de WPF.</summary>
    private void PosicionInicial() { Left = SystemParameters.WorkArea.Left + 40; Top = SystemParameters.WorkArea.Top + 200; }

    private double EscalaPantalla() => PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? VisualTreeHelper.GetDpi(this).DpiScaleX;

    private bool EnAlgunMonitor(double x, double y)
    {
        double e = EscalaPantalla();
        var punto = new System.Drawing.Point((int)(x * e), (int)(y * e));
        return System.Windows.Forms.Screen.AllScreens.Any(s => s.WorkingArea.Contains(punto));
    }

    /// <summary>El área de trabajo del monitor donde está el panel, en unidades de WPF.</summary>
    private Rect AreaDelMonitor()
    {
        double e = EscalaPantalla();
        var h = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var a = h == IntPtr.Zero ? System.Windows.Forms.Screen.PrimaryScreen!.WorkingArea : System.Windows.Forms.Screen.FromHandle(h).WorkingArea;
        return new Rect(a.Left / e, a.Top / e, a.Width / e, a.Height / e);
    }

    private void MenuPanel()
    {
        var m = new ContextMenu();
        MenuItem Opcion(string texto, bool marcado, Action alPulsar)
        {
            var i = new MenuItem { Header = texto, IsCheckable = true, IsChecked = marcado };
            i.Click += (_, _) => { alPulsar(); _ajustes.Guardar(); AplicarPanel(); AplicarCompacto(); PintarObjetivo(); };
            return i;
        }
        m.Items.Add(Opcion("Bloquear posición", _ajustes.PanelBloqueado, () => _ajustes.PanelBloqueado = !_ajustes.PanelBloqueado));
        m.Items.Add(Opcion("Panel atravesable: los clics pasan al juego (Ctrl+Alt+T)", _ajustes.PanelAtravesable, () => _ajustes.PanelAtravesable = !_ajustes.PanelAtravesable));
        m.Items.Add(Opcion("Modo compacto", _ajustes.PanelCompacto, () => _ajustes.PanelCompacto = !_ajustes.PanelCompacto));
        m.Items.Add(new Separator());
        m.Items.Add(Opcion("Mostrar personaje, API y oro", _ajustes.PanelVerEstado, () => _ajustes.PanelVerEstado = !_ajustes.PanelVerEstado));
        m.Items.Add(Opcion("Mostrar la meta", _ajustes.PanelVerObjetivo, () => _ajustes.PanelVerObjetivo = !_ajustes.PanelVerObjetivo));
        m.Items.Add(Opcion("Mostrar la guía y la flecha", _ajustes.PanelVerGuia, () => _ajustes.PanelVerGuia = !_ajustes.PanelVerGuia));
        m.Items.Add(Opcion("Mostrar los próximos eventos", _ajustes.PanelVerEventos, () => _ajustes.PanelVerEventos = !_ajustes.PanelVerEventos));
        m.Items.Add(Opcion("Mostrar la Bóveda del Brujo", _ajustes.PanelVerBoveda, () => _ajustes.PanelVerBoveda = !_ajustes.PanelVerBoveda));
        m.Items.Add(Opcion("Mostrar «en este mapa» y los fractales del día", _ajustes.PanelVerMapa, () => _ajustes.PanelVerMapa = !_ajustes.PanelVerMapa));
        m.Items.Add(Opcion("Mostrar mis pendientes", _ajustes.PanelVerPendientes, () => _ajustes.PanelVerPendientes = !_ajustes.PanelVerPendientes));
        m.Items.Add(Opcion("Mostrar el tiempo de sesión", _ajustes.PanelVerSesion, () => _ajustes.PanelVerSesion = !_ajustes.PanelVerSesion));
        m.Items.Add(Opcion("Eventos arriba del todo", _ajustes.EventosArriba, () => _ajustes.EventosArriba = !_ajustes.EventosArriba));
        m.Items.Add(new Separator());
        m.Items.Add(MenuPerfiles());
        m.Items.Add(new Separator());
        var tam = new MenuItem { Header = "Tamaño" };
        foreach (var (n, v) in new[] { ("80 %", 0.8), ("90 %", 0.9), ("100 %", 1.0), ("115 %", 1.15), ("130 %", 1.3), ("150 %", 1.5) })
            tam.Items.Add(Opcion(n, Math.Abs(_ajustes.PanelEscala - v) < 0.01, () => _ajustes.PanelEscala = v));
        m.Items.Add(tam);
        var ancho = new MenuItem { Header = "Ancho" };
        foreach (var v in new[] { 280.0, 320, 360, 420, 480 })
            ancho.Items.Add(Opcion($"{v:0} px", Math.Abs(_ajustes.PanelAncho - v) < 1, () => _ajustes.PanelAncho = v));
        m.Items.Add(ancho);
        var esquina = new MenuItem { Header = "Llevar a una esquina" };
        foreach (var (n, h, vv) in new[] { ("Arriba a la izquierda", 0, 0), ("Arriba a la derecha", 1, 0), ("Abajo a la izquierda", 0, 1), ("Abajo a la derecha", 1, 1) })
        {
            var i = new MenuItem { Header = n };
            i.Click += (_, _) => AEsquina(h == 1, vv == 1);
            esquina.Items.Add(i);
        }
        m.Items.Add(esquina);
        m.Items.Add(Opcion("Más transparente si el ratón no está encima", _ajustes.PanelDesvanecer, () => _ajustes.PanelDesvanecer = !_ajustes.PanelDesvanecer));
        m.Items.Add(Opcion("Ocultar si Guild Wars 2 no está en primer plano", _ajustes.OcultarSinJuego, () => _ajustes.OcultarSinJuego = !_ajustes.OcultarSinJuego));
        m.Items.Add(Opcion("Ocultar en combate", _ajustes.OcultarEnCombate, () => _ajustes.OcultarEnCombate = !_ajustes.OcultarEnCombate));
        m.Items.Add(Opcion("Ocultar con el mapa abierto", _ajustes.OcultarConMapa, () => _ajustes.OcultarConMapa = !_ajustes.OcultarConMapa));
        m.Items.Add(Opcion("Ocultar en las pantallas de carga", _ajustes.OcultarCargando, () => _ajustes.OcultarCargando = !_ajustes.OcultarCargando));
        m.Items.Add(Opcion("Tamaño según la interfaz del juego", _ajustes.EscalaSegunJuego, () => _ajustes.EscalaSegunJuego = !_ajustes.EscalaSegunJuego));
        m.Items.Add(Opcion("Sonidos", _ajustes.Sonidos, () => _ajustes.Sonidos = !_ajustes.Sonidos));
        m.Items.Add(Opcion("Sonido en los avisos de eventos", _ajustes.SonidoEventos, () => _ajustes.SonidoEventos = !_ajustes.SonidoEventos));
        m.Items.Add(Opcion("Notificación de Windows si el juego no está delante", _ajustes.NotificarWindows, () => _ajustes.NotificarWindows = !_ajustes.NotificarWindows));
        m.Items.Add(new Separator());
        var hist = new MenuItem { Header = "Últimos avisos" };
        foreach (var (hora, texto) in _historial.Take(10)) hist.Items.Add(new MenuItem { Header = $"{hora:HH:mm}  {texto}", IsEnabled = false });
        if (_historial.Count == 0) hist.Items.Add(new MenuItem { Header = "(ninguno todavía)", IsEnabled = false });
        m.Items.Add(hist);
        var centrar = new MenuItem { Header = "Volver a la posición inicial" };
        centrar.Click += (_, _) => { PosicionInicial(); GuardarPosicion(); };   // en el monitor principal, siempre visible
        m.Items.Add(centrar);
        m.Items.Add(new Separator());
        var salir = new MenuItem { Header = "Salir de Alfa Wars" };   // 0.9.15: antes solo desde la bandeja o con Mayús + ✕
        salir.Click += (_, _) => Application.Current.Shutdown();
        m.Items.Add(salir);
        Cabecera.ContextMenu = m;
        m.IsOpen = true;
    }

    // ---------------- 0.3.1: extras, perfiles, posición, bandeja ----------------

    private static readonly DateTime InicioSesion = DateTime.UtcNow;   // 0.9.12: UTC (con el cambio de hora salía una hora de menos)

    /// <summary>Tiempo de sesión, Bóveda del Brujo y pendientes del día (cada 5 s).</summary>
    private void PintarExtras()
    {
        bool compacto = _ajustes.PanelCompacto;
        var c = AlfaWars.Estado.Cuenta;
        LineaSesion.Visibility = _ajustes.PanelVerSesion && !compacto ? Visibility.Visible : Visibility.Collapsed;
        BotonGrabar.IsEnabled = _jugador is not null;
        ActualizarBandeja();   // oro y reinicio al pasar el ratón por el icono
        // 1.1: con una sesión de farmeo en marcha, su balance y el oro por hora (se calcula con cada lectura de la cuenta)
        if (Comercio.Sesiones.Activa is { } farmeo)
        {
            var b = Comercio.Sesiones.Ultimo;
            string Sg(long v) => (v >= 0 ? "+" : "−") + Objetivos.GeneradorRuta.Moneda(Math.Abs(v));
            LineaSesion.Text = $"⏱ {Datos.Privacidad.Texto(farmeo.Nombre)} · {AlfaWars.Estado.Duracion(farmeo.Duracion)}"   // 1.9: el nombre lo escribes tú
                + (b is null ? " · calculando…" : $" · {Sg(b.Total)}" + (b.PorHora is long ph ? $" ({Sg(ph)}/h)" : ""));
        }
        else
        LineaSesion.Text = (DateTime.UtcNow - InicioSesion < TimeSpan.FromMinutes(1) ? "⏱ Sesión recién empezada" : $"⏱ Sesión {AlfaWars.Estado.Duracion(DateTime.UtcNow - InicioSesion)}")
            + (Comercio.Avisos.OroSesion is long s && s != 0 ? $" · {(s > 0 ? "+" : "−")}{Objetivos.GeneradorRuta.Moneda(Math.Abs(s))}" : "");
        if (_ajustes.ArchivoObs) EscribirObs();
        PintarPlanPanel();
        LineaBoveda.Text = TextoBoveda(c?.BovedaDiaria, c?.BovedaSemanal, AlfaWars.Estado.Reinicios().semanal);
        LineaBoveda.Visibility = _ajustes.PanelVerBoveda && !compacto && LineaBoveda.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        var pendientes = _ajustes.PanelVerPendientes && !compacto ? _ajustes.Pendientes.Where(p => !p.Hecho).Take(3).ToList() : new();
        var firma = string.Join("\n", pendientes.Select(p => p.Texto));
        if (firma == _firmaPendientes && CajaPendientes.Children.Count == pendientes.Count) return;
        _firmaPendientes = firma;
        CajaPendientes.Children.Clear();
        foreach (var p in pendientes)
            {
                var chk = new System.Windows.Controls.CheckBox { Content = Datos.Privacidad.Texto(p.Texto), FontSize = 11, Foreground = (Brush)FindResource("Texto"), Margin = new Thickness(0, 1, 0, 1), ToolTip = "Márcalo cuando lo hagas" };
                var pend = p;
                chk.Click += (_, _) => { pend.Hecho = true; _ajustes.Guardar(); _ultimosEventos = DateTime.MinValue; PintarEventos(); };
                CajaPendientes.Children.Add(chk);
            }
    }

    private string? _firmaPendientes;

    /// <summary>1.3: obs.txt con la sesión, el próximo favorito (o meta) y «en este mapa», para una fuente de texto de OBS.</summary>
    private void EscribirObs()
    {
        var ahora = DateTime.UtcNow;
        var lineas = new List<string> { LineaSesion.Text };
        var o = Calendario.Proximos(ahora, 3).Where(x => _ajustes.EventosFavoritos.Contains(x.Clave) && x.FinUtc > ahora).FirstOrDefault()
             ?? Calendario.Proximos(ahora, 3).FirstOrDefault(x => !Calendario.EsRelleno(x.Fase) && x.InicioUtc > ahora);
        if (o is not null)
            lineas.Add($"⏰ {Calendario.Nombre(o.Fase, _ajustes.NombresEnIngles)} · " + (o.EnCurso(ahora) ? "ahora" : $"en {Math.Max(1, (int)Math.Round((o.InicioUtc - ahora).TotalMinutes))} min"));
        if (CajaMapa.Visibility == Visibility.Visible) lineas.Add(TituloMapa.Text);
        Datos.Obs.Escribir(Datos.Privacidad.Texto(string.Join(Environment.NewLine, lineas)));
    }

    internal static string TextoBoveda(Api.Boveda? diaria, Api.Boveda? semanal, TimeSpan? faltaSemanal = null)
    {
        if (diaria is null && semanal is null) return "";
        // Lo mismo que la ventana principal: avance hacia el premio de la Bóveda (no el número de tareas visibles)
        string Uno(string n, Api.Boveda b) => b.MetaReclamada ? $"{n} ✔" : $"{n} {b.MetaActual}/{b.MetaTotal}"
            // 0.9.4: la semanal a medias con menos de un día: que se vea en el juego, no solo en la ventana
            + (n == "semanal" && b.MetaActual < b.MetaTotal && faltaSemanal is { } f && f <= TimeSpan.FromHours(24) ? $" (acaba en {Datos.PlanDeHoy.Duracion(f)})" : "");
        return "✦ Bóveda: " + string.Join(" · ", new[] { diaria is null ? null : Uno("diaria", diaria), semanal is null ? null : Uno("semanal", semanal) }.Where(x => x is not null));
    }

    internal static string TipoMapa(uint tipo) => tipo switch
    {
        2 or 6 or 8 => " · JcJ", 4 => " · instancia", 9 or 10 or 11 or 12 or 13 or 14 or 15 or 18 => " · McM", 7 => " · tutorial", _ => "",
    };

    internal static string Montura(byte m) => m switch
    {
        1 => " · 🐾 chacal", 2 => " · 🐾 grifo", 3 => " · 🐾 saltarín", 4 => " · 🐾 deslizador", 5 => " · 🐾 raptor",
        6 => " · 🐾 escarabajo", 7 => " · 🐾 garra de guerra", 8 => " · 🐾 escamacielo", 9 => " · ⛵ esquife", 10 => " · 🐾 tortuga de asedio", _ => "",
    };

    private DateTime _planCalculado = DateTime.MinValue;

    /// <summary>1.6: lo siguiente de tu plan de hoy (las 2 primeras cosas), cada 30 s. Solo lo enseña: el clic abre Inicio.</summary>
    private void PintarPlanPanel()
    {
        if (!_ajustes.PanelVerPlan || _ajustes.PanelCompacto) { LineaPlan.Visibility = Visibility.Collapsed; _planCalculado = DateTime.MinValue; return; }
        if (DateTime.UtcNow - _planCalculado < TimeSpan.FromSeconds(30)) return;
        _planCalculado = DateTime.UtcNow;
        try
        {
            var tareas = Planificador.Tareas(null, 2, out _, out _, soloCalculadas: true);
            // Lo escrito por ti (rutina, pendientes) puede llevar nombres de personajes: en directo, sin ellos
            LineaPlan.Text = tareas.Count == 0 ? "" : "▸ " + Datos.Privacidad.Texto(string.Join("  ·  ", tareas.Select(t => t.Titulo)));
            LineaPlan.Visibility = tareas.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }
        catch (Exception ex) { Api.Registro.Escribir("Plan en el panel: " + ex.Message); LineaPlan.Visibility = Visibility.Collapsed; }
    }

    private void Plan_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_ventana is null || !_ventana.IsLoaded || !_ventana.IsVisible) AbrirVentana();
        _ventana?.IrAComando("tab:Inicio");
    }

    private void Hoy_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_ventana is null || !_ventana.IsLoaded || !_ventana.IsVisible) AbrirVentana();
        _ventana?.IrAHoy();
    }

    private void Desvanecer(bool fuera)
    {
        if (_ocultoPorUsuario && Opacity == 0) return;   // 3.1: con el menú cerrado no se ve (antes asomaba al arrancar)
        Opacity = _ajustes.PanelDesvanecer && fuera ? Math.Max(0.25, _ajustes.Opacidad * 0.45) : _ajustes.Opacidad;
    }

    private static string ClavePantalla => $"{SystemParameters.VirtualScreenWidth:0}x{SystemParameters.VirtualScreenHeight:0}";

    /// <summary>Guarda la posición, también por resolución (si cambias de monitor, cada uno recuerda la suya).</summary>
    private void GuardarPosicion()
    {
        _ajustes.PanelX = Left; _ajustes.PanelY = Top;
        _ajustes.PosicionPorPantalla[ClavePantalla] = new[] { Left, Top };
        _ajustes.Guardar();
    }

    /// <summary>
    /// 0.9.10: si el panel crece (un aviso, la oferta de explorar, más eventos) y se sale por abajo, sube lo justo. Antes, puesto
    /// abajo, se cortaba. No se guarda: es solo para que se vea.
    /// </summary>
    private void NoSalirsePorAbajo()
    {
        var a = AreaDelMonitor();
        if (Top + ActualHeight > a.Bottom) Top = Math.Max(a.Top, a.Bottom - ActualHeight - 4);
    }

    private void AEsquina(bool derecha, bool abajo)
    {
        // En el monitor donde está el panel (antes, siempre en el principal aunque jugaras en otro)
        var a = AreaDelMonitor();
        UpdateLayout();
        Left = derecha ? a.Right - ActualWidth - 12 : a.Left + 12;
        Top = abajo ? a.Bottom - ActualHeight - 12 : a.Top + 12;
        GuardarPosicion();
    }

    private MenuItem MenuPerfiles()
    {
        _ajustes.PerfilesIniciales();
        var m = new MenuItem { Header = "Perfiles" + (_ajustes.PerfilActivo is string pa ? $" ({pa})" : "") };
        foreach (var nombre in _ajustes.Perfiles.Keys.ToList())
        {
            var i = new MenuItem { Header = nombre, IsCheckable = true, IsChecked = _ajustes.PerfilActivo == nombre };
            i.Click += (_, _) => UsarPerfil(nombre);
            m.Items.Add(i);
        }
        m.Items.Add(new Separator());
        var guardar = new MenuItem { Header = "Guardar lo actual como «Mío»" };
        guardar.Click += (_, _) =>
        {
            // Si ya había uno, se pregunta antes de pisarlo (antes se reemplazaba sin decir nada)
            if (_ajustes.Perfiles.ContainsKey("Mío") && MessageBox.Show("Ya tienes un perfil «Mío». ¿Reemplazarlo por lo que ves ahora en el panel?", "Alfa Wars",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            _ajustes.Perfiles["Mío"] = _ajustes.PerfilActual(); _ajustes.PerfilActivo = "Mío"; _ajustes.Guardar(); Avisar("✔ Perfil «Mío» guardado");
        };
        m.Items.Add(guardar);
        var auto = new MenuItem { Header = "Perfil automático en JcJ y McM" };
        foreach (var n in new string?[] { null }.Concat(_ajustes.Perfiles.Keys))
        {
            var i = new MenuItem { Header = n ?? "Ninguno", IsCheckable = true, IsChecked = _ajustes.PerfilCompetitivo == n };
            i.Click += (_, _) => { _ajustes.PerfilCompetitivo = n; _ajustes.Guardar(); _competitivoAntes = null; };
            auto.Items.Add(i);
        }
        m.Items.Add(auto);
        if (_ajustes.PerfilActivo is string activo && _ajustes.Perfiles.ContainsKey(activo))
        {
            var sobre = new MenuItem { Header = $"Actualizar «{activo}» con lo actual" };
            sobre.Click += (_, _) => { _ajustes.Perfiles[activo] = _ajustes.PerfilActual(); _ajustes.Guardar(); Avisar($"✔ Perfil «{activo}» actualizado"); };
            m.Items.Add(sobre);
        }
        return m;
    }

    private void UsarPerfil(string nombre)
    {
        if (!_ajustes.Perfiles.TryGetValue(nombre, out var p)) return;
        _ajustes.AplicarPerfil(p);
        _ajustes.PerfilActivo = nombre;
        _ajustes.Guardar();
        AlfaWars.Estado.Avisar();
        Avisar($"Perfil «{nombre}»");
    }

    /// <summary>Ctrl+Alt+C: copia el punto de ruta del próximo favorito (o del próximo jefe que te falta).</summary>
    private void CopiarProximo()
    {
        var ahora = DateTime.UtcNow;
        var o = Calendario.Proximos(ahora, 6).Where(x => _ajustes.EventosFavoritos.Contains(x.Clave) && x.Fase.Chat is not null && x.FinUtc > ahora.AddMinutes(1)).FirstOrDefault()
             ?? Calendario.Tren(ahora).FirstOrDefault(x => x.Fase.Chat is not null);
        if (o?.Fase.Chat is not string chat) { Avisar("No hay un próximo evento con punto de ruta"); return; }
        var nombre = Calendario.Nombre(o.Fase, _ajustes.NombresEnIngles);
        if (!Textos.Copiar(chat)) { Avisar("No se pudo copiar: otro programa está usando el portapapeles"); return; }
        AvisarCopiado($"{nombre}: " + Textos.ComoPegar(chat, Calendario.Lugar(chat)?.punto));   // 3.7: con el juego delante, en su cuadro
    }

    // ---- icono de la bandeja ----

    private System.Windows.Forms.NotifyIcon? _bandeja;

    /// <summary>El panel abierto (para quitar el icono de la bandeja si la app se cae).</summary>
    internal static Panel? Abierto { get; private set; }

    /// <summary>Quita el icono de la bandeja ya (al cerrarse por un error, para que no quede un icono fantasma).</summary>
    internal void QuitarBandeja() { try { if (_bandeja is { } b) { b.Visible = false; b.Dispose(); _bandeja = null; } } catch { } }
    private System.Windows.Forms.ToolStripMenuItem? _bandejaAtravesable, _bandejaPanel;

    private void CrearBandeja()
    {
        if (!_ajustes.IconoBandeja || _bandeja is not null) return;
        try
        {
            var icono = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? "") ?? System.Drawing.SystemIcons.Application;
            _bandeja = new System.Windows.Forms.NotifyIcon { Icon = icono, Text = "Alfa Wars", Visible = true };
            Abierto = this;
            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add("Abrir Alfa Wars (Ctrl+Alt+A)", null, (_, _) => Dispatcher.Invoke(TraerVentana));
            _bandejaPanel = new System.Windows.Forms.ToolStripMenuItem("Menú dentro del juego (Ctrl+Alt+O)", null, (_, _) => Dispatcher.Invoke(AlternarMenu)) { CheckOnClick = false };
            menu.Items.Add(_bandejaPanel);
            _bandejaAtravesable = new System.Windows.Forms.ToolStripMenuItem("Panel atravesable (Ctrl+Alt+T)", null, (_, _) => Dispatcher.Invoke(CambiarAtravesable));
            if (_ajustes.AtajosTodos && !_ocultoPorUsuario) menu.Items.Add(_bandejaAtravesable);   // 3.5: el panel viejo ya no se ofrece
            var perfiles = new System.Windows.Forms.ToolStripMenuItem("Perfil del panel");
            perfiles.DropDownOpening += (_, _) =>
            {
                perfiles.DropDownItems.Clear();
                _ajustes.PerfilesIniciales();
                foreach (var n in _ajustes.Perfiles.Keys.ToList())
                    perfiles.DropDownItems.Add(new System.Windows.Forms.ToolStripMenuItem(n, null, (_, _) => Dispatcher.Invoke(() => UsarPerfil(n))) { Checked = _ajustes.PerfilActivo == n });
            };
            perfiles.DropDownItems.Add("…");
            if (!_ocultoPorUsuario) menu.Items.Add(perfiles);
            menu.Items.Add("Eventos", null, (_, _) => Dispatcher.Invoke(() => Eventos_Click(this, null!)));
            menu.Items.Add("Oro", null, (_, _) => Dispatcher.Invoke(() => { TraerVentana(); _ventana?.IrAOro(); }));
            menu.Items.Add("Copiar el punto de ruta del próximo evento (Ctrl+Alt+C)", null, (_, _) => Dispatcher.Invoke(CopiarProximo));
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("Salir", null, (_, _) => Dispatcher.Invoke(() => Application.Current.Shutdown()));
            _bandeja.ContextMenuStrip = menu;
            _bandeja.DoubleClick += (_, _) => Dispatcher.Invoke(TraerVentana);
            ActualizarBandeja();
        }
        catch (Exception ex) { Api.Registro.Escribir("Bandeja: " + ex.Message); _bandeja = null; }
    }

    /// <summary>Texto del icono de la bandeja (Windows corta a 63 caracteres): estado del panel, oro y reinicio diario.</summary>
    internal static string TextoBandeja(bool atravesable, bool oculto, long? oro, TimeSpan reinicio)
    {
        var partes = new List<string> { "Alfa Wars" + (oculto ? " (panel oculto)" : atravesable ? " (atravesable)" : "") };
        if (oro is long o) partes.Add(Objetivos.GeneradorRuta.Moneda(o));
        partes.Add("reinicio en " + AlfaWars.Estado.Duracion(reinicio));
        var t = string.Join(" · ", partes);
        return t.Length <= 63 ? t : t[..63];
    }

    /// <summary>
    /// 0.9.15: Ctrl+Alt+O. Si el panel no se ve porque se oculta solo (mapa abierto, carga, el juego detrás), no se esconde del todo:
    /// se dice por qué no se ve. Antes, pulsarlo para «traerlo» lo dejaba oculto para siempre sin decir nada.
    /// </summary>
    /// <summary>3.1: abre o cierra el menú del lobo (clic en el lobo, Ctrl+Alt+O o la bandeja). Se abre debajo del lobo.</summary>
    private void AlternarPanelAqui()
    {
        if (_ocultoPorUsuario && _jugador is null)
        {
            Notificar("Alfa Wars", "El menú de Alfa Wars se abre dentro del juego, con el lobo de arriba a la izquierda. Abre Guild Wars 2 (en «Ventana a pantalla completa») y lo verás.");
            return;
        }
        _ocultoPorUsuario = !_ocultoPorUsuario;
        if (!_ocultoPorUsuario && _superposicion?.Lobo is { } lobo)
        {
            Left = lobo.X;
            Top = lobo.Bottom + 6;
        }
        ActualizarBandeja();
        Actualizar();
    }

    public static void AlternarPanel() => _instancia?.AlternarMenu();

    private static bool _avisadoCierre;
    /// <summary>0.9.15: la primera vez que cierras la ventana, se dice que Alfa Wars sigue abierto y cómo salir.</summary>
    public static void AlCerrarVentana()
    {
        if (_avisadoCierre || _instancia is null || Application.Current is null || Application.Current.Dispatcher.HasShutdownStarted) return;
        var panel = _instancia;
        // 0.9.16: después, cuando la ventana ya se cerró: si es que Alfa Wars se está cerrando entero, para entonces ya no sale
        panel.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, () =>
        {
            if (_avisadoCierre || !panel.IsLoaded || Application.Current is null || Application.Current.Dispatcher.HasShutdownStarted) return;
            if (panel._bandeja is null && !panel.IsVisible) return;   // 1.0: sin icono y con el panel oculto no se vería: se deja para otra vez
            _avisadoCierre = true;
            // 0.9.17: sin icono en la bandeja, se sale desde el menú del panel
            panel.Notificar("Alfa Wars sigue abierto", "Ctrl+Alt+A vuelve a abrir la ventana. Para salir: " + (panel._bandeja is null ? "clic derecho en el título del panel → Salir de Alfa Wars." : "icono junto al reloj (en ^) → Salir."));
        });
    }

    private void ActualizarBandeja()
    {
        if (_bandeja is null) return;
        if (_bandejaAtravesable is not null) _bandejaAtravesable.Checked = _ajustes.PanelAtravesable;
        var texto = TextoBandeja(_ajustes.PanelAtravesable, _ocultoPorUsuario, AlfaWars.Estado.Cuenta?.Oro, AlfaWars.Estado.Reinicios().diario);
        if (_bandeja.Text != texto) _bandeja.Text = texto;   // solo si cambia (se mira cada 5 s)
    }

    /// <summary>Notificación de Windows (globo de la bandeja). Si no hay icono, solo queda el aviso del panel.</summary>
    private void Notificar(string titulo, string texto)
    {
        // 0.9.16: sin icono en la bandeja, el aviso sale en el panel (antes no salía nada)
        if (_bandeja is null) { Avisar(texto); return; }
        try { _bandeja.ShowBalloonTip(6000, titulo, texto, System.Windows.Forms.ToolTipIcon.Info); }
        catch (Exception ex) { Api.Registro.Escribir("Notificación: " + ex.Message); }
    }

    // ---------------- 0.3.2: lo que el juego cuenta ----------------

    private double _escalaJuego = 1;
    private bool? _competitivoAntes;
    private bool _chatAntes;

    /// <summary>Reacciona a cambios del juego: tamaño de la interfaz, modo competitivo y chat abierto.</summary>
    private void RevisarJuego()
    {
        var j = _jugador;
        // Si el juego se cierra (o carga) con el chat abierto, los atajos se vuelven a activar: antes se quedaban apagados
        // hasta volver a jugar, y Ctrl+Alt+O no servía para recuperar el panel
        if (j is null) { if (!_atajosActivos && _chatAntes) { _chatAntes = false; ActivarAtajos(true); } return; }
        if (_ajustes.EscalaSegunJuego && Math.Abs(j.EscalaUi - _escalaJuego) > 0.01) AplicarPanel();

        // Mientras escribes en el chat del juego, los atajos se sueltan: así nunca te roban una tecla
        if (j.EscribiendoChat != _chatAntes) { _chatAntes = j.EscribiendoChat; ActivarAtajos(!j.EscribiendoChat); }

        // Perfil automático en PvP / McM
        bool comp = EsCompetitivo(j);
        if (_competitivoAntes == comp) return;
        _competitivoAntes = comp;
        // 0.9.10: tu perfil de antes se guarda en disco. Antes estaba solo en memoria: si cerrabas el juego o Alfa Wars en McM, al
        // volver el perfil de PvP se quedaba como el normal para siempre. Y se devuelve aunque luego quitaras el perfil automático
        if (comp)
        {
            if (_ajustes.PerfilCompetitivo is not string nombre || !_ajustes.Perfiles.TryGetValue(nombre, out var perfil)) return;
            if (_ajustes.PerfilAntesCompetitivo is null)   // si ya hay uno (cerraste en McM y vuelves a McM), es ese el bueno
            { _ajustes.PerfilAntesCompetitivo = _ajustes.PerfilActual(); _ajustes.PerfilActivoAntesCompetitivo = _ajustes.PerfilActivo; }
            _ajustes.AplicarPerfil(perfil); _ajustes.PerfilActivo = nombre; _ajustes.Guardar();
            AlfaWars.Estado.Avisar(); Avisar($"⚔ Modo competitivo: perfil «{nombre}»");
        }
        else if (_ajustes.PerfilAntesCompetitivo is { } antes)
        {
            _ajustes.AplicarPerfil(antes); _ajustes.PerfilActivo = _ajustes.PerfilActivoAntesCompetitivo;
            _ajustes.PerfilAntesCompetitivo = null; _ajustes.PerfilActivoAntesCompetitivo = null; _ajustes.Guardar();
            AlfaWars.Estado.Avisar(); Avisar("🌿 De vuelta al mundo abierto: tu perfil de antes");
        }
    }

    internal static bool EsCompetitivo(Juego.EstadoJugador j) => j.Competitivo || j.MapaTipo is 2 or 6 or 8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 or 18;

    // ---- atajos que respetan tu teclado ----

    internal static readonly (int id, uint vk, string tecla)[] Atajos =
    {
        (1, 0x41, "A"), (2, 0x4F, "O"), (3, 0x27, "→"), (4, 0x25, "←"), (5, 0x48, "H"), (6, 0x4A, "J"),
        (7, 0x52, "R"), (8, 0x47, "G"), (9, 0x54, "T"), (10, 0x45, "E"), (11, 0x43, "C"),
    };

    /// <summary>3.5: de los 11, solo se usan Ctrl+Alt+A (ventana), O (menú) y C (copiar el punto de ruta); el resto si lo activas en Ajustes.</summary>
    internal static bool AtajoBasico(string tecla) => tecla is "A" or "O" or "C";
    private bool Usar((int id, uint vk, string tecla) a) => AtajoBasico(a.tecla) || _ajustes.AtajosTodos;
    internal void ReactivarAtajos() { ActivarAtajos(false); ActivarAtajos(true); }

    private readonly HashSet<int> _atajosChocan = new();
    private readonly HashSet<int> _atajosOcupados = new();
    private bool _atajosActivos;

    [DllImport("user32.dll")] private static extern IntPtr GetKeyboardLayout(uint hilo);
    [DllImport("user32.dll")] private static extern uint MapVirtualKeyEx(uint code, uint tipo, IntPtr layout);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ToUnicodeEx(uint vk, uint scan, byte[] estado, [Out] char[] buffer, int tam, uint flags, IntPtr layout);

    /// <summary>
    /// En los teclados españoles y latinos AltGr = Ctrl+Alt: si Ctrl+Alt+tecla escribe un carácter (€, @…),
    /// registrar ese atajo se lo robaría a todos los programas. Se comprueba con la distribución de teclado actual.
    /// </summary>
    internal static bool EscribeCaracter(uint vk, IntPtr layout)
    {
        var estado = new byte[256];
        estado[0x11] = 0x80; estado[0x12] = 0x80;   // Ctrl y Alt pulsadas
        estado[0xA2] = 0x80; estado[0xA5] = 0x80;   // Ctrl izquierdo y Alt derecho (AltGr)
        var buf = new char[8];
        uint scan = MapVirtualKeyEx(vk, 0, layout);
        int n = ToUnicodeEx(vk, scan, estado, buf, buf.Length, 0x4, layout);   // 0x4: no tocar el estado del teclado
        return n > 0 && !char.IsControl(buf[0]);
    }

    private void ActivarAtajos(bool activar)
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h == IntPtr.Zero || activar == _atajosActivos) return;
        _atajosActivos = activar;
        if (!activar) { foreach (var a in Atajos) UnregisterHotKey(h, a.id); return; }
        // La distribución del teclado de la ventana activa (normalmente el juego); si no hay, la nuestra
        uint hilo = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        var layout = GetKeyboardLayout(hilo);
        if (layout == IntPtr.Zero) layout = GetKeyboardLayout(0);
        _atajosChocan.Clear(); _atajosOcupados.Clear();
        foreach (var a in Atajos.Where(Usar))
        {
            if (EscribeCaracter(a.vk, layout)) { _atajosChocan.Add(a.id); continue; }
            if (!RegisterHotKey(h, a.id, CtrlAlt, a.vk)) _atajosOcupados.Add(a.id);   // otro programa ya lo usa
        }
    }

    // ---------------- atravesable ----------------

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr h, int i, int v);
    private const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x08000000;

    private void AplicarAtravesable()
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h == IntPtr.Zero) return;
        int estilo = GetWindowLong(h, GWL_EXSTYLE) | WS_EX_NOACTIVATE;   // el panel nunca roba el foco al juego
        estilo = _ajustes.PanelAtravesable ? estilo | WS_EX_TRANSPARENT | WS_EX_LAYERED : estilo & ~WS_EX_TRANSPARENT;
        SetWindowLong(h, GWL_EXSTYLE, estilo);
        Marco.BorderBrush = _ajustes.PanelAtravesable ? Textos.Pincel("#4BC0C0") : (Brush)FindResource("Borde");
    }

    private void CambiarAtravesable()
    {
        _ajustes.PanelAtravesable = !_ajustes.PanelAtravesable;
        _ajustes.Guardar();
        AplicarAtravesable();
        ActualizarBandeja();
        Avisar(_ajustes.PanelAtravesable ? "👻 Panel atravesable: Ctrl+Alt+T o el icono de la bandeja para volver a usarlo" : "✋ Panel normal: ya puedes hacer clic en él");
    }

    // ---------------- ¿está el juego delante? ----------------

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    private uint _pidVisto;
    private bool _pidEsJuego;
    private static readonly uint PidPropio = (uint)Environment.ProcessId;

    /// <summary>True si la ventana activa es Guild Wars 2 o la propia Alfa Wars.</summary>
    internal bool JuegoDelante()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
        if (pid == PidPropio) return true;
        // El juego publica su número de proceso y si tiene el foco: es lo más fiable (sirve aunque el exe tenga otro nombre)
        if (_jugador is { ProcesoId: > 0 } j) return pid == j.ProcesoId || j.JuegoConFoco;
        if (pid != _pidVisto)
        {
            _pidVisto = pid;
            try { using var p = Process.GetProcessById((int)pid); _pidEsJuego = EsProcesoJuego(p.ProcessName); }
            catch { _pidEsJuego = false; }
        }
        return _pidEsJuego;
    }

    internal static bool EsProcesoJuego(string nombre) => nombre.StartsWith("Gw2", StringComparison.OrdinalIgnoreCase);

    /// <summary>Reglas para ocultar el panel (todas opcionales salvo Ctrl+Alt+O).</summary>
    internal static bool DebeOcultarse(Guias.Progreso a, bool ocultoPorUsuario, Juego.EstadoJugador? j, bool juegoDelante, bool cargando = false) =>
        ocultoPorUsuario
        || (a.OcultarCargando && cargando)
        || (a.OcultarConMapa && j?.MapaAbierto == true)
        || (a.OcultarEnCombate && j?.EnCombate == true)
        || (a.OcultarSinJuego && j is not null && !juegoDelante);
}
