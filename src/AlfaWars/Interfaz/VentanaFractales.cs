using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Datos;

namespace AlfaWars.Interfaz;

/// <summary>1.1: «Fractales de hoy» en Hoy: los T4 y los recomendados del día, la agonía que aconseja el juego y tu nivel.</summary>
public partial class VentanaAlfa
{
    private Border? TarjetaFractales(Api.DatosCuenta? c)
    {
        var ahora = DateTime.UtcNow;
        if (Fractales.Hoy(ahora) is not { } hoy) return null;
        var s = new StackPanel();
        if (c is { NivelFractales: > 0 } cu)
            s.Children.Add(new TextBlock
            {
                Text = $"Tu nivel de fractales: {cu.NivelFractales}" + (cu.NivelFractales < 76 ? $" · para los T4 necesitas llegar a 76 (te faltan {76 - cu.NivelFractales})" : " · puedes hacer los T4"),
                FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap,
            });

        void Fila(StackPanel donde, Fractales.Fractal f, string prefijo)
        {
            var t = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 3) };
            t.Inlines.Add(new System.Windows.Documents.Run(prefijo + f.Nombre));
            t.Inlines.Add(new System.Windows.Documents.Run($" · escala {f.Escala}" + (f.Agonia > 0 ? $" · agonía {f.Agonia}" : "")) { Foreground = (Brush)FindResource("Tenue") });
            if (f.Inestabilidades.Count > 0 && f.Escala >= 26)
                t.ToolTip = "Inestabilidades que pueden salir en este fractal (las de cada día no se publican):\n· " + string.Join("\n· ", f.Inestabilidades);
            System.Windows.Automation.AutomationProperties.SetName(t, $"{f.Nombre}, escala {f.Escala}" + (f.Agonia > 0 ? $", agonía recomendada {f.Agonia}" : ""));
            donde.Children.Add(t);
        }

        s.Children.Add(new TextBlock { Text = "T4 DEL DÍA (con los T4 te llevas también los T1, T2 y T3)", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 4) });
        foreach (var f in hoy.t4) Fila(s, f, "◆ ");
        s.Children.Add(new TextBlock { Text = "RECOMENDADOS", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 8, 0, 4) });
        foreach (var f in hoy.recomendados) Fila(s, f, "◇ ");
        s.Children.Add(new TextBlock
        {
            Text = $"Cambian a las {Fractales.Cambio(ahora):HH:mm} (tu hora). La agonía es la que aconseja el juego para esa escala. Pasa el ratón por un fractal para ver qué inestabilidades pueden salir.",
            Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0),
        });
        return Tarjeta("FRACTALES DE HOY", s);
    }
}
