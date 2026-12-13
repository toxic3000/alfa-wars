using System.IO;
using System.Windows;
using System.Windows.Controls;
using AlfaWars.Api;
using AlfaWars.Exploracion;
using AlfaWars.Guias;
using AlfaWars.Datos;
using Microsoft.Win32;

namespace AlfaWars.Interfaz;

/// <summary>
/// 4.0: tus rutas (las que guardaste de tus partidas grabadas): pasarlas a tu gremio como archivo, abrir las que te pasen y
/// borrarlas. El archivo lleva solo el nombre, los minutos y los sitios: nada tuyo.
/// </summary>
public sealed class VentanaMisRutas : Window
{
    private readonly StackPanel _lista = new();
    private readonly TextBlock _estado = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0), MinHeight = 20 };

    public VentanaMisRutas()
    {
        Title = "Alfa Wars · Tus rutas"; Width = 620; Height = 520; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "Fondo"); SetResourceReference(ForegroundProperty, "Texto");
        var importar = new Button { Content = "📂  Abrir una ruta que te pasaron…", Padding = new Thickness(12, 5, 12, 5), HorizontalAlignment = HorizontalAlignment.Left };
        importar.Click += (_, _) => Importar();
        var ayuda = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10),
            Text = "Tus vueltas grabadas, con flechas (en el juego: lobo → Más → Tus rutas). «Pasar» la guarda como archivo para dársela a alguien de tu gremio, por Discord por ejemplo: lleva solo el nombre, los minutos, los sitios y tus notas de las paradas, nada más.",
        };
        var d = new DockPanel { Margin = new Thickness(16) };
        DockPanel.SetDock(ayuda, Dock.Top); DockPanel.SetDock(importar, Dock.Top); DockPanel.SetDock(_estado, Dock.Bottom);
        d.Children.Add(ayuda); d.Children.Add(importar); d.Children.Add(_estado);
        d.Children.Add(new ScrollViewer { Content = _lista, Margin = new Thickness(0, 10, 0, 0), VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = d;
        Pintar();
    }

    private static Progreso A => Estado.Ajustes;

    private void Pintar()
    {
        _lista.Children.Clear();
        if (A.MisRutas.Count == 0)
        {
            _lista.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "Aún no tienes rutas. Graba una vuelta (lobo → Más → Grabar partida) y guárdala en Ajustes → Salud → Repetir → «Guardar como ruta tuya», o abre una que te pasen." });
            return;
        }
        foreach (var r in A.MisRutas.ToList())
        {
            // 4.1: verla dibujada antes de seguirla (sobre todo si te la pasaron) y ponerle notas
            var ver = new Button { Content = "✎ Ver y anotar…", Padding = new Thickness(10, 3, 10, 3), ToolTip = "El dibujo del mapa con las paradas numeradas, y una nota por parada" };
            ver.Click += (_, _) => { new VentanaRutaVer(r, () => { A.Guardar(); Pintar(); _estado.Text = $"✔ Notas de «{r.Nombre}» guardadas."; }) { Owner = this }.ShowDialog(); };
            System.Windows.Automation.AutomationProperties.SetName(ver, "Ver y anotar la ruta " + r.Nombre);
            var pasar = new Button { Content = "⇪ Pasar…", Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(6, 0, 0, 0), ToolTip = "Guardarla como archivo para dársela a otro jugador" };
            pasar.Click += (_, _) => Exportar(r);
            var borrar = new Button { Content = "Borrar", Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(6, 0, 0, 0) };
            borrar.Click += (_, _) => { A.MisRutas.Remove(r); A.Guardar(); Pintar(); _estado.Text = $"Borrada «{r.Nombre}»."; };
            System.Windows.Automation.AutomationProperties.SetName(pasar, "Pasar la ruta " + r.Nombre);
            System.Windows.Automation.AutomationProperties.SetName(borrar, "Borrar la ruta " + r.Nombre);
            var botones = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { ver, pasar, borrar } };
            DockPanel.SetDock(botones, Dock.Right);
            var texto = new StackPanel { Children =
            {
                new TextBlock { Text = "⛳ " + r.Nombre, FontSize = 15, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = $"{r.Paradas.Count} paradas · unos {r.Minutos} min" + (r.Paradas.Count(p => !string.IsNullOrEmpty(p.Nota)) is int notas and > 0 ? $" · {Textos.N(notas, "nota", "notas")}" : ""), Opacity = 0.75 },
            } };
            _lista.Children.Add(new DockPanel { Margin = new Thickness(0, 0, 0, 10), Children = { botones, texto } });
        }
    }

    private void Exportar(RutaMia r)
    {
        var d = new SaveFileDialog { FileName = MisRutas.Archivo(r), DefaultExt = MisRutas.Extension, Filter = $"Ruta de Alfa Wars (*{MisRutas.Extension})|*{MisRutas.Extension}" };
        if (d.ShowDialog(this) != true) return;
        try { File.WriteAllText(d.FileName, MisRutas.Exportar(r), new System.Text.UTF8Encoding(false)); Usos.Contar("ruta pasada"); _estado.Text = $"✔ Guardada en {Path.GetFileName(d.FileName)}. Quien la abra en su Alfa Wars (Ajustes → Salud → Tus rutas → Abrir) la sigue con flechas."; }
        catch (Exception ex) { _estado.Text = "No se pudo guardar: " + Textos.Error(ex); }
    }

    private void Importar()
    {
        var d = new OpenFileDialog { Filter = $"Ruta de Alfa Wars (*{MisRutas.Extension})|*{MisRutas.Extension}|Todos los archivos|*.*" };
        if (d.ShowDialog(this) != true) return;
        try
        {
            if (new FileInfo(d.FileName).Length > 200_000) { _estado.Text = "Ese archivo es demasiado grande para ser una ruta."; return; }
            if (MisRutas.Importar(File.ReadAllText(d.FileName), DateTime.Now, out var error) is not { } r) { _estado.Text = error; return; }
            MisRutas.Guardar(A.MisRutas, r); A.Guardar(); Usos.Contar("ruta abierta"); Pintar();
            _estado.Text = $"✔ «{r.Nombre}» ya está en tus rutas, con {r.Paradas.Count} paradas. En el juego: lobo → Más → Tus rutas.";
        }
        catch (Exception ex) { _estado.Text = "No se pudo abrir: " + Textos.Error(ex); }
    }
}
