using System.Windows;
using System.Windows.Controls;

namespace AlfaWars.Interfaz;

/// <summary>3.1: Ajustes → Dentro del juego: el lobo (y volver a ponerlo en su sitio) y la ruta en el mapa y el minimapa, con su ajuste.</summary>
public partial class VentanaAlfa
{
    private void PintarAjustesJuego()
    {
        AjustesJuego.Children.Clear();
        CheckBox Opcion(string texto, bool valor, Action<bool> cambiar)
        {
            var c = new CheckBox { Content = texto, IsChecked = valor, Margin = new Thickness(0, 0, 0, 8) };
            c.Click += (_, _) => { cambiar(c.IsChecked == true); A.Guardar(); };
            return c;
        }
        AjustesJuego.Children.Add(Opcion("Enseñar el lobo dentro del juego (clic: abre el menú; Mayús + arrastrar: moverlo)", A.LoboEnJuego, v => A.LoboEnJuego = v));
        var sitio = new Button { Content = "Volver a poner el lobo en su sitio", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) };
        sitio.Click += (_, _) => { A.LoboX = A.LoboY = -1; A.Guardar(); PieEstado.Text = "El lobo vuelve a su sitio, junto a los iconos del juego."; };
        AjustesJuego.Children.Add(sitio);
        AjustesJuego.Children.Add(Opcion("Pintar la ruta de tu guía sobre el mapa del juego (al abrirlo)", A.RutaEnJuego, v => A.RutaEnJuego = v));
        AjustesJuego.Children.Add(Opcion("También sobre el minimapa", A.RutaEnMinimapa, v => A.RutaEnMinimapa = v));
        AjustesJuego.Children.Add(new TextBlock { Text = "Ajuste de la escala de la ruta (si los puntos no caen en su sitio)", Foreground = (System.Windows.Media.Brush)FindResource("Tenue") });
        var fila = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        var valor = new TextBlock { Width = 50, TextAlignment = TextAlignment.Right, Text = $"{A.RutaAjuste:0.00}" };
        DockPanel.SetDock(valor, Dock.Right); fila.Children.Add(valor);
        var s = new Slider { Minimum = 0.5, Maximum = 1.5, Value = A.RutaAjuste, SmallChange = 0.01, LargeChange = 0.05 };
        System.Windows.Automation.AutomationProperties.SetName(s, "Ajuste de la escala de la ruta");
        s.ValueChanged += (_, e) => { A.RutaAjuste = Math.Round(e.NewValue, 2); valor.Text = $"{A.RutaAjuste:0.00}"; GuardarLuego(); };
        fila.Children.Add(s);
        AjustesJuego.Children.Add(fila);
    }
}
