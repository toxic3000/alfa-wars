using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace AlfaWars.Interfaz;

/// <summary>
/// 1.7: una gráfica de línea sencilla (sin paquetes): el valor de tu cuenta, el avance de un objetivo o tus puntos de logro con el tiempo.
/// Enseña el mínimo y el máximo, el último punto marcado y, al pasar el ratón, el día y el valor más cercanos. Las rayas verticales
/// (Cortes) marcan días donde cambió la forma de contar: la diferencia de ese día no es ganancia ni pérdida.
/// </summary>
public sealed class Grafica : FrameworkElement
{
    public IReadOnlyList<(DateTime dia, double valor)> Puntos { get; set; } = Array.Empty<(DateTime, double)>();
    public IReadOnlyList<DateTime> Cortes { get; set; } = Array.Empty<DateTime>();
    public Func<double, string> Formato { get; set; } = v => v.ToString("N0");
    public Brush? Color { get; set; }
    public double? Minimo { get; set; }
    public double? Maximo { get; set; }

    private int? _cerca;

    public Grafica()
    {
        Height = 120;
        ClipToBounds = true;
        Focusable = false;
        MouseMove += (_, e) =>
        {
            var c = Cercano(e.GetPosition(this).X);
            if (c == _cerca) return;   // solo si cambia el punto (antes se redibujaba con cada píxel)
            _cerca = c;
            ToolTip = c is int i ? $"{Puntos[i].dia.ToString("ddd d MMM", Textos.Es)}: {Formato(Puntos[i].valor)}" : null;
            InvalidateVisual();
        };
        MouseLeave += (_, _) => { _cerca = null; InvalidateVisual(); };
    }

    private const double Izq = 4, Der = 4, Arriba = 16, Abajo = 16;

    private (double min, double max) Rango()
    {
        double min = Minimo ?? Puntos.Min(p => p.valor), max = Maximo ?? Puntos.Max(p => p.valor);
        if (max - min < 1e-9) { min -= 1; max += 1; }
        return (min, max);
    }

    /// <summary>Por la fecha (no por la posición): los días sin datos y las semanas del historial antiguo ocupan lo que les toca.</summary>
    private double X(int i)
    {
        if (Puntos.Count == 1) return ActualWidth / 2;
        double total = (Puntos[^1].dia - Puntos[0].dia).TotalDays;
        if (total <= 0) return Izq + i * (ActualWidth - Izq - Der) / (Puntos.Count - 1);
        return Izq + (Puntos[i].dia - Puntos[0].dia).TotalDays / total * (ActualWidth - Izq - Der);
    }
    private double Y(double v, double min, double max) => Arriba + (1 - (v - min) / (max - min)) * (ActualHeight - Arriba - Abajo);

    private int? Cercano(double x)
    {
        if (Puntos.Count == 0 || ActualWidth <= 0) return null;
        int mejor = 0;
        for (int i = 1; i < Puntos.Count; i++) if (Math.Abs(X(i) - x) < Math.Abs(X(mejor) - x)) mejor = i;
        return mejor;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var tenue = TryFindResource("Tenue") as Brush ?? Brushes.Gray;
        var color = Color ?? TryFindResource("Acento") as Brush ?? Brushes.LightGreen;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));   // que el ratón se note en todo el área
        if (Puntos.Count == 0)
        {
            dc.DrawText(Texto("Aún no hay días guardados", tenue), new Point(Izq, ActualHeight / 2 - 8));
            return;
        }
        var (min, max) = Rango();
        var rejilla = new Pen(tenue, 0.5) { DashStyle = DashStyles.Dot };
        dc.DrawLine(rejilla, new Point(Izq, Y(max, min, max)), new Point(ActualWidth - Der, Y(max, min, max)));
        dc.DrawLine(rejilla, new Point(Izq, Y(min, min, max)), new Point(ActualWidth - Der, Y(min, min, max)));
        dc.DrawText(Texto(Formato(max), tenue), new Point(Izq, 0));
        dc.DrawText(Texto(Formato(min), tenue), new Point(Izq, ActualHeight - Abajo + 2));
        var indice = new Dictionary<DateTime, int>();
        for (int i = 0; i < Puntos.Count; i++) indice.TryAdd(Puntos[i].dia.Date, i);
        foreach (var c in Cortes)
            if (indice.TryGetValue(c.Date, out var k))
                dc.DrawLine(new Pen(tenue, 1) { DashStyle = DashStyles.Dash }, new Point(X(k), Arriba), new Point(X(k), ActualHeight - Abajo));
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(new Point(X(0), Y(Puntos[0].valor, min, max)), false, false);
            for (int i = 1; i < Puntos.Count; i++) g.LineTo(new Point(X(i), Y(Puntos[i].valor, min, max)), true, true);
        }
        geo.Freeze();
        dc.DrawGeometry(null, new Pen(color, 2) { LineJoin = PenLineJoin.Round }, geo);
        int ultimo = Puntos.Count - 1;
        dc.DrawEllipse(color, null, new Point(X(ultimo), Y(Puntos[ultimo].valor, min, max)), 3.5, 3.5);
        if (_cerca is int sel)
        {
            var pt = new Point(X(sel), Y(Puntos[sel].valor, min, max));
            dc.DrawLine(new Pen(tenue, 1), new Point(pt.X, Arriba), new Point(pt.X, ActualHeight - Abajo));
            dc.DrawEllipse(null, new Pen(color, 2), pt, 5, 5);
        }
    }

    private FormattedText Texto(string t, Brush b) =>
        new(t, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 10, b, VisualTreeHelper.GetDpi(this).PixelsPerDip);
}
