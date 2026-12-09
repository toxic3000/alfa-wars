using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using AlfaWars.Exploracion;
using AlfaWars.Juego;

namespace AlfaWars.Interfaz;

/// <summary>
/// 3.1: Alfa Wars dentro del juego, como Blish HUD o TacO: ventanas transparentes encima de Guild Wars 2 (hace falta el modo
/// «Ventana a pantalla completa» del juego). El lobo junto a los iconos de arriba a la izquierda abre el menú (el panel) y una capa
/// que no recibe clics pinta la ruta de tu guía sobre el mapa grande y el minimapa. Nada se inyecta ni se automatiza: solo se lee
/// lo que el juego publica (MumbleLink) y se dibuja encima.
/// </summary>
public sealed class Superposicion
{
    private readonly IconoLobo _lobo;
    private readonly CapaRuta _capa;
    private IntPtr _ventanaJuego;
    private uint _pidJuego;

    private readonly CapaCalibrar _calibrar = new();
    private readonly Bocadillo _bocadillo = new();
    private DateTime _calibrarHasta = DateTime.MinValue;
    private Action<string, double?>? _alCalibrar;
    private EstadoJugador? _ultimo;
    private Rect _areaPx;
    /// <summary>La zona del juego en la pantalla, en píxeles.</summary>
    internal Rect AreaPx => _areaPx;
    private double EscalaWindows => (PresentationSource.FromVisual(_lobo) ?? PresentationSource.FromVisual(Application.Current.MainWindow))?.CompositionTarget?.TransformToDevice.M11 ?? 1;

    private readonly CapaCamino _camino;

    public Superposicion(Action alPulsarLobo, Func<EstadoJugador?> leerCamara)
    {
        _camino = new CapaCamino(leerCamara);
        _lobo = new IconoLobo(alPulsarLobo);
        _capa = new CapaRuta();
    }

    [StructLayout(LayoutKind.Sequential)] private struct PUNTO { public int X, Y; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out PUNTO p);

    /// <summary>
    /// 3.2: Ctrl+Alt+C mientras calibras: «mi personaje está donde tengo el ratón». Solo se lee dónde está el cursor (nada se
    /// mueve ni se pulsa en el juego); la capa deja pasar el ratón, así que puedes arrastrar el mapa antes.
    /// </summary>
    public void ConfirmarCalibrar()
    {
        if (!Calibrando) return;
        if (_ultimo is not { MapaAbierto: true } j) { _alCalibrar?.Invoke("Abre el mapa grande del juego (M) y vuelve a pulsar Ctrl+Alt+C con el ratón encima de tu personaje.", null); return; }
        if (!GetCursorPos(out var c)) return;
        var (ajuste, texto) = Proyeccion.Calibrar(j, _areaPx.Width, _areaPx.Height, c.X - _areaPx.X, c.Y - _areaPx.Y, Proyeccion.FactorUi(j.TamanoUi));
        if (ajuste is not null) { _calibrarHasta = DateTime.MinValue; _calibrar.Hide(); }
        else _calibrar.Mensaje(texto);
        _alCalibrar?.Invoke(texto, ajuste);
        if (ajuste is not null) _alCalibrar = null;
    }

    /// <summary>
    /// 3.2: empieza a calibrar (durante 3 minutos): en cuanto abres el mapa del juego, sale una capa que pide un clic encima de tu
    /// personaje. <paramref name="resultado"/> recibe el texto y el ajuste (o null si hay que repetir o se canceló).
    /// </summary>
    public void EmpezarCalibrar(Action<string, double?> resultado, bool primeraVez = false)
    {
        _alCalibrar = resultado; _primeraVez = primeraVez;
        _calibrarHasta = DateTime.UtcNow.AddMinutes(primeraVez ? 1 : 3);
    }
    private bool _primeraVez;   // 3.5: la que sale sola la primera vez: al cerrar el mapa se olvida, sin más

    public bool Calibrando => DateTime.UtcNow < _calibrarHasta;

    private void PintarCalibrar(EstadoJugador j, Rect r)
    {
        if (!Calibrando) { if (_calibrar.IsVisible) _calibrar.Hide(); return; }
        if (!j.MapaAbierto)
        {
            if (_calibrar.IsVisible) _calibrar.Hide();
            if (_primeraVez && _calibrar.Tag is true) { _calibrarHasta = DateTime.MinValue; _alCalibrar = null; _calibrar.Tag = null; }   // cerraste el mapa: no pasa nada
            return;
        }
        var esq = APuntos(r.X, r.Y); var fin = APuntos(r.X + r.Width, r.Y + r.Height);
        if (Math.Abs(_calibrar.Left - esq.X) > 0.5) _calibrar.Left = esq.X;
        if (Math.Abs(_calibrar.Top - esq.Y) > 0.5) _calibrar.Top = esq.Y;
        if (Math.Abs(_calibrar.Width - (fin.X - esq.X)) > 0.5) _calibrar.Width = fin.X - esq.X;
        if (Math.Abs(_calibrar.Height - (fin.Y - esq.Y)) > 0.5) _calibrar.Height = fin.Y - esq.Y;
        if (!_calibrar.IsVisible && _primeraVez) { _calibrar.Tag = true; _calibrar.Mensaje("¿Cuadra la ruta con tu mapa? Pon el ratón justo encima de la flecha de tu personaje y pulsa Ctrl+Alt+C. Si no quieres, cierra el mapa."); _calibrar.Show(); }
        if (!_calibrar.IsVisible) { _calibrar.Mensaje("Calibrar: arrastra el mapa para que tu personaje quede lejos del centro, pon el ratón justo encima de su flecha y pulsa Ctrl+Alt+C"); _calibrar.Show(); }
    }

    /// <summary>Cancela la calibración (botón de Ajustes).</summary>
    public void CancelarCalibrar()
    {
        if (!Calibrando) return;
        _calibrarHasta = DateTime.MinValue; _calibrar.Hide();
        _alCalibrar?.Invoke("Calibración cancelada.", null); _alCalibrar = null;
    }

    /// <summary>Dónde está el lobo en la pantalla (para abrir el menú debajo), en unidades de WPF.</summary>
    public Rect? Lobo => _lobo.IsVisible ? new Rect(_lobo.Left, _lobo.Top, _lobo.Width, _lobo.Height) : null;

    /// <summary>Se llama en cada lectura del juego (10 veces por segundo con el juego abierto).</summary>
    public void Actualizar(EstadoJugador? j, bool juegoDelante, bool cargando, Guias.Progreso a, bool avisosSinLeer = false)
    {
        _lobo.Punto(avisosSinLeer);
        // 3.2: se acaba el tiempo de calibrar aunque el mapa no llegara a abrirse (antes, solo si la capa estaba a la vista)
        if (_alCalibrar is not null && !Calibrando)
        {
            if (_calibrar.IsVisible) _calibrar.Hide();
            _alCalibrar.Invoke("Calibración cancelada: pasaron 3 minutos sin el clic.", null); _alCalibrar = null;
        }
        var area = j is { ProcesoId: > 0 } && !cargando && juegoDelante ? AreaJuego(j.ProcesoId) : null;
        HayJuego = area is not null;
        if (area is not { } r || j is null)
        {
            if (_lobo.IsVisible) _lobo.Hide();
            if (_capa.IsVisible) _capa.Hide();
            if (_calibrar.IsVisible) _calibrar.Hide();
            _camino.Ocultar();
            return;
        }
        _ultimo = j; _areaPx = r;
        PintarCalibrar(j, r);
        // El lobo, junto a los iconos del juego
        if (a.LoboEnJuego)
        {
            var (dx, dy) = a.LoboX >= 0 ? (a.LoboX, a.LoboY) : Proyeccion.LoboPorDefecto(j.TamanoUi, EscalaWindows);
            var pos = APuntos(r.X + dx, r.Y + dy);
            _lobo.Colocar(pos, j.TamanoUi, r, (x, y) => { a.LoboX = x; a.LoboY = y; a.Guardar(); });
            if (!_lobo.IsVisible) _lobo.Show();
            // 3.5: la primera vez, el lobo se presenta: «Haz clic aquí» a su lado, unos segundos, y nada más
            if (!a.LoboPresentado && !j.MapaAbierto && !j.EnCombate)
            {
                a.LoboPresentado = true; a.Guardar();
                _bocadillo.Decir("👈  Haz clic aquí: el menú de Alfa Wars", new Point(_lobo.Left + _lobo.Width + 8, _lobo.Top), TimeSpan.FromSeconds(12));
                _lobo.Saludar();
            }
        }
        else if (_lobo.IsVisible) _lobo.Hide();
        // 3.3: el camino en el suelo, con el mapa cerrado y fuera de PvP y McM
        if (a.CaminoEnJuego && !j.MapaAbierto && !j.Competitivo && !(a.OcultarEnCombate && j.EnCombate) && Explorador.Mapa is { } mc && Mapas.Es(j.MapaId, mc.Id) && Explorador.PendientesAqui(j).FirstOrDefault() is { } destino)
            _camino.Pintar(j, destino, r, new WindowInteropHelper(_lobo).Handle, APuntos(r.X, r.Y), APuntos(r.X + r.Width, r.Y + r.Height));
        else _camino.Ocultar();
        // La ruta, solo con una guía de exploración en marcha
        bool ruta = a.RutaEnJuego && Explorador.Activo && Explorador.Mapa is { } m && Mapas.Es(j.MapaId, m.Id) && (j.MapaAbierto || a.RutaEnMinimapa);
        if (ruta)
        {
            // Con el mapa cerrado, la capa solo ocupa el minimapa (antes, toda la pantalla, redibujada 10 veces por segundo)
            var zonaPx = j.MapaAbierto ? r : Proyeccion.Minimapa(j, r.Width, r.Height) is var (mx, my, mw, mh) ? new Rect(r.X + mx, r.Y + my, Math.Max(1, mw), Math.Max(1, mh)) : r;
            var esq = APuntos(zonaPx.X, zonaPx.Y);
            var fin = APuntos(zonaPx.X + zonaPx.Width, zonaPx.Y + zonaPx.Height);
            bool algo = _capa.Pintar(j, new Rect(esq, fin), r.Width, r.Height, zonaPx.X - r.X, zonaPx.Y - r.Y, a.RutaAjuste * Proyeccion.FactorUi(j.TamanoUi), a.RutaEnMinimapa);
            if (algo && !_capa.IsVisible) _capa.Show();
            else if (!algo && _capa.IsVisible) _capa.Hide();
        }
        else if (_capa.IsVisible) _capa.Hide();
    }

    public void Cerrar() { _camino.Close(); _lobo.Close(); _capa.Close(); _calibrar.Close(); }

    // ---------------- la ventana del juego ----------------

    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr h, ref POINT p);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    private DateTime _ultimoIntento = DateTime.MinValue;

    /// <summary>¿Se ve el juego? (para el menú: sin el juego a la vista, tampoco el menú)</summary>
    public bool HayJuego { get; private set; }

    /// <summary>La zona de dibujo del juego, en píxeles de la pantalla (o null si no se encuentra).</summary>
    private Rect? AreaJuego(uint pid)
    {
        if (pid != _pidJuego || !IsWindow(_ventanaJuego))
        {
            // Revisión 3.1: primero la ventana que está delante si es del juego (el lanzador u otra ventana del mismo proceso no valen)
            var fg = GetForegroundWindow();
            GetWindowThreadProcessId(fg, out var pfg);
            if (pfg == pid) { _ventanaJuego = fg; _pidJuego = pid; }
            else if (DateTime.UtcNow - _ultimoIntento > TimeSpan.FromSeconds(2))
            {
                _ultimoIntento = DateTime.UtcNow;
                try { using var p = Process.GetProcessById((int)pid); _ventanaJuego = p.MainWindowHandle; _pidJuego = pid; }
                catch { _ventanaJuego = IntPtr.Zero; }
            }
        }
        if (_ventanaJuego == IntPtr.Zero || !GetClientRect(_ventanaJuego, out var c)) return null;
        var o = new POINT();
        if (!ClientToScreen(_ventanaJuego, ref o)) return null;
        return c.Right - c.Left < 200 ? null : new Rect(o.X, o.Y, c.Right - c.Left, c.Bottom - c.Top);
    }

    /// <summary>De píxeles de la pantalla a las unidades de WPF (con el escalado de Windows).</summary>
    internal Point APuntos(double x, double y)
    {
        var src = PresentationSource.FromVisual(_lobo) ?? PresentationSource.FromVisual(Application.Current.MainWindow);
        var m = src?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        return m.Transform(new Point(x, y));
    }

    // ---------------- estilos de ventana ----------------

    private const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_LAYERED = 0x80000;
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr h, int i, int v);

    /// <summary>Que no robe el foco al juego (y, si <paramref name="atravesar"/>, que los clics pasen al juego).</summary>
    internal static void Estilo(Window w, bool atravesar)
    {
        var h = new WindowInteropHelper(w).Handle;
        int e = GetWindowLong(h, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
        if (atravesar) e |= WS_EX_TRANSPARENT | WS_EX_LAYERED;
        SetWindowLong(h, GWL_EXSTYLE, e);
    }
}

/// <summary>3.1: el icono del lobo dentro del juego. Clic: abre o cierra el menú. Arrastrar: moverlo (se recuerda).</summary>
public sealed class IconoLobo : Window
{
    private readonly Action _alPulsar;
    private Action<double, double>? _guardar;
    private Rect _juego;
    private int _tamanoUi = -1;
    private bool _arrastrando;
    private readonly Border _marco;

    public IconoLobo(Action alPulsar)
    {
        _alPulsar = alPulsar;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true;
        ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; Width = Height = 32;
        ToolTip = "Alfa Wars: clic para abrir el menú · arrástralo para moverlo";
        _marco = new Border
        {
            CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(2),
            Background = new SolidColorBrush(Color.FromArgb(0x99, 0x10, 0x13, 0x10)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x80, 0x8B, 0xE0, 0x4E)),
            Child = new Image { Source = (ImageSource)Application.Current.FindResource("Logo"), Stretch = Stretch.Uniform },
        };
        Content = new Grid { Children = { _marco, _punto } };
        AutomationProperties_Nombre();
        SourceInitialized += (_, _) => Superposicion.Estilo(this, atravesar: false);
        MouseEnter += (_, _) => _marco.BorderBrush = new SolidColorBrush(Color.FromRgb(0x8B, 0xE0, 0x4E));
        MouseLeave += (_, _) => _marco.BorderBrush = new SolidColorBrush(Color.FromArgb(0x80, 0x8B, 0xE0, 0x4E));
        MouseLeftButtonDown += (_, e) =>
        {
            // 3.3: se arrastra sin más; si no se movió, era un clic (antes había que saberse lo de Mayús + arrastrar)
            var antes = new Point(Left, Top);
            _arrastrando = true;
            try { DragMove(); } catch (InvalidOperationException) { }
            _arrastrando = false;
            if (Math.Abs(Left - antes.X) + Math.Abs(Top - antes.Y) > 5)
            {
                // Se guarda en píxeles desde la esquina del juego (sirve aunque muevas la ventana del juego)
                var src = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
                var p = src.Transform(new Point(Left, Top));
                _guardar?.Invoke(Math.Max(0, p.X - _juego.X), Math.Max(0, p.Y - _juego.Y));
            }
            else { Left = antes.X; Top = antes.Y; _alPulsar(); }
            e.Handled = true;
        };
    }

    private readonly Ellipse _punto = new() { Width = 9, Height = 9, Fill = new SolidColorBrush(Color.FromRgb(0xE0, 0xB0, 0x4B)), HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Visibility = Visibility.Collapsed };

    /// <summary>Un punto en el lobo: hay avisos sin leer (se leen abriendo el menú). Revisión 3.1: se enciende y apaga (antes, re-crear el contenido fallaba).</summary>
    public void Punto(bool hay)
    {
        var v = hay ? Visibility.Visible : Visibility.Collapsed;
        if (_punto.Visibility != v) _punto.Visibility = v;
    }

    /// <summary>3.5: un pequeño salto, para que se vea dónde está (solo la primera vez).</summary>
    public void Saludar()
    {
        var escala = new ScaleTransform(1, 1, Width / 2, Height / 2);
        _marco.RenderTransform = escala;
        var anim = new System.Windows.Media.Animation.DoubleAnimation(1, 1.35, TimeSpan.FromMilliseconds(260)) { AutoReverse = true, RepeatBehavior = new System.Windows.Media.Animation.RepeatBehavior(3) };
        escala.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        escala.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
    }

    private void AutomationProperties_Nombre() => System.Windows.Automation.AutomationProperties.SetName(this, "Abrir el menú de Alfa Wars");

    public void Colocar(Point pos, int tamanoUi, Rect juego, Action<double, double> guardar)
    {
        _juego = juego; _guardar = guardar;
        if (tamanoUi != _tamanoUi) { _tamanoUi = tamanoUi; Width = Height = tamanoUi switch { 0 => 28, 2 => 36, 3 => 40, _ => 32 }; }
        if (_arrastrando) return;   // mientras lo arrastras, no se recoloca
        if (Math.Abs(Left - pos.X) > 0.5) Left = pos.X;
        if (Math.Abs(Top - pos.Y) > 0.5) Top = pos.Y;
    }
}

/// <summary>
/// 3.2: la capa de calibrar: un marco y una franja con las instrucciones encima del mapa del juego. No recibe clics (puedes
/// arrastrar el mapa); el «aquí está mi personaje» es Ctrl+Alt+C con el ratón encima.
/// </summary>
public sealed class CapaCalibrar : Window
{
    private readonly TextBlock _texto = new() { Foreground = Brushes.White, FontSize = 15, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = 720 };

    public CapaCalibrar()
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true;
        ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; IsHitTestVisible = false;
        var acento = new SolidColorBrush(Color.FromRgb(0x8B, 0xE0, 0x4E));
        Content = new Border
        {
            BorderBrush = acento, BorderThickness = new Thickness(3),
            Child = new Border
            {
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 60, 0, 0),
                Background = new SolidColorBrush(Color.FromArgb(0xE6, 0x10, 0x13, 0x10)), BorderBrush = acento, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8), Padding = new Thickness(16, 10, 16, 10), Child = _texto,
            },
        };
        SourceInitialized += (_, _) => Superposicion.Estilo(this, atravesar: true);
    }

    public void Mensaje(string t) => _texto.Text = "🐺 " + t;
}

/// <summary>3.1: la capa que pinta la ruta de tu guía de exploración sobre el mapa grande y el minimapa. No recibe clics.</summary>
public sealed class CapaRuta : Window
{
    private readonly Canvas _lienzo = new();
    private string _firma = "";

    public CapaRuta()
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true;
        ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; IsHitTestVisible = false;
        Content = _lienzo;
        SourceInitialized += (_, _) => Superposicion.Estilo(this, atravesar: true);
    }

    private bool _algo;

    /// <summary>
    /// Pinta la ruta. <paramref name="zona"/>: lo que ocupa la capa, en unidades de WPF; anchoPx/altoPx: el juego entero en píxeles;
    /// origenX/Y: dónde empieza la capa dentro del juego (en píxeles). Devuelve si hay algo que pintar.
    /// </summary>
    public bool Pintar(EstadoJugador j, Rect zona, double anchoPx, double altoPx, double origenX, double origenY, double ajuste, bool minimapa)
    {
        if (Math.Abs(Left - zona.X) > 0.5 || Math.Abs(Top - zona.Y) > 0.5 || Math.Abs(Width - zona.Width) > 0.5 || Math.Abs(Height - zona.Height) > 0.5)
        { Left = zona.X; Top = zona.Y; Width = zona.Width; Height = zona.Height; _firma = ""; }
        double fx = zona.Width / Math.Max(1, (j.MapaAbierto ? anchoPx : j.BrujulaAncho)), fy = zona.Height / Math.Max(1, (j.MapaAbierto ? altoPx : j.BrujulaAlto));   // píxeles → unidades de WPF
        var pendientes = Explorador.PendientesAqui(j).Take(12).ToList();   // solo lo que falta: lo que ya pasaste no se pinta
        // Solo se rehace si algo cambió (se mira 10 veces por segundo)
        // Redondeado (unas 2 unidades del continente): moverse un poco no redibuja la capa entera
        var firma = $"{j.MapaAbierto}|{j.MapaCentroX / 2:0}|{j.MapaCentroY / 2:0}|{j.MapaEscala:0.00}|{j.BrujulaGiro:0.0}|{j.ContX / 2:0}|{j.ContY / 2:0}|{anchoPx}|{altoPx}|{ajuste}|{minimapa}|{Explorador.Modo}|{string.Join(",", pendientes.Select(p => p.Clave))}";
        if (firma == _firma) return _algo;
        _firma = firma;
        _lienzo.Children.Clear();
        Func<double, double, (double x, double y)?> proyectar = j.MapaAbierto
            ? (x, y) => Proyeccion.EnMapa(x, y, j, anchoPx, altoPx, ajuste)
            : minimapa ? (x, y) => Proyeccion.EnMinimapa(x, y, j, anchoPx, altoPx, ajuste) : (_, _) => null;
        var acento = Textos.Pincel(VisualRuta.Color(Explorador.Modo));   // 3.3: el color de lo que buscas
        var linea = new Polyline { Stroke = acento, StrokeThickness = j.MapaAbierto ? 3 : 2, StrokeDashArray = new DoubleCollection { 2, 1.5 }, Opacity = 0.9 };
        if (proyectar(j.ContX, j.ContY) is { } yo) linea.Points.Add(new Point((yo.x - origenX) * fx, (yo.y - origenY) * fy));
        int n = 0;
        foreach (var p in pendientes)
        {
            n++;
            if (proyectar(p.X, p.Y) is not { } s) continue;
            var pt = new Point((s.x - origenX) * fx, (s.y - origenY) * fy);
            linea.Points.Add(pt);
            double r = n == 1 ? (j.MapaAbierto ? 11 : 7) : (j.MapaAbierto ? 8 : 5);
            var punto = new Ellipse { Width = r * 2, Height = r * 2, Fill = n == 1 ? acento : new SolidColorBrush(Color.FromArgb(0xCC, 0x10, 0x13, 0x10)), Stroke = acento, StrokeThickness = 2 };
            Canvas.SetLeft(punto, pt.X - r); Canvas.SetTop(punto, pt.Y - r);
            _lienzo.Children.Add(punto);
            if (j.MapaAbierto)
            {
                var t = new TextBlock { Text = n.ToString(), FontSize = 11, FontWeight = FontWeights.Bold, Foreground = n == 1 ? Brushes.Black : acento };
                t.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(t, pt.X - t.DesiredSize.Width / 2); Canvas.SetTop(t, pt.Y - t.DesiredSize.Height / 2);
                _lienzo.Children.Add(t);
            }
        }
        if (linea.Points.Count > 1) _lienzo.Children.Insert(0, linea);
        _algo = _lienzo.Children.Count > 0;
        return _algo;
    }
}

/// <summary>3.5: un bocadillo de texto junto al lobo, unos segundos (no recibe clics ni quita el teclado al juego).</summary>
public sealed class Bocadillo : VentanaJuego
{
    private readonly TextBlock _texto = Texto(14, Blanco, true);
    private readonly System.Windows.Threading.DispatcherTimer _reloj = new();

    public Bocadillo()
    {
        Title = "Alfa Wars (aviso)"; SizeToContent = SizeToContent.WidthAndHeight; IsHitTestVisible = false;
        Content = new Border { Background = Fondo, CornerRadius = new CornerRadius(10), BorderBrush = Pincel("#8BE04E"), BorderThickness = new Thickness(1.5), Padding = new Thickness(12, 7, 12, 7), Child = _texto };
        _reloj.Tick += (_, _) => { _reloj.Stop(); Hide(); };
    }

    public void Decir(string texto, Point donde, TimeSpan dura)
    {
        _texto.Text = texto; Left = donde.X; Top = donde.Y;
        Show();
        _reloj.Stop(); _reloj.Interval = dura; _reloj.Start();
    }
}
