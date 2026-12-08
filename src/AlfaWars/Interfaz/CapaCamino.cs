using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using AlfaWars.Exploracion;
using AlfaWars.Juego;

namespace AlfaWars.Interfaz;

/// <summary>3.3: los colores de cada cosa, los mismos dentro del juego, en el menú y en Guías.</summary>
public static class VisualRuta
{
    public static string Color(TipoPunto t) => t switch
    {
        TipoPunto.PuntoRuta => "#62A4DA", TipoPunto.Interes => "#E8EDE6", TipoPunto.Vista => "#B57BFF", TipoPunto.Corazon => "#FF6B6B",
        TipoPunto.Desafio => "#FFC24B", TipoPunto.Maestria => "#5BE3C0", _ => "#FF8FD0",
    };
    public static string Color(TipoRuta m) => m == TipoRuta.Todo ? "#8BE04E" : Color(Explorador.TipoDe(m) ?? TipoPunto.Destino);
    public static string Icono(TipoRuta m) => m switch
    {
        TipoRuta.Heroe => "✦", TipoRuta.Dominio => "✧", TipoRuta.PuntosRuta => "◆", TipoRuta.Vistas => "▲", TipoRuta.Corazones => "♥", TipoRuta.Mision => "★", TipoRuta.Destino => "⚑", _ => "⛰",
    };
    public static System.Windows.Media.Color DeHex(string h) => (Color)ColorConverter.ConvertFromString(h);
}

/// <summary>
/// 3.3: el camino dentro del juego. Flechas en el suelo desde tus pies hacia el siguiente punto, un faro de luz en el destino y, si
/// queda fuera de la pantalla, una flecha que dice hacia dónde girar. Empieza siempre en ti, así que lo ya andado desaparece.
/// Los clics pasan al juego. Va en línea recta: ni la API ni el juego dicen por dónde van los caminos ni a qué altura está cada punto.
/// </summary>
public sealed class CapaCamino : Window
{
    private readonly Lienzo _lienzo = new();
    private readonly Func<EstadoJugador?> _leer;
    private EstadoJugador? _j;
    private Punto? _destino;
    private TimeSpan _ultimo;
    private bool _dibujando;
    private Rect _px;

    public CapaCamino(Func<EstadoJugador?> leer)
    {
        _leer = leer;
        // Transparente por Windows (DWM) y no por WPF: una ventana de pantalla entera con AllowsTransparency se copia entera en cada
        // fotograma y se notaría en el juego
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; Background = Brushes.Transparent; Topmost = true;
        ShowInTaskbar = false; ShowActivated = false; IsHitTestVisible = false; Focusable = false; Title = "Alfa Wars (camino)";
        WindowChrome.SetWindowChrome(this, new WindowChrome { GlassFrameThickness = new Thickness(-1), CaptionHeight = 0, ResizeBorderThickness = new Thickness(0), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
        Content = _lienzo;
        SourceInitialized += (_, _) =>
        {
            Superposicion.Estilo(this, atravesar: true);
            var h = new WindowInteropHelper(this).Handle;
            SetLayeredWindowAttributes(h, 0, 255, 2);
            if (HwndSource.FromHwnd(h)?.CompositionTarget is { } c) c.BackgroundColor = Colors.Transparent;
        };
        IsVisibleChanged += (_, e) => Animar(e.NewValue is true);
        Closed += (_, _) => Animar(false);
    }

    [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr h, uint clave, byte alfa, uint que);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr tras, int x, int y, int w, int alto, uint que);

    private void Animar(bool si)
    {
        if (si == _dibujando) return;
        _dibujando = si;
        if (si) CompositionTarget.Rendering += Fotograma; else CompositionTarget.Rendering -= Fotograma;
    }

    /// <summary>Qué destino pintar y sobre qué zona (la del juego, en píxeles de la pantalla).</summary>
    public void Pintar(EstadoJugador j, Punto destino, Rect px, IntPtr debajoDe, Point esquina, Point fin)
    {
        _destino = destino;
        _j ??= j;
        if (!IsVisible) { Left = esquina.X; Top = esquina.Y; Width = Math.Max(1, fin.X - esquina.X); Height = Math.Max(1, fin.Y - esquina.Y); _px = Rect.Empty; Show(); }
        if (_px != px)
        {
            _px = px;
            SetWindowPos(new WindowInteropHelper(this).Handle, debajoDe, (int)px.X, (int)px.Y, (int)px.Width, (int)px.Height, debajoDe == IntPtr.Zero ? 0x0014u : 0x0010u);   // sin foco, y por debajo del lobo y del cuadro
        }
    }

    public void Ocultar() { if (IsVisible) Hide(); _j = null; }

    private void Fotograma(object? s, EventArgs e)
    {
        var t = ((RenderingEventArgs)e).RenderingTime;
        if (t == _ultimo) return;   // WPF avisa a veces dos veces por fotograma
        var j = _leer();
        if (j is null) { _lienzo.Visibility = Visibility.Hidden; return; }   // el juego no se mueve: está cargando
        _lienzo.Visibility = Visibility.Visible;
        if (_destino is null) return;
        bool movio = _j is null || j.CamX != _j.CamX || j.CamY != _j.CamY || j.CamZ != _j.CamZ || j.MiraX != _j.MiraX || j.MiraZ != _j.MiraZ || j.MiraY != _j.MiraY || j.ContX != _j.ContX || j.ContY != _j.ContY;
        if (!movio && t - _ultimo < TimeSpan.FromMilliseconds(32)) return;   // quieto, 30 por segundo bastan para la animación
        _ultimo = t; _j = j;
        _lienzo.Poner(j, _destino, t.TotalSeconds);
    }

    /// <summary>Para las pruebas y las capturas: el mismo dibujo, sobre lo que sea.</summary>
    internal static FrameworkElement Dibujo(EstadoJugador j, Punto destino, double segundos) { var l = new Lienzo(); l.Poner(j, destino, segundos); return l; }

    private sealed class Lienzo : FrameworkElement
    {
        private EstadoJugador? _j;
        private Punto? _p;
        private double _t;
        private readonly Dictionary<(uint, byte), SolidColorBrush> _pinceles = new();
        private static readonly Typeface Letra = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        private static readonly Typeface Simbolo = new(new FontFamily("Segoe UI Symbol"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        public void Poner(EstadoJugador j, Punto p, double t) { _j = j; _p = p; _t = t; InvalidateVisual(); }

        private SolidColorBrush Pincel(Color c, double alfa)
        {
            byte a = (byte)(Math.Round(Math.Clamp(alfa, 0, 1) * 32) * 255 / 32);   // 33 transparencias: se reutilizan en vez de crear cientos
            var k = ((uint)(c.R << 16 | c.G << 8 | c.B), a);
            if (_pinceles.TryGetValue(k, out var b)) return b;
            b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B)); b.Freeze();
            return _pinceles[k] = b;
        }

        private static StreamGeometry? Poligono(params (double x, double y)?[] ps)
        {
            foreach (var p in ps) if (p is null) return null;
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(ps[0]!.Value.x, ps[0]!.Value.y), true, true);
                for (int i = 1; i < ps.Length; i++) c.LineTo(new Point(ps[i]!.Value.x, ps[i]!.Value.y), true, true);
            }
            g.Freeze();
            return g;
        }

        private FormattedText Texto(string s, double tam, Brush b, Typeface? f = null) =>
            new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, f ?? Letra, tam, b, VisualTreeHelper.GetDpi(this).PixelsPerDip);

        protected override void OnRender(DrawingContext dc)
        {
            if (_j is not { } j || _p is not { } p || ActualWidth < 50 || ActualHeight < 50) return;
            double w = ActualWidth, h = ActualHeight;
            var v = new Vista3D(j, w, h);
            var color = VisualRuta.DeHex(VisualRuta.Color(p.Tipo));
            var (dx, dy, dz) = Vista3D.EnMundo(j, p.X, p.Y);
            double ex = dx - j.X, ez = dz - j.Z, dist = Math.Sqrt(ex * ex + ez * ez);
            double fuerza = j.EnCombate ? 0.35 : 1;   // en combate, casi transparente
            if (dist > 0.5) { ex /= dist; ez /= dist; }
            double sx = ez, sz = -ex;   // de lado
            double y0 = j.Y + 0.15;

            // 1. Las flechas del suelo
            var borde = new Pen(Pincel(Colors.Black, 0.55 * fuerza), 1.5); borde.Freeze();
            foreach (var s in Vista3D.Flechas(dist, _t * 0.9 % 1).Reverse())
            {
                double alfa = Math.Clamp((s - 1.5) / 3, 0, 1) * Math.Clamp((44 - s) / 18, 0, 1) * 0.9 * fuerza;
                (double, double)? P(double delante, double lado) => v.Proyectar(j.X + ex * (s + delante) + sx * lado, y0, j.Z + ez * (s + delante) + sz * lado);
                if (Poligono(P(1.15, 0), P(-0.15, 1.0), P(-1.15, 1.0), P(0.15, 0), P(-1.15, -1.0), P(-0.15, -1.0)) is { } g)
                    dc.DrawGeometry(Pincel(color, alfa), alfa > 0.3 ? borde : null, g);
            }

            var (rd, ra, rf) = v.Relativo(dx, y0 + 2, dz);
            var pie = v.Proyectar(dx, y0, dz);
            bool seVe = pie is { } c0 && c0.x > w * 0.06 && c0.x < w * 0.94 && c0.y > -h * 0.3 && c0.y < h * 0.98;
            string metros = dist >= 1000 ? $"{dist / 1000:0.0} km" : $"{dist:0} m";
            if (seVe)
            {
                // 2. El faro del destino y, cuando estás al lado, un anillo en el suelo
                var (bx, by) = pie!.Value;
                if (dist < 40)
                {
                    double r = 2.2 + 0.5 * Math.Sin(_t * 3);
                    var anillo = new (double, double)?[28];
                    for (int i = 0; i < anillo.Length; i++) { double a = i * 2 * Math.PI / anillo.Length; anillo[i] = v.Proyectar(dx + Math.Cos(a) * r, y0, dz + Math.Sin(a) * r); }
                    if (Poligono(anillo) is { } ga) dc.DrawGeometry(Pincel(color, 0.18 * fuerza), new Pen(Pincel(color, 0.9 * fuerza), 3), ga);
                }
                var alto = v.Proyectar(dx, y0 + 14 + dist * 0.12, dz);
                double arriba = Math.Max(20, Math.Min(by - 110, alto?.y ?? by - 160));
                double ancho = Math.Clamp(900 / Math.Max(20, dist), 5, 26);
                var luz = new LinearGradientBrush(Color.FromArgb(0, color.R, color.G, color.B), Color.FromArgb((byte)(200 * fuerza), color.R, color.G, color.B), 90);
                luz.Freeze();
                if (by > arriba) dc.DrawRectangle(luz, null, new Rect(bx - ancho / 2, arriba, ancho, by - arriba));
                double my = Math.Max(48, by - Math.Max(80, (by - arriba) * 0.5));
                Chapa(dc, new Point(bx, my), p, color, metros, fuerza);
            }
            else
            {
                // 3. Fuera de la pantalla: hacia dónde girar
                double a = Math.Atan2(rd, rf);
                var c = new Point(w / 2 + Math.Sin(a) * w * 0.30, h * 0.47 - Math.Cos(a) * h * 0.30);
                double lat = 6 * Math.Sin(_t * 5);
                dc.PushTransform(new RotateTransform(a * 180 / Math.PI, c.X, c.Y));
                var fl = Poligono((c.X, c.Y - 66 - lat), (c.X + 24, c.Y - 34 - lat), (c.X, c.Y - 43 - lat), (c.X - 24, c.Y - 34 - lat))!;
                dc.DrawGeometry(Pincel(color, 0.95 * fuerza), new Pen(Pincel(Colors.Black, 0.6 * fuerza), 2), fl);
                dc.Pop();
                Chapa(dc, c, p, color, metros, fuerza, encima: Math.Cos(a) < 0);
            }
        }

        /// <summary>Un círculo con el icono del punto y la distancia debajo.</summary>
        private void Chapa(DrawingContext dc, Point c, Punto p, Color color, string metros, double fuerza, bool encima = false)
        {
            dc.DrawEllipse(Pincel(Color.FromRgb(0x10, 0x13, 0x10), 0.82 * fuerza), new Pen(Pincel(color, fuerza), 3), c, 23, 23);
            var ic = Texto(p.Icono, 22, Pincel(color, fuerza), Simbolo);
            dc.DrawText(ic, new Point(c.X - ic.Width / 2, c.Y - ic.Height / 2));
            var t = Texto(metros, 16, Pincel(Colors.White, fuerza));
            var caja = new Rect(c.X - t.Width / 2 - 9, encima ? c.Y - 31 - t.Height : c.Y + 27, t.Width + 18, t.Height + 4);
            dc.DrawRoundedRectangle(Pincel(Color.FromRgb(0x10, 0x13, 0x10), 0.82 * fuerza), null, caja, 9, 9);
            dc.DrawText(t, new Point(caja.X + 9, caja.Y + 2));
        }
    }
}
