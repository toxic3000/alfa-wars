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
        AjBasico.Children.Clear();
        AjBasico.Children.Add(Opcion("🔕  Silencio: dentro del juego, nada que no pida (ni avisos ni propuestas)", A.Silencio, v => A.Silencio = v));
        AjBasico.Children.Add(Opcion("Enseñar el lobo dentro del juego (clic: abre el menú; arrástralo para moverlo)", A.LoboEnJuego, v => A.LoboEnJuego = v));
        AjBasico.Children.Add(Opcion("Pintar el camino en el suelo del juego (flechas y faro)", A.CaminoEnJuego, v => A.CaminoEnJuego = v));
        AjBasico.Children.Add(Opcion($"Proponerme ir a un jefe que va a empezar (como mucho {Panel.MaxPropuestas} por partida; si dejas pasar {Panel.MaxIgnoradas}, hasta mañana)", A.ProponerEventos, v => A.ProponerEventos = v));
        var sitio = new Button { Content = "Volver a poner el lobo en su sitio", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) };
        sitio.Click += (_, _) => { A.LoboX = A.LoboY = -1; A.Guardar(); PieEstado.Text = "El lobo vuelve a su sitio, junto a los iconos del juego."; };
        AjustesJuego.Children.Add(sitio);

        AjustesJuego.Children.Add(Opcion("Enseñar el cuadro pequeño: adónde ir y qué sigue (arrástralo para moverlo)", A.GuiaEnJuego, v => A.GuiaEnJuego = v));
        var sitioGuia = new Button { Content = "Volver a poner el cuadro en su sitio", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) };
        sitioGuia.Click += (_, _) => { A.GuiaX = A.GuiaY = -1; A.Guardar(); PieEstado.Text = "El cuadro vuelve arriba, en el centro del juego."; };
        AjustesJuego.Children.Add(sitioGuia);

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
        // 3.2: calibrar con el juego en vez de a ojo
        var calibrar = new Button { Content = "🎯  Calibrar con el juego…", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Abre el mapa del juego, pon el ratón encima de tu personaje y pulsa Ctrl+Alt+C: el ajuste sale solo" };
        var estado = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = (System.Windows.Media.Brush)FindResource("Tenue"), Margin = new Thickness(0, 0, 0, 8) };
        calibrar.Click += (_, _) =>
        {
            if (Panel.Abierto?.EnJuego is not { } sj) { estado.Text = "Lo de dentro del juego aún no está listo: abre Guild Wars 2 y vuelve a probar."; return; }
            if (sj.Calibrando) { sj.CancelarCalibrar(); calibrar.Content = "🎯  Calibrar con el juego…"; return; }
            if (calibrar.Content is string c && c.StartsWith("✕")) { calibrar.Content = "🎯  Calibrar con el juego…"; estado.Text = "Calibración cancelada: pasaron 3 minutos sin el clic."; return; }
            if (Panel.Abierto is { CalibrarPosible: false })
            { estado.Text = "No se puede calibrar: Ctrl+Alt+C lo tiene otro programa (o choca con AltGr en tu teclado). Ciérralo, vuelve a abrir Alfa Wars y prueba otra vez; mientras, usa la barra de arriba."; return; }
            calibrar.Content = "✕  Cancelar la calibración";
            estado.Text = "Ve al juego y abre el mapa grande (M). Arrastra el mapa para que tu personaje quede lejos del centro, pon el ratón justo encima de su flecha y pulsa Ctrl+Alt+C. Tienes 3 minutos.";
            sj.EmpezarCalibrar((texto, ajuste) => Dispatcher.BeginInvoke(() =>
            {
                estado.Text = texto;
                if (ajuste is double v)
                {
                    A.RutaAjuste = v; A.Guardar();
                    s.Value = v; valor.Text = $"{v:0.00}";
                    calibrar.Content = "🎯  Calibrar con el juego…";
                    PieEstado.Text = $"✔ Ruta calibrada: ajuste {v:0.00}";
                }
                else if (!sj.Calibrando) calibrar.Content = "🎯  Calibrar con el juego…";
            }));
        };
        AjustesJuego.Children.Add(calibrar);
        AjustesJuego.Children.Add(estado);
    }
}
