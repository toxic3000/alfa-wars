using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AlfaWars.Api;

namespace AlfaWars.Interfaz;

/// <summary>Ventana para pegar, probar y guardar la API key de GW2.</summary>
public sealed class VentanaClave : Window
{
    private readonly TextBox _caja = new() { FontFamily = new FontFamily("Consolas"), Padding = new Thickness(6, 5, 6, 5), Margin = new Thickness(0, 6, 0, 8) };
    // Modo para retransmitir (0.9.2): la clave se pega en una caja de puntos, para que no se vea en directo ni en capturas
    private readonly PasswordBox _oculta = new() { FontFamily = new FontFamily("Consolas"), Padding = new Thickness(6, 5, 6, 5), Margin = new Thickness(0, 6, 0, 8) };
    private readonly bool _ocultar = AlfaWars.Estado.Ajustes.OcultarCuenta;
    private Control Caja => _ocultar ? _oculta : _caja;
    private string Texto { get => _ocultar ? _oculta.Password : _caja.Text; set { if (_ocultar) _oculta.Password = value; else _caja.Text = value; } }
    private readonly TextBlock _resultado = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
    private readonly Button _probar = new() { Content = "Probar y guardar", Margin = new Thickness(0, 0, 8, 0) };

    public VentanaClave()
    {
        Title = "Alfa Wars · Clave de API de Guild Wars 2";
        Width = 560; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true;
        // Con el tema oscuro, como el resto de la app (antes: fondo blanco de Windows con el texto claro del tema, casi ilegible)
        SetResourceReference(BackgroundProperty, "Fondo");
        SetResourceReference(ForegroundProperty, "Texto");
        _probar.SetResourceReference(StyleProperty, "BotonPrincipal");
        Loaded += (_, _) => { if (Owner is not null) { WindowStartupLocation = WindowStartupLocation.CenterOwner; } Caja.Focus(); };
        // 0.9.7 · lector de pantalla: la caja dice qué es y el resultado se anuncia; Esc cierra
        System.Windows.Automation.AutomationProperties.SetName(_caja, "Clave de API");
        System.Windows.Automation.AutomationProperties.SetName(_oculta, "Clave de API (oculta)");
        var dejar = Anunciar.AlCambiar(_resultado);
        Closed += (_, _) => dejar();   // 0.9.9: si no, cada ventana de la clave cerrada se quedaba en memoria
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };

        // La clave guardada no se enseña (por si compartes pantalla o haces stream): solo sus últimos 4 caracteres
        var guardada = AlmacenClave.Cargar();
        var actual = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0),
            Text = guardada is { Length: > 4 } g ? $"Tienes una clave guardada{(_ocultar ? "" : $" (…{g[^4..]})")}. Déjalo vacío y pulsa «Probar y guardar» para comprobarla, o pega otra para cambiarla." : "" };
        actual.SetResourceReference(TextBlock.ForegroundProperty, "Tenue");

        var enlace = new TextBlock { Margin = new Thickness(0, 10, 0, 4) };
        var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("Crear una clave en account.arena.net/applications"))
            { NavigateUri = new Uri("https://account.arena.net/applications") };
        link.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Acento");
        link.RequestNavigate += (_, e) => Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        enlace.Inlines.Add(link);

        var pegar = new Button { Content = "📋  Pegar", Margin = new Thickness(0, 0, 8, 0), ToolTip = "Pegar la clave que copiaste" };
        pegar.Click += (_, _) => { try { if (Clipboard.ContainsText()) Texto = Limpiar(Clipboard.GetText()); } catch { } Caja.Focus(); };
        var borrar = new Button { Content = "Borrar clave", IsEnabled = guardada is not null, ToolTip = "Olvidar la clave guardada en este equipo" };
        _probar.Click += async (_, _) => await Probar();
        Caja.KeyDown += async (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; await Probar(); } };
        borrar.Click += (_, _) =>
        {
            if (MessageBox.Show(this, "¿Olvidar la clave de API guardada en este equipo? Alfa Wars dejará de ver tu cuenta hasta que pegues otra.", "Alfa Wars",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            AlmacenClave.Guardar(null); CuentaGuardada.Borrar(); Comercio.Bazar.OlvidarCuenta(); Texto = ""; _resultado.Text = "Clave borrada."; DialogResult = true;
        };

        var permisos = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), LineHeight = 19,
            Text = "Al crearla, marca todos estos permisos:\n" + string.Join("\n", Permisos.Todos.Select(p => $"  • {p.permiso}: {p.para}")) + "\n  • pvp (si quieres): tu JcJ en la pestaña Cuenta" };
        permisos.SetResourceReference(TextBlock.ForegroundProperty, "Tenue");

        Content = new StackPanel
        {
            Margin = new Thickness(20),
            Children =
            {
                new TextBlock { Text = "Conecta tu cuenta de Guild Wars 2", FontSize = 18, FontWeight = FontWeights.SemiBold },
                new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0), Text =
                    "Pega tu clave de API. Alfa Wars solo la usa para leer tu cuenta (nunca cambia nada) y la guarda cifrada en este equipo." },
                permisos, enlace, actual, Caja,
                new StackPanel { Orientation = Orientation.Horizontal, Children = { _probar, pegar, borrar } },
                _resultado,
            },
        };
    }

    /// <summary>Quita espacios, saltos de línea y comillas que se cuelan al copiar la clave.</summary>
    internal static string Limpiar(string texto) => Regex.Replace(texto ?? "", @"[\s""'«»]", "");

    // Clave normal: 8-4-4-4-20 + 8-4-4-4-12 (72 caracteres). Las subclaves (JWT: tres partes separadas por puntos) también valen.
    private static readonly Regex Formato = new(@"^[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{20}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}$");
    private static readonly Regex Subclave = new(@"^[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+$");

    /// <summary>Si no tiene la forma de una API key, por qué (sin preguntar a la API); null si parece buena.</summary>
    internal static string? ProblemaDeFormato(string clave)
    {
        if (Formato.IsMatch(clave) || Subclave.IsMatch(clave)) return null;
        if (Regex.IsMatch(clave, @"^.+\.\d{4}$")) return "Eso parece el nombre de tu cuenta (Nombre.1234). Lo que hace falta es la clave de API: una clave larga con guiones que creas en account.arena.net/applications.";
        if (clave.Length < 72) return $"La clave está incompleta: tiene {clave.Length} caracteres y una clave de API tiene 72 (con guiones). Cópiala entera desde account.arena.net/applications.";
        if (clave.Length > 72) return $"Sobran caracteres: tiene {clave.Length} y una clave de API tiene 72. ¿Pegaste dos veces o algo más junto a la clave?";
        return "Eso no tiene la forma de una clave de API (letras de la A a la F, números y guiones). Cópiala entera desde account.arena.net/applications.";
    }

    /// <summary>Un error de la API o de la red, dicho para personas (antes: «API de GW2 (401): Invalid access token» o el mensaje técnico de Windows).</summary>
    internal static string Explicar(Exception ex) => ex switch
    {
        InvalidOperationException e when e.Message.Contains("(401)") || e.Message.Contains("(400)") || e.Message.Contains("(403)")
            => "La API de GW2 no reconoce esa clave. Puede que la borraras en account.arena.net o que no esté completa: crea una nueva y pégala aquí.",
        InvalidOperationException e when e.Message.Contains("(429)") => "La API de GW2 pide esperar un poco (demasiadas consultas). Prueba en un minuto.",
        InvalidOperationException e when Regex.IsMatch(e.Message, @"\(5\d\d\)") => "La API de GW2 no responde ahora mismo (a veces está en mantenimiento). Prueba en un rato; tu clave no se ha perdido.",
        System.Net.Http.HttpRequestException or TaskCanceledException => "Sin conexión con la API de GW2. Revisa tu conexión a internet y vuelve a probar.",
        _ => "No se pudo comprobar la clave: " + Textos.Error(ex) + ".",
    };

    private bool _cerrarAlPulsar;

    private async Task Probar()
    {
        if (_cerrarAlPulsar) { DialogResult = true; return; }
        var clave = Limpiar(Texto);
        if (clave.Length == 0 && AlmacenClave.Cargar() is { } guardada) clave = guardada;   // comprobar la que ya tienes
        if (clave.Length == 0) { _resultado.Text = "Pega tu clave de API (puedes usar el botón «📋 Pegar»)."; return; }
        if (ProblemaDeFormato(clave) is { } problema) { _resultado.Text = "✖ " + problema; return; }
        if (Texto != clave && Texto.Length > 0) Texto = clave;
        _resultado.Text = "Comprobando…";
        _probar.IsEnabled = false;
        try
        {
            var (nombre, permisos) = await ClienteGw2.Validar(clave);
            var faltan = Permisos.Faltan(permisos);
            bool otra = AlmacenClave.Cargar() != clave;
            AlmacenClave.Guardar(clave);
            Comercio.Bazar.OlvidarCuenta();   // otra clave puede ser otra cuenta
            // 0.9.11: otra clave puede ser otra cuenta: lo de la anterior no se mezcla con la nueva si una parte falla al leerla
            // 0.9.12: y lo que sigues se vuelve a mirar con la cuenta nueva sin celebrar lo que esa cuenta ya tenía hecho
            if (otra) { CuentaGuardada.BorrarCopias(); AlfaWars.Estado.Cuenta = null; AlfaWars.Estado.ComprobarDeNuevo(); AlfaWars.Estado.Avisar(); }   // 0.9.14: y se repinta ya
            _resultado.Text = $"✔ Clave guardada para la cuenta «{Textos.Cuenta(nombre)}»." + (faltan.Count == 0 ? " Tiene todos los permisos."
                : "\nLe faltan permisos, y sin ellos no verás:\n" + string.Join("\n", faltan.Select(f => $"  • {f.permiso}: {f.para}")) +
                  "\nPuedes crear otra clave con todos y pegarla aquí.");
            // Si faltan permisos, la ventana no se cierra sola: antes se cerraba a los 6 s, antes de poder leer la lista
            if (faltan.Count > 0) { _probar.Content = "Cerrar"; _cerrarAlPulsar = true; return; }
            await Task.Delay(1200);
            if (IsLoaded && IsVisible) DialogResult = true;   // si ya la cerraste, no hay nada que cerrar (antes: falso «No se pudo comprobar»)
        }
        catch (Exception ex) { _resultado.Text = "✖ " + Explicar(ex); Registro.Escribir("API key: " + ex.Message); }
        finally { _probar.IsEnabled = true; }
    }
}
