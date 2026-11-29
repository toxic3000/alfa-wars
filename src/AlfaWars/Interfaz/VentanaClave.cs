using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Api;

namespace AlfaWars.Interfaz;

/// <summary>Ventana para pegar, probar y guardar la API key de GW2.</summary>
public sealed class VentanaClave : Window
{
    private readonly TextBox _caja = new() { FontFamily = new FontFamily("Consolas"), Padding = new Thickness(4), Margin = new Thickness(0, 6, 0, 8) };
    private readonly TextBlock _resultado = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };

    public VentanaClave()
    {
        Title = "Alfa Wars · API key de Guild Wars 2";
        Width = 520; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true;
        // La clave guardada no se enseña (por si compartes pantalla o haces stream): solo sus últimos 4 caracteres
        var guardada = AlmacenClave.Cargar();
        var actual = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0),
            Text = guardada is { Length: > 4 } g ? $"Tienes una clave guardada (…{g[^4..]}). Déjalo vacío y pulsa «Probar y guardar» para comprobarla, o pega otra para cambiarla." : "" };

        var enlace = new TextBlock { Margin = new Thickness(0, 0, 0, 4) };
        var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("Crear una clave en account.arena.net/applications"))
            { NavigateUri = new Uri("https://account.arena.net/applications") };
        link.RequestNavigate += (_, e) => Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        enlace.Inlines.Add(link);

        var probar = new Button { Content = "Probar y guardar", Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 8, 0) };
        var borrar = new Button { Content = "Borrar clave", Padding = new Thickness(12, 4, 12, 4) };
        probar.Click += async (_, _) => await Probar();
        borrar.Click += (_, _) => { AlmacenClave.Guardar(null); CuentaGuardada.Borrar(); Comercio.Bazar.OlvidarCuenta(); _caja.Text = ""; _resultado.Text = "Clave borrada."; DialogResult = true; };

        Content = new StackPanel
        {
            Margin = new Thickness(16),
            Children =
            {
                new TextBlock { TextWrapping = TextWrapping.Wrap, Text =
                    "Pega tu API key. Alfa Wars solo la usa para leer tu cuenta (nunca cambia nada) y la guarda cifrada en este equipo.\n\n" +
                    "Al crearla, marca todos estos permisos:\n" + string.Join("\n", Permisos.Todos.Select(p => $"  • {p.permiso}: {p.para}")) },
                enlace, actual, _caja,
                new StackPanel { Orientation = Orientation.Horizontal, Children = { probar, borrar } },
                _resultado,
            },
        };
    }

    private async Task Probar()
    {
        var clave = _caja.Text.Trim();
        if (clave.Length == 0 && AlmacenClave.Cargar() is { } guardada) clave = guardada;   // comprobar la que ya tienes
        if (clave.Length == 0) { _resultado.Text = "Pega tu API key."; return; }
        _resultado.Text = "Comprobando…";
        try
        {
            var (nombre, permisos) = await ClienteGw2.Validar(clave);
            var faltan = Permisos.Faltan(permisos);
            AlmacenClave.Guardar(clave);
            Comercio.Bazar.OlvidarCuenta();   // otra clave puede ser otra cuenta
            _resultado.Text = $"✔ Clave \"{nombre}\" guardada." + (faltan.Count == 0 ? " Tiene todos los permisos."
                : "\nLe faltan permisos, y sin ellos no verás:\n" + string.Join("\n", faltan.Select(f => $"  • {f.permiso}: {f.para}")) +
                  "\nPuedes crear otra clave con todos y pegarla aquí.");
            await Task.Delay(faltan.Count == 0 ? 1200 : 6000);
            DialogResult = true;
        }
        catch (Exception ex) { _resultado.Text = "✖ " + ex.Message; }
    }
}
