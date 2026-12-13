using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using AlfaWars.Exploracion;
using AlfaWars.Datos;
using AlfaWars.Guias;

namespace AlfaWars.Interfaz;

/// <summary>
/// 4.1: una ruta tuya (o una que te pasaron) dibujada, mapa a mapa, con las paradas numeradas, y una nota por parada si quieres
/// («salta desde la roca»): sale en el cuadro del juego de camino a esa parada y viaja en el archivo si la pasas.
/// </summary>
public sealed class VentanaRutaVer : Window
{
    private readonly RutaMia _ruta;
    private readonly List<TextBox> _notas = new();
    private readonly Action _guardar;
    public const double Ancho = 540, Alto = 240;

    public VentanaRutaVer(RutaMia r, Action guardar)
    {
        _ruta = r; _guardar = guardar;
        Title = "Alfa Wars · " + r.Nombre; Width = 620; Height = 680; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "Fondo"); SetResourceReference(ForegroundProperty, "Texto");
        var p = new StackPanel { Margin = new Thickness(16) };
        p.Children.Add(new TextBlock { Text = "⛳ " + r.Nombre, FontSize = 16, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        p.Children.Add(new TextBlock { Text = $"{r.Paradas.Count} paradas · unos {r.Minutos} min", Opacity = 0.75, Margin = new Thickness(0, 0, 0, 8) });
        foreach (var tramo in Tramos(r)) p.Children.Add(Dibujo(tramo.mapa, tramo.paradas));

        p.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 6),
            Text = $"Notas (opcional, {MisRutas.MaxNota} letras como mucho): salen en el cuadro del juego de camino a esa parada y van en el archivo si pasas la ruta. No pongas nada tuyo.",
        });
        for (int i = 0; i < r.Paradas.Count; i++)
        {
            var caja = new TextBox { Text = r.Paradas[i].Nota ?? "", MaxLength = MisRutas.MaxNota, VerticalContentAlignment = VerticalAlignment.Center };
            System.Windows.Automation.AutomationProperties.SetName(caja, $"Nota de la parada {i + 1}");
            _notas.Add(caja);
            var etiqueta = new TextBlock { Text = $"{i + 1}", Width = 34, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold };
            DockPanel.SetDock(etiqueta, Dock.Left);
            p.Children.Add(new DockPanel { Margin = new Thickness(0, 0, 0, 4), Children = { etiqueta, caja } });
        }
        var botonGuardar = new Button { Content = "✔  Guardar las notas", Padding = new Thickness(12, 5, 12, 5), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
        botonGuardar.Click += (_, _) => Guardar();
        p.Children.Add(botonGuardar);
        Content = new ScrollViewer { Content = p, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private void Guardar()
    {
        for (int i = 0; i < _notas.Count; i++) MisRutas.Anotar(_ruta, i, _notas[i].Text);
        _guardar();
        Usos.Contar("ruta anotada");
        Close();
    }

    /// <summary>Las paradas seguidas de un mismo mapa, con su número (de 1 en adelante).</summary>
    internal static List<(int mapa, List<(int n, ParadaMia p)> paradas)> Tramos(RutaMia r)
    {
        var l = new List<(int, List<(int, ParadaMia)>)>();
        for (int i = 0; i < r.Paradas.Count; i++)
        {
            var x = r.Paradas[i];
            if (l.Count == 0 || l[^1].Item1 != x.Mapa) l.Add((x.Mapa, new()));
            l[^1].Item2.Add((i + 1, x));
        }
        return l;
    }

    /// <summary>Dónde va cada parada en el dibujo: escala igual en los dos ejes, con margen. Y crece hacia abajo, como en el mapa del juego.</summary>
    internal static List<Point> Encajar(IReadOnlyList<ParadaMia> l, double ancho, double alto, double margen = 18)
    {
        float minX = l.Min(p => p.X), maxX = l.Max(p => p.X), minY = l.Min(p => p.Y), maxY = l.Max(p => p.Y);
        double w = Math.Max(1, maxX - minX), h = Math.Max(1, maxY - minY);
        double e = Math.Min((ancho - 2 * margen) / w, (alto - 2 * margen) / h);
        double ox = (ancho - w * e) / 2, oy = (alto - h * e) / 2;
        return l.Select(p => new Point(ox + (p.X - minX) * e, oy + (p.Y - minY) * e)).ToList();
    }

    private FrameworkElement Dibujo(int mapa, List<(int n, ParadaMia p)> paradas)
    {
        var acento = (Brush)FindResource("Acento");
        // Tan alto como pida la forma del tramo (una línea casi recta no necesita 240 px), entre 90 y 240
        var l = paradas.Select(x => x.p).ToList();
        double w = Math.Max(1, l.Max(p => p.X) - l.Min(p => p.X)), h = l.Max(p => p.Y) - l.Min(p => p.Y);
        double alto = Math.Clamp((Ancho - 36) * h / w + 36, 90, Alto);
        var c = new Canvas { Width = Ancho, Height = alto, ClipToBounds = true };
        var pts = Encajar(l, Ancho, alto);
        c.Children.Add(new Polyline { Points = new PointCollection(pts), Stroke = acento, StrokeThickness = 2, Opacity = 0.8, StrokeLineJoin = PenLineJoin.Round });
        // Con muchas paradas, el número de 5 en 5 (y la primera y la última) para que se lea
        int cada = paradas.Count > 20 ? 5 : 1;
        for (int i = 0; i < pts.Count; i++)
        {
            var (n, p) = paradas[i];
            bool nota = !string.IsNullOrEmpty(p.Nota), extremo = i == 0 || i == pts.Count - 1;
            double r = extremo ? 7 : 5;
            var punto = new Ellipse { Width = 2 * r, Height = 2 * r, Fill = extremo ? acento : nota ? Brushes.Gold : (Brush)FindResource("Fondo"), Stroke = acento, StrokeThickness = 2 };
            if (nota) punto.ToolTip = $"{n}: {p.Nota}";
            Canvas.SetLeft(punto, pts[i].X - r); Canvas.SetTop(punto, pts[i].Y - r);
            c.Children.Add(punto);
            if (extremo || nota || n % cada == 0)
            {
                var t = new TextBlock { Text = nota ? $"{n} ✎" : $"{n}", FontSize = 11, FontWeight = FontWeights.SemiBold };
                Canvas.SetLeft(t, pts[i].X + r + 1); Canvas.SetTop(t, pts[i].Y - r - 9);
                c.Children.Add(t);
            }
        }
        var ps = paradas.Select(x => x.p).ToList();
        double metros = Viaje.Distancia(ps.Min(p => p.X), 0, ps.Max(p => p.X), 0);
        var borde = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Child = c, Margin = new Thickness(0, 4, 0, 8), HorizontalAlignment = HorizontalAlignment.Left };
        borde.SetResourceReference(Border.BorderBrushProperty, "Borde");
        return new StackPanel { Children =
        {
            new TextBlock { Text = $"{Mapas.Buscar((uint)mapa)?.Nombre ?? $"Mapa {mapa}"} · paradas {paradas[0].n} a {paradas[^1].n}" + (metros >= 1 ? $" · de lado a lado, unos {Math.Round(metros / 10) * 10:0} m" : ""), Opacity = 0.8 },
            borde,
        } };
    }
}
