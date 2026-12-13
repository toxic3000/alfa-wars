using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AlfaWars.Exploracion;

namespace AlfaWars.Interfaz;

/// <summary>
/// 3.3: un mapa de verdad, con las imágenes del servicio oficial de mapas de Guild Wars 2 (se guardan en tu PC) y, encima, la ruta y los
/// puntos con sus colores. Los hechos se ven apagados. Sin conexión, los puntos se ven igual, sin la imagen de fondo.
/// </summary>
public sealed class MapaDibujo : FrameworkElement
{
    private DatosMapas.Mapa? _mapa;
    private List<(Punto p, bool hecho)> _puntos = new();
    private List<Punto> _ruta = new();
    private Color _color = Colors.White;
    private (double x, double y)? _yo;
    private readonly Dictionary<(int z, int x, int y), ImageSource?> _losetas = new();
    private static readonly Typeface Simbolo = new(new FontFamily("Segoe UI Symbol"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface Negrita = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    public MapaDibujo()
    {
        ClipToBounds = true;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        ToolTipService.SetInitialShowDelay(this, 100);
        ToolTipService.SetBetweenShowDelay(this, 0);
        SizeChanged += (_, _) => Dibujar();
        MouseMove += (_, e) => ToolTip = Cerca(e.GetPosition(this)) is { } c ? $"{c.p.Nombre}\n{Punto.NombreTipo(c.p.Tipo)}" + (c.hecho ? " · hecho ✔" : "") : null;
    }

    /// <summary>Qué mapa, qué puntos (y cuáles están hechos), la ruta en orden y dónde estás (si estás en él).</summary>
    public void Poner(int mapa, IReadOnlyCollection<(Punto p, bool hecho)> puntos, IEnumerable<Punto> ruta, string color, (double x, double y)? yo)
    {
        DatosMapas.Mapas.TryGetValue(mapa, out var m);
        if (m?.Id != _mapa?.Id) _losetas.Clear();
        if (m is not null)
        {
            // Un poco de margen, y que ningún punto quede cortado en el borde
            double mx = (m.X1 - m.X0) * 0.02, my = (m.Y1 - m.Y0) * 0.02;
            var xs = puntos.Select(q => (double)q.p.X).Append(m.X0).Append(m.X1).ToList(); var ys = puntos.Select(q => (double)q.p.Y).Append(m.Y0).Append(m.Y1).ToList();
            m = m with { X0 = Math.Max(0, xs.Min() - mx), Y0 = Math.Max(0, ys.Min() - my), X1 = xs.Max() + mx, Y1 = ys.Max() + my };
        }
        _mapa = m; _puntos = puntos.ToList(); _ruta = ruta.ToList(); _color = VisualRuta.DeHex(color); _yo = yo;
        Dibujar();
    }

    /// <summary>3.8: por dónde fuiste de verdad (al repetir una partida).</summary>
    public IReadOnlyList<(double x, double y)> Andado { get; set; } = Array.Empty<(double, double)>();

    // ---------------- dónde cae cada cosa ----------------

    /// <summary>Encaja el mapa entero en el hueco, centrado. Píxeles por unidad del continente y la esquina.</summary>
    internal static (double escala, double ox, double oy) Encaje(double x0, double y0, double x1, double y1, double ancho, double alto)
    {
        double e = Math.Min(ancho / Math.Max(1, x1 - x0), alto / Math.Max(1, y1 - y0));
        return (e, (ancho - (x1 - x0) * e) / 2, (alto - (y1 - y0) * e) / 2);
    }

    private static int ZoomMaximo(int continente) => continente == 1 ? 7 : 6;

    /// <summary>Qué losetas del mapa oficial hacen falta: el nivel de detalle justo para verse nítido y las que tocan ese rectángulo.</summary>
    internal static (int z, int x0, int y0, int x1, int y1, double lado) Losetas(int continente, double x0, double y0, double x1, double y1, double escala)
    {
        int max = ZoomMaximo(continente);
        int z = Math.Clamp((int)Math.Ceiling(max + Math.Log2(Math.Max(1e-6, escala)) - 0.25), 1, max);
        double lado = 256 * Math.Pow(2, max - z);
        return (z, (int)(x0 / lado), (int)(y0 / lado), (int)((x1 - 1) / lado), (int)((y1 - 1) / lado), lado);
    }

    private Point En(double x, double y) { var m = _mapa!; var (e, ox, oy) = Encaje(m.X0, m.Y0, m.X1, m.Y1, ActualWidth, ActualHeight); return new(ox + (x - m.X0) * e, oy + (y - m.Y0) * e); }

    private (Punto p, bool hecho)? Cerca(Point q)
    {
        if (_mapa is null || _puntos.Count == 0) return null;
        var c = _puntos.MinBy(x => (En(x.p.X, x.p.Y) - q).LengthSquared);
        return (En(c.p.X, c.p.Y) - q).Length <= 14 ? c : null;
    }

    // ---------------- las imágenes ----------------

    private static readonly System.Net.Http.HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private static readonly SemaphoreSlim Turno = new(6);
    private static string Carpeta => Directory.CreateDirectory(Path.Combine(Guias.Rutas.Datos, "mapas", "losetas")).FullName;

    private void Dibujar()
    {
        if (_mapa is { } m && ActualWidth > 20 && ActualHeight > 20)
        {
            var (e, _, _) = Encaje(m.X0, m.Y0, m.X1, m.Y1, ActualWidth, ActualHeight);
            var l = Losetas(m.Continente, m.X0, m.Y0, m.X1, m.Y1, e * VisualTreeHelper.GetDpi(this).DpiScaleX);
            for (int x = l.x0; x <= l.x1; x++)
                for (int y = l.y0; y <= l.y1; y++)
                    if (_losetas.TryAdd((l.z, x, y), null)) _ = Cargar(m, l.z, x, y);
        }
        InvalidateVisual();
    }

    private static BitmapImage Imagen(byte[] b)
    {
        var bi = new BitmapImage();
        bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.StreamSource = new MemoryStream(b); bi.EndInit(); bi.Freeze();
        return bi;
    }

    private async Task Cargar(DatosMapas.Mapa m, int z, int x, int y)
    {
        try
        {
            var f = Path.Combine(Carpeta, $"{m.Continente}-{z}-{x}-{y}.jpg");
            var img = await Task.Run(async () =>
            {
                byte[]? b = File.Exists(f) ? File.ReadAllBytes(f) : null;
                if (b is not null) try { return Imagen(b); } catch { b = null; }   // estropeada: se baja otra vez
                {
                    await Turno.WaitAsync();
                    try { b = await Http.GetByteArrayAsync($"https://tiles.guildwars2.com/{m.Continente}/1/{z}/{x}/{y}.jpg"); }
                    finally { Turno.Release(); }
                    var buena = Imagen(b);   // si no es una imagen, no se guarda
                    var tmp = $"{f}.{Guid.NewGuid():N}.tmp";
                    File.WriteAllBytes(tmp, b);
                    try { File.Move(tmp, f, true); } catch (IOException) { File.Delete(tmp); }
                    return buena;
                }
            });
            if (_mapa?.Id != m.Id) return;
            _losetas[(z, x, y)] = img;
            InvalidateVisual();
        }
        catch (System.Net.Http.HttpRequestException ex) when (ex.StatusCode is not null) { }   // ahí no hay imagen: no se vuelve a pedir
        catch { _losetas.Remove((z, x, y)); }   // sin conexión (o sin imagen ahí): se vuelve a intentar al redibujar
    }

    // ---------------- el dibujo ----------------

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));   // para que el ratón cuente en todo el hueco
        if (_mapa is not { } m || w < 20 || h < 20) return;
        var (e, ox, oy) = Encaje(m.X0, m.Y0, m.X1, m.Y1, w, h);
        var caja = new Rect(ox, oy, (m.X1 - m.X0) * e, (m.Y1 - m.Y0) * e);
        dc.PushClip(new RectangleGeometry(caja, 10, 10));
        dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x1C, 0x24, 0x1E)), null, caja);
        foreach (var ((z, x, y), img) in _losetas.OrderBy(l => l.Key.z))
        {
            if (img is null) continue;
            double lado = 256 * Math.Pow(2, ZoomMaximo(m.Continente) - z);
            var a = En(x * lado, y * lado);
            dc.DrawImage(img, new Rect(a.X, a.Y, lado * e + 0.6, lado * e + 0.6));
        }
        dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(0x50, 0, 0, 0)), null, caja);   // algo más oscuro: los puntos destacan

        // La ruta, en orden
        if (_ruta.Count > 0)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(_yo is { } yo ? En(yo.x, yo.y) : En(_ruta[0].X, _ruta[0].Y), false, false);
                foreach (var p in _ruta) c.LineTo(En(p.X, p.Y), true, true);
            }
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(0xA0, 0, 0, 0)), 6) { LineJoin = PenLineJoin.Round }, g);
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(0xE0, _color.R, _color.G, _color.B)), 3) { LineJoin = PenLineJoin.Round }, g);
        }
        if (Andado.Count > 1)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(En(Andado[0].x, Andado[0].y), false, false);
                for (int i = 1; i < Andado.Count; i++)
                {
                    // Un punto de ruta no se anda: sin raya
                    double s = Math.Abs(Andado[i].x - Andado[i - 1].x) + Math.Abs(Andado[i].y - Andado[i - 1].y);
                    c.LineTo(En(Andado[i].x, Andado[i].y), s < 250, true);
                }
            }
            dc.DrawGeometry(null, new Pen(Brushes.White, 2) { LineJoin = PenLineJoin.Round }, g);
        }
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double r = _puntos.Count > 45 ? 9 : 12;
        var primero = _ruta.FirstOrDefault();
        foreach (var (p, hecho) in _puntos.OrderByDescending(x => x.hecho).ThenBy(x => x.p == primero))
        {
            var c = En(p.X, p.Y);
            var col = VisualRuta.DeHex(VisualRuta.Color(p.Tipo));
            double rr = p == primero ? r + 5 : hecho ? r - 3 : r;
            var color = new SolidColorBrush(hecho ? Color.FromArgb(0x70, 0xA0, 0xA8, 0xA0) : col);
            if (p == primero) dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(0x55, col.R, col.G, col.B)), null, c, rr + 8, rr + 8);
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(hecho ? (byte)0x70 : (byte)0xE8, 0x10, 0x13, 0x10)), new Pen(color, hecho ? 1 : 2.2), c, rr, rr);
            var t = new FormattedText(hecho ? "✔" : p.Icono, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Simbolo, rr * 1.1, color, dpi);
            dc.DrawText(t, new Point(c.X - t.Width / 2, c.Y - t.Height / 2));
        }
        if (_yo is { } mio)
        {
            var c = En(mio.x, mio.y);
            dc.DrawEllipse(Brushes.White, new Pen(Brushes.Black, 2), c, 7, 7);
            var t = new FormattedText("Tú", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Negrita, 13, Brushes.White, dpi);
            dc.DrawText(t, new Point(c.X - t.Width / 2, c.Y + 8));
        }
        dc.Pop();
    }
}

/// <summary>3.3: un anillo de progreso con algo dentro.</summary>
public sealed class Anillo : Grid
{
    private readonly Arco _arco;
    public Anillo(double fraccion, Brush color, UIElement dentro, double lado = 72, double grueso = 6)
    {
        Width = Height = lado;
        _arco = new Arco { Fraccion = Math.Clamp(fraccion, 0, 1), Color = color, Grueso = grueso };
        Children.Add(_arco); Children.Add(dentro);
    }

    private sealed class Arco : FrameworkElement
    {
        public double Fraccion, Grueso;
        public Brush Color = Brushes.White;
        protected override void OnRender(DrawingContext dc)
        {
            double r = Math.Min(ActualWidth, ActualHeight) / 2 - Grueso / 2;
            if (r <= 0) return;
            var c = new Point(ActualWidth / 2, ActualHeight / 2);
            dc.DrawEllipse(null, new Pen(new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x28, 0xFF, 0xFF, 0xFF)), Grueso), c, r, r);
            if (Fraccion <= 0.001) return;
            var pen = new Pen(Color, Grueso) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            if (Fraccion >= 0.999) { dc.DrawEllipse(null, pen, c, r, r); return; }
            double a = Fraccion * 2 * Math.PI;
            var g = new StreamGeometry();
            using (var x = g.Open())
            {
                x.BeginFigure(new Point(c.X, c.Y - r), false, false);
                x.ArcTo(new Point(c.X + r * Math.Sin(a), c.Y - r * Math.Cos(a)), new Size(r, r), 0, a > Math.PI, SweepDirection.Clockwise, true, false);
            }
            dc.DrawGeometry(null, pen, g);
        }
    }
}
