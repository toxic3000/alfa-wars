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
    private DateTime _presentarHasta = DateTime.UtcNow.AddMinutes(3);
    private bool _saludado;

    private void Presentado()
    {
        _presentarHasta = DateTime.MinValue;
        if (_bocadillo.IsVisible) _bocadillo.Hide();
        if (!Estado.Ajustes.LoboPresentado) { Estado.Ajustes.LoboPresentado = true; Estado.Ajustes.Guardar(); }
    }

    public Superposicion(Action alPulsarLobo, Func<EstadoJugador?> leerCamara)
    {
        _camino = new CapaCamino(leerCamara);
        // 3.6: el «Haz clic aquí» se queda hasta que pulsas el lobo (antes se iba a los 12 segundos y ya no volvía)
        _lobo = new IconoLobo(() => { Presentado(); alPulsarLobo(); });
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
            if (_bocadillo.IsVisible) _bocadillo.Hide();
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
            // 3.5: hasta que lo pulses por primera vez, el lobo se presenta: «Haz clic aquí» a su lado. 3.6: se queda hasta que lo
            // pulses (como mucho 3 minutos por partida; con el mapa abierto o en combate se aparta y luego vuelve)
            if (!a.LoboPresentado && _presentarHasta > DateTime.UtcNow)
            {
                if (j.MapaAbierto || j.EnCombate) { if (_bocadillo.IsVisible) _bocadillo.Hide(); }
                else if (!_bocadillo.IsVisible || Math.Abs(_bocadillo.Left - (_lobo.Left + _lobo.Width + 8)) > 1)
                {
                    bool primera = !_saludado;
                    _bocadillo.Decir("👈  Haz clic aquí: el menú de Alfa Wars", new Point(_lobo.Left + _lobo.Width + 8, _lobo.Top), _presentarHasta - DateTime.UtcNow);
                    if (primera) { _saludado = true; _lobo.Saludar(); }
                }
            }
        }
        else if (_lobo.IsVisible) _lobo.Hide();
        // 3.3: el camino en el suelo, con el mapa cerrado y fuera de PvP y McM
        if (a.CaminoEnJuego && !j.MapaAbierto && !j.Competitivo && !(a.OcultarEnCombate && j.EnCombate) && Explorador.Mapa is { } mc && Mapas.Es(j.MapaId, mc.Id) && Explorador.PendientesAqui(j).FirstOrDefault() is { } destino)
            _camino.Pintar(j, destino, r, new WindowInteropHelper(_lobo).Handle, APuntos(r.X, r.Y), APuntos(r.X + r.Width, r.Y + r.Height));
        else _camino.Ocultar();
        // La ruta, solo con una guía de exploración en marcha
        bool ruta = a.RutaEnJuego && Explorador.Activo && Explorador.Mapa is { } m && Mapas.Es(j.MapaId, m.Id) && (j.MapaAbierto || a.RutaEnMinimapa);
        // 3.7: el destino está en otro mapa (un jefe del mundo, por ejemplo): con el mapa grande, la línea hasta allí
        var viaje = !ruta && a.RutaEnJuego && j.MapaAbierto && Explorador.Activo ? Viaje.Ahora(j) : null;
        if (viaje is not null)
        {
            var esq = APuntos(r.X, r.Y);
            var fin = APuntos(r.X + r.Width, r.Y + r.Height);
            bool algo = _capa.PintarViaje(j, new Rect(esq, fin), r.Width, r.Height, a.RutaAjuste * Proyeccion.FactorUi(j.TamanoUi), viaje);
            if (algo && !_capa.IsVisible) _capa.Show();
            else if (!algo && _capa.IsVisible) _capa.Hide();
        }
        else if (ruta)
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

/// <summary>
/// 3.6: arrastrar una ventana de encima del juego sin activarla. DragMove la activaba (como al mover una ventana normal): el juego
/// perdía el foco y el teclado, y Alfa Wars, al ver que el juego ya no estaba delante, escondía el lobo y su menú.
/// </summary>
internal static class ArrastreSinFoco
{
    public static void Conectar(UIElement asa, Window w, Action<bool> alSoltar, Action<bool>? arrastrando = null)
    {
        Point? inicio = null; Point desde = default; bool movido = false;
        asa.MouseLeftButtonDown += (_, e) =>
        {
            if (e.Handled) return;
            inicio = w.PointToScreen(e.GetPosition(w)); desde = new Point(w.Left, w.Top); movido = false;
            asa.CaptureMouse(); arrastrando?.Invoke(true); e.Handled = true;
        };
        asa.MouseMove += (_, e) =>
        {
            if (inicio is not { } i || e.LeftButton != MouseButtonState.Pressed) return;
            var ahora = w.PointToScreen(e.GetPosition(w));
            var m = PresentationSource.FromVisual(w)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
            var d = m.Transform(new Vector(ahora.X - i.X, ahora.Y - i.Y));
            if (!movido && Math.Abs(d.X) + Math.Abs(d.Y) < 5) return;   // un temblor al hacer clic no es arrastrar
            movido = true; w.Left = desde.X + d.X; w.Top = desde.Y + d.Y;
        };
        void Soltar() { if (inicio is null) return; inicio = null; arrastrando?.Invoke(false); alSoltar(movido); }
        asa.MouseLeftButtonUp += (_, e) => { if (inicio is null) return; e.Handled = true; Soltar(); asa.ReleaseMouseCapture(); };
        asa.LostMouseCapture += (_, _) => Soltar();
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
    private readonly Path _cabeza;

    /// <summary>3.6: cabeza de lobo de frente (orejas, mejillas y hocico), con ojos y nariz recortados. Caja de 24×24.</summary>
    internal const string SiluetaLobo =
        "F0 M3,1.5 L8.2,6.6 L12,5.6 L15.8,6.6 L21,1.5 L20.2,9.6 L22.6,13 L16.4,15.8 L13.2,22.2 L12,23 L10.8,22.2 L7.6,15.8 L1.4,13 L3.8,9.6 Z " +
        "M6.4,10.6 L10.4,11.9 L8,13.2 Z M17.6,10.6 L13.6,11.9 L16,13.2 Z M10.7,18.2 L13.3,18.2 L12,19.8 Z " +
        "M5.2,4.6 L7.1,7.2 L5.9,8.6 Z M18.8,4.6 L16.9,7.2 L18.1,8.6 Z";

    // Los iconos del juego son de un blanco roto, con un poco de degradado hacia abajo
    // 4.1.1: más claro y con menos caída hacia abajo: al lado de los del juego se veía oscuro y descolorido
    private static readonly Brush PincelReposo = Congelar(new LinearGradientBrush(Color.FromRgb(0xE4, 0xDD, 0xC9), Color.FromRgb(0xBF, 0xB6, 0x9F), 90));
    private static readonly Brush PincelEncima = Congelar(new LinearGradientBrush(Color.FromRgb(0xFF, 0xFB, 0xF0), Color.FromRgb(0xE6, 0xD3, 0xA6), 90));
    private static Brush Congelar(Brush b) { b.Freeze(); return b; }
    internal const double OpacidadReposo = 0.95;   // 4.1.1: con 0,82 el fondo (cielo, agua) se colaba y lo apagaba

    public IconoLobo(Action alPulsar)
    {
        _alPulsar = alPulsar;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true;
        ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; Width = Height = 32;
        ToolTip = "Alfa Wars: clic para abrir el menú · arrástralo para moverlo";
        // 3.6: como los iconos del juego: una silueta clara, sin caja, con sombra oscura; al pasar el ratón, más luz y un brillo dorado
        _cabeza = new Path
        {
            Data = Geometry.Parse(SiluetaLobo), Stretch = Stretch.Uniform, Fill = PincelReposo,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 4, ShadowDepth = 1, Opacity = 0.95, Direction = 270 },
        };
        _marco = new Border { Background = Brushes.Transparent, Padding = new Thickness(4), Child = _cabeza };   // 3.6: la silueta del tamaño de los iconos del juego   // transparente pero clicable
        Content = new Grid { Children = { _marco, _punto } };
        AutomationProperties_Nombre();
        SourceInitialized += (_, _) => Superposicion.Estilo(this, atravesar: false);
        // 3.7: los iconos del juego dejan ver un poco el fondo; el lobo, opaco, se veía más claro que ellos
        _cabeza.Opacity = OpacidadReposo;
        MouseEnter += (_, _) => { _cabeza.Opacity = 1; _cabeza.Fill = PincelEncima; ((System.Windows.Media.Effects.DropShadowEffect)_cabeza.Effect).Color = Color.FromRgb(0xF5, 0xC8, 0x6A); ((System.Windows.Media.Effects.DropShadowEffect)_cabeza.Effect).ShadowDepth = 0; ((System.Windows.Media.Effects.DropShadowEffect)_cabeza.Effect).BlurRadius = 9; };
        MouseLeave += (_, _) => { _cabeza.Opacity = OpacidadReposo; _cabeza.Fill = PincelReposo; ((System.Windows.Media.Effects.DropShadowEffect)_cabeza.Effect).Color = Colors.Black; ((System.Windows.Media.Effects.DropShadowEffect)_cabeza.Effect).ShadowDepth = 1; ((System.Windows.Media.Effects.DropShadowEffect)_cabeza.Effect).BlurRadius = 4; };
        // 3.3: se arrastra sin más; si no se movió, era un clic. 3.6: sin DragMove, que activaba el lobo: el juego perdía el foco
        // y Alfa Wars lo escondía todo (el menú se abría y se cerraba al momento)
        ArrastreSinFoco.Conectar(this, this, movido =>
        {
            if (movido)
            {
                // Se guarda en píxeles desde la esquina del juego (sirve aunque muevas la ventana del juego)
                var src = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
                var p = src.Transform(new Point(Left, Top));
                _guardar?.Invoke(Math.Max(0, p.X - _juego.X), Math.Max(0, p.Y - _juego.Y));
            }
            else _alPulsar();
        }, a => _arrastrando = a);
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
        // 3.7: del tamaño de los iconos del juego (antes la silueta era un 20 % más grande y se veía más baja)
        if (tamanoUi != _tamanoUi) { _tamanoUi = tamanoUi; Width = Height = Proyeccion.TamanoLobo(tamanoUi); _marco.Padding = new Thickness(Width / 7); }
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

    private static readonly Brush Oro = Congelado(Color.FromRgb(0xFF, 0xC2, 0x4B));
    private static readonly Brush Sombra = Congelado(Color.FromArgb(0x99, 0, 0, 0));
    private static readonly Brush FondoEtiqueta = Congelado(Color.FromArgb(0xE6, 0x10, 0x13, 0x10));
    private static Brush Congelado(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    /// <summary>
    /// 3.7: el destino está en otro mapa: con el mapa grande abierto, una línea punteada desde tu personaje hasta allí, el punto de
    /// ruta al que viajar (con su tramo a pie) y una etiqueta con qué es, cuándo y cuánto queda. Si el destino cae fuera de lo que
    /// enseña el mapa, una flecha en el borde dice hacia dónde. Devuelve si hay algo que pintar.
    /// </summary>
    public bool PintarViaje(EstadoJugador j, Rect zona, double anchoPx, double altoPx, double ajuste, Viaje v)
    {
        if (Math.Abs(Left - zona.X) > 0.5 || Math.Abs(Top - zona.Y) > 0.5 || Math.Abs(Width - zona.Width) > 0.5 || Math.Abs(Height - zona.Height) > 0.5)
        { Left = zona.X; Top = zona.Y; Width = zona.Width; Height = zona.Height; _firma = ""; }
        double fx = zona.Width / Math.Max(1, anchoPx), fy = zona.Height / Math.Max(1, altoPx);
        var firma = $"V|{j.MapaCentroX / 2:0}|{j.MapaCentroY / 2:0}|{j.MapaEscala:0.00}|{j.ContX / 4:0}|{j.ContY / 4:0}|{anchoPx}|{altoPx}|{ajuste}|{v.X:0}|{v.Y:0}|{v.Atajo?.Clave}|{v.Titulo}|{v.Reloj}";
        if (firma == _firma) return _algo;
        _firma = firma;
        _lienzo.Children.Clear();
        double w = zona.Width, h = zona.Height;
        (double x, double y) P(double cx, double cy) { var (x, y) = Proyeccion.EnMapa(cx, cy, j, anchoPx, altoPx, ajuste); return (x * fx, y * fy); }
        bool Dentro((double x, double y) p, double m = 0) => p.x >= m && p.x <= w - m && p.y >= m && p.y <= h - m;
        var acento = Textos.Pincel(VisualRuta.Color(Explorador.Modo));
        var yo = P(j.ContX, j.ContY);
        var destino = P(v.X, v.Y);
        var wp = v.Atajo is { } a ? P(a.X, a.Y) : ((double x, double y)?)null;

        // Las líneas: debajo una sombra continua (para que se vean sobre el mapa claro) y encima los puntos
        void Linea((double x, double y) de, (double x, double y) a, Brush color, double grosor)
        {
            if (Viaje.Recortar(de, a, -50, -50, w + 50, h + 50) is not { } t) return;
            var p0 = new Point(t.a.x, t.a.y); var p1 = new Point(t.b.x, t.b.y);
            _lienzo.Children.Add(new Line { X1 = p0.X, Y1 = p0.Y, X2 = p1.X, Y2 = p1.Y, Stroke = Sombra, StrokeThickness = grosor + 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
            _lienzo.Children.Add(new Line { X1 = p0.X, Y1 = p0.Y, X2 = p1.X, Y2 = p1.Y, Stroke = color, StrokeThickness = grosor, StrokeDashArray = new DoubleCollection { 1.6, 1.4 }, StrokeDashCap = PenLineCap.Round });
        }
        // 4.1.1: con punto de ruta, el camino de verdad: de ti al aro dorado (viajas) y de ahí al destino (a pie)
        Linea(yo, wp ?? destino, acento, 4);
        if (wp is { } wpp) Linea(wpp, destino, Oro, 3.5);

        // Tú: un aro, para ver dónde empieza la línea
        if (Dentro(yo)) Aro(yo, 13, acento, null, 2.5);
        // El punto de ruta: un aro dorado y qué hacer con él
        if (wp is { } wq && Dentro(wq))
        {
            Aro(wq, 16, Oro, null, 3);
            Aro(wq, 21, Sombra, null, 1.5);
            // El nombre y qué hacer van en la etiqueta del destino; aquí, solo el avión, al otro lado de la línea
            var avion = new TextBlock { Text = "✈", FontSize = 18, Foreground = Oro, FontWeight = FontWeights.Bold };
            avion.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double lado = destino.x >= wq.x ? -1 : 1;
            Canvas.SetLeft(avion, wq.x + lado * 24 - (lado < 0 ? avion.DesiredSize.Width : 0)); Canvas.SetTop(avion, wq.y - avion.DesiredSize.Height / 2);
            _lienzo.Children.Add(avion);
            // 4.1.1: lejos del destino, el aro dice él mismo qué hacer (del lado contrario a la etiqueta del destino, para no pisarla)
            if (Math.Abs(destino.x - wq.x) + Math.Abs(destino.y - wq.y) > 160)
                Etiqueta(wq, "① Doble clic aquí para viajar", Oro, 46, lado: (int)lado);
        }
        // El destino: una diana; fuera de la vista, una flecha en el borde
        var texto = v.Etiqueta(j.ContX, j.ContY);
        if (Dentro(destino))
        {
            Aro(destino, 15, acento, Sombra, 3);
            Aro(destino, 6, acento, acento, 0);
            Etiqueta(destino, "🎯 " + texto, acento, 20);
        }
        else
        {
            var desde = Dentro(yo, 110) ? yo : (w / 2, h / 2);   // tú cerca del borde (o fuera): la flecha se mira desde el centro
            var b = Viaje.EnBorde(desde, destino, w, h, 110);   // lejos de las esquinas: allí están la brújula y los paneles del juego
            double ang = Math.Atan2(destino.y - b.y, destino.x - b.x) * 180 / Math.PI;
            var flecha = new Polygon
            {
                Points = new PointCollection { new(16, 0), new(-10, -11), new(-5, 0), new(-10, 11) },
                Fill = acento, Stroke = Brushes.Black, StrokeThickness = 1.5,
                RenderTransform = new TransformGroup { Children = { new RotateTransform(ang), new TranslateTransform(b.x, b.y) } },
            };
            _lienzo.Children.Add(flecha);
            Etiqueta(b, "➤ " + texto, acento, 26, haciaDentro: true);
        }
        _algo = _lienzo.Children.Count > 0;
        return _algo;

        void Aro((double x, double y) c, double r, Brush borde, Brush? relleno, double grosor)
        {
            var e = new Ellipse { Width = r * 2, Height = r * 2, Stroke = grosor > 0 ? borde : null, StrokeThickness = grosor, Fill = relleno };
            Canvas.SetLeft(e, c.x - r); Canvas.SetTop(e, c.y - r);
            _lienzo.Children.Add(e);
        }

        // Una etiqueta junto a un punto (a la derecha; si no cabe, a la izquierda), siempre dentro de la vista
        void Etiqueta((double x, double y) c, string t, Brush color, double separacion, bool haciaDentro = false, int lado = 0)
        {
            var tb = new TextBlock { Text = t, Foreground = Brushes.White, FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxWidth = 340 };
            var caja = new Border { Background = FondoEtiqueta, BorderBrush = color, BorderThickness = new Thickness(2, 1, 1, 1), CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 4, 8, 5), Child = tb };
            caja.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var s = caja.DesiredSize;
            double x = haciaDentro ? (c.x > w / 2 ? c.x - separacion - s.Width : c.x + separacion)
                : lado > 0 ? c.x + separacion : lado < 0 ? c.x - separacion - s.Width   // 4.1.1: un lado pedido
                : c.x + separacion + s.Width <= w - 4 ? c.x + separacion : c.x - separacion - s.Width;
            double y = haciaDentro ? (c.y > h / 2 ? c.y - separacion - s.Height : c.y + separacion) : c.y - s.Height / 2;
            Canvas.SetLeft(caja, Math.Clamp(x, 4, Math.Max(4, w - s.Width - 4)));
            Canvas.SetTop(caja, Math.Clamp(y, 4, Math.Max(4, h - s.Height - 4)));
            _lienzo.Children.Add(caja);
        }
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
