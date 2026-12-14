using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using AlfaWars.Objetivos;

namespace AlfaWars.Interfaz;

/// <summary>
/// Filas, tarjetas y etiquetas que se pulsan: con el ratón y también con el teclado (Tab y luego Intro o Espacio), con el foco
/// visible. Antes muchas solo respondían al ratón (sugerencias, «¿dónde lo tengo?», personajes, equipo, pasos de logros…).
/// </summary>
/// <summary>0.9.7: que el lector de pantalla diga un texto cuando cambia (barra de abajo, resultado de probar la clave…).</summary>
public static class Anunciar
{
    /// <summary>Anuncia cada cambio del texto. Devuelve cómo dejar de hacerlo (para ventanas que se cierran: si no, se quedaban en memoria).</summary>
    public static Action AlCambiar(TextBlock t)
    {
        System.Windows.Automation.AutomationProperties.SetLiveSetting(t, System.Windows.Automation.AutomationLiveSetting.Polite);
        var dp = System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler aviso = (_, _) =>
        {
            if (t.Text.Length == 0) return;
            (System.Windows.Automation.Peers.UIElementAutomationPeer.FromElement(t) ?? System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(t))
                ?.RaiseAutomationEvent(System.Windows.Automation.Peers.AutomationEvents.LiveRegionChanged);
        };
        dp.AddValueChanged(t, aviso);
        return () => dp.RemoveValueChanged(t, aviso);
    }
}

/// <summary>
/// 0.9.8: una fila o tarjeta que se pulsa, envuelta para que el lector de pantalla la presente como botón con su nombre (y la pueda
/// pulsar). Un Border o un panel no existen para el lector: antes se llegaba con Tab y no se oía nada.
/// </summary>
public sealed class Pulsable : ContentControl
{
    private readonly Action _accion;

    public Pulsable(FrameworkElement contenido, Action accion, string nombre)
    {
        _accion = accion;
        // Lo que colocaba al contenido en su panel pasa al envoltorio
        DockPanel.SetDock(this, DockPanel.GetDock(contenido));
        Grid.SetRow(this, Grid.GetRow(contenido)); Grid.SetColumn(this, Grid.GetColumn(contenido));
        Content = contenido;
        contenido.Focusable = false;
        Focusable = true; IsTabStop = true;
        HorizontalContentAlignment = HorizontalAlignment.Stretch; VerticalContentAlignment = VerticalAlignment.Stretch;
        Cursor = System.Windows.Input.Cursors.Hand;
        ToolTip = contenido.ToolTip; contenido.ToolTip = null;
        if (Application.Current?.TryFindResource("FocoVisible") is Style foco) FocusVisualStyle = foco;
        System.Windows.Automation.AutomationProperties.SetName(this, nombre);
        MouseLeftButtonUp += (_, _) => _accion();
        KeyDown += (_, e) => { if (e.Key is System.Windows.Input.Key.Enter or System.Windows.Input.Key.Space) { _accion(); e.Handled = true; } };
    }

    internal void Pulsar() => _accion();

    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed class Peer(Pulsable p) : System.Windows.Automation.Peers.FrameworkElementAutomationPeer(p), System.Windows.Automation.Provider.IInvokeProvider
    {
        protected override System.Windows.Automation.Peers.AutomationControlType GetAutomationControlTypeCore() => System.Windows.Automation.Peers.AutomationControlType.Button;
        protected override string GetClassNameCore() => "Pulsable";
        public override object? GetPattern(System.Windows.Automation.Peers.PatternInterface i) => i == System.Windows.Automation.Peers.PatternInterface.Invoke ? this : base.GetPattern(i);
        public void Invoke() => p.Pulsar();
    }
}

/// <summary>
/// 0.9.8: el nombre de un botón para el lector de pantalla. Antes era siempre su globo de ayuda: «⧉ Código de chat» se oía como
/// «Copia el enlace…» y decir «pulsa Código de chat» con el control por voz no funcionaba. Ahora, su texto (sin el icono del
/// principio); si solo tiene un icono (⧉, ✕, ▲), su ayuda.
/// </summary>
public sealed class NombreBoton : System.Windows.Data.IMultiValueConverter
{
    public object Convert(object[] v, Type t, object p, System.Globalization.CultureInfo c) => Nombre(v.ElementAtOrDefault(0), v.ElementAtOrDefault(1));

    public static string Nombre(object? contenido, object? ayuda)
    {
        var texto = contenido switch { string s => s, TextBlock tb => tb.Text, _ => "" };
        int i = 0;
        while (i < texto.Length && !char.IsLetterOrDigit(texto[i])) i++;
        if (i < texto.Length) return texto[i..].Trim();
        return ayuda as string ?? texto.Trim();
    }

    public object[] ConvertBack(object v, Type[] t, object p, System.Globalization.CultureInfo c) => throw new NotSupportedException();
}

public static class Clic
{
    /// <summary>Envuelve una fila o tarjeta para que se pulse con ratón, teclado y lector de pantalla (0.9.8). Añade al panel lo que devuelve.</summary>
    public static Pulsable Boton(FrameworkElement el, Action accion, string nombre) => new(el, accion, nombre);

    public static T Hacer<T>(T el, Action accion) where T : FrameworkElement
    {
        el.Focusable = true;
        el.Cursor ??= System.Windows.Input.Cursors.Hand;
        if (Application.Current?.TryFindResource("FocoVisible") is Style foco) el.FocusVisualStyle = foco;
        el.MouseLeftButtonUp += (_, _) => accion();
        el.KeyDown += (_, e) => { if (e.Key is System.Windows.Input.Key.Enter or System.Windows.Input.Key.Space) { accion(); e.Handled = true; } };
        if (el.ToolTip is string ayuda) System.Windows.Automation.AutomationProperties.SetName(el, ayuda);
        return el;
    }
}

public static class Textos
{
    /// <summary>El nombre de tu cuenta tal como se enseña: «cuenta oculta» con el modo para retransmitir (Ajustes → Cuenta).</summary>
    public static string Cuenta(string? nombre) => Cuenta(nombre, AlfaWars.Estado.Ajustes.OcultarCuenta);
    public static string Cuenta(string? nombre, bool ocultar) => ocultar ? "cuenta oculta" : nombre ?? "";

    /// <summary>Español, para nombres de días y meses («lunes»), aunque Windows esté en otro idioma.</summary>
    public static readonly System.Globalization.CultureInfo Es = System.Globalization.CultureInfo.GetCultureInfo("es-ES");

    /// <summary>
    /// Copia al portapapeles. Si otro programa lo tiene abierto, se reintenta un momento; si aun así no se puede, devuelve false
    /// (antes el error se tragaba sin más y no salía «Copiado», ni en el atajo Ctrl+Alt+C).
    /// </summary>
    public static bool Copiar(string texto)
    {
        for (int i = 0; i < 5; i++)
        {
            try { System.Windows.Clipboard.SetText(texto); return true; }
            catch (System.Runtime.InteropServices.COMException) { Thread.Sleep(40); }
        }
        Api.Registro.Escribir("No se pudo copiar: el portapapeles está ocupado por otro programa");
        return false;
    }

    /// <summary>
    /// 3.7: qué hacer con un punto de ruta copiado. El código de chat es corto a propósito ([&amp;BM0CAAA=], 11 letras): el juego lo
    /// enseña así en el cuadro de escribir y solo al enviarlo se convierte en «[Punto de Ruta de…]». Sin explicarlo parecía que
    /// se había copiado a medias.
    /// </summary>
    public static string ComoPegar(string chat, string? nombre = null) =>
        $"⧉ Copiado {chat}{(nombre is { Length: > 0 } ? $" ({nombre})" : "")}\n" +
        "En el juego: Enter, Ctrl+V y Enter otra vez. Hasta enviarlo se ve el código tal cual: es normal, el juego lo convierte en el enlace" +
        (nombre is { Length: > 0 } ? $" [{nombre}]" : "") + " al enviarlo (lo ve el canal donde escribes). Clic en el enlace: el mapa se abre allí.";

    /// <summary>3.7: el código de chat limpio (la wiki trae alguno con un espacio delante) o null si no es un código.</summary>
    public static string? CodigoChat(string? chat) => chat?.Trim() is { Length: >= 5 } c && c.StartsWith("[&", StringComparison.Ordinal) && c.EndsWith(']') ? c : null;

    public static readonly Dictionary<string, (string nombre, string color)> Rarezas = new()
    {
        ["Junk"] = ("Basura", "#9A9A9A"), ["Basic"] = ("Básico", "#E8EDE6"), ["Fine"] = ("Bueno", "#62A4DA"),
        ["Masterwork"] = ("Obra maestra", "#3FB83A"), ["Rare"] = ("Raro", "#FCD00B"), ["Exotic"] = ("Exótico", "#FFA405"),
        ["Ascended"] = ("Ascendido", "#FB3E8D"), ["Legendary"] = ("Legendario", "#B57BFF"),
    };

    public static readonly Dictionary<string, string> Tipos = new()
    {
        ["Armor"] = "Armadura", ["Back"] = "Espalda", ["Bag"] = "Bolsa", ["Consumable"] = "Consumible",
        ["Container"] = "Contenedor", ["CraftingMaterial"] = "Material", ["Gathering"] = "Herramienta",
        ["Gizmo"] = "Artilugio", ["JadeTechModule"] = "Módulo", ["Key"] = "Llave", ["MiniPet"] = "Miniatura",
        ["PowerCore"] = "Núcleo", ["Relic"] = "Reliquia", ["Tool"] = "Herramienta", ["Trait"] = "Guía de rasgo",
        ["Trinket"] = "Abalorio", ["Trophy"] = "Trofeo", ["UpgradeComponent"] = "Mejora", ["Weapon"] = "Arma",
    };

    public static readonly Dictionary<string, (string nombre, string color)> Profesiones = new()
    {
        ["Guardian"] = ("Guardián", "#72C1D9"), ["Warrior"] = ("Guerrero", "#FFD166"), ["Engineer"] = ("Ingeniero", "#D09C59"),
        ["Ranger"] = ("Guardabosques", "#8CDC82"), ["Thief"] = ("Ladrón", "#C08F95"), ["Elementalist"] = ("Elementalista", "#F68A87"),
        ["Mesmer"] = ("Hipnotizador", "#B679D5"), ["Necromancer"] = ("Nigromante", "#52A76F"), ["Revenant"] = ("Retornado", "#D16E5A"),
    };
    public static readonly string[] ProfesionesPorId = { "", "Guardian", "Warrior", "Engineer", "Ranger", "Thief", "Elementalist", "Mesmer", "Necromancer", "Revenant" };

    /// <summary>Especializaciones de élite por su id (el que publica MumbleLink), con su nombre en español de la API.</summary>
    public static readonly Dictionary<int, string> Elites = new()
    {
        [5] = "Druida", [7] = "Temerario", [18] = "Berserker", [27] = "Cazadragones", [34] = "Segador", [40] = "Cronomante", [43] = "Chatarrero",
        [48] = "Tempestad", [52] = "Heraldo", [55] = "Bestialma", [56] = "Tejedor", [57] = "Holoartesano", [58] = "Certero", [59] = "Quimérico",
        [60] = "Azotador", [61] = "Rompehechizos", [62] = "Abrasador", [63] = "Renegado", [64] = "Augurador", [65] = "Subyugador", [66] = "Virtuoso",
        [67] = "Catalizador", [68] = "Jurafilos", [69] = "Justiciero", [70] = "Mechanista", [71] = "Espectro", [72] = "Indómito", [73] = "Trovador",
        [74] = "Paragón", [75] = "Amalgama", [76] = "Ritualista", [77] = "Anticuario", [78] = "Vendaval", [79] = "Conductor", [80] = "Evocador", [81] = "Luminaria",
    };

    /// <summary>«Guardián» o, si lleva una élite, «Guardián · Cazadragones».</summary>
    public static string ProfesionYElite(int profesion, int especializacion)
    {
        var prof = profesion is > 0 and < 10 ? Profesion(ProfesionesPorId[profesion]) : "";
        return Elites.TryGetValue(especializacion, out var e) ? (prof.Length > 0 ? $"{prof} · {e}" : e) : prof;
    }

    public static readonly Dictionary<string, string> Razas = new()
    {
        ["Asura"] = "Asura", ["Charr"] = "Charr", ["Human"] = "Humano", ["Norn"] = "Norn", ["Sylvari"] = "Sylvari",
    };

    public static readonly Dictionary<string, string> Disciplinas = new()
    {
        ["Armorsmith"] = "Forjador de armaduras", ["Artificer"] = "Artificiero", ["Chef"] = "Cocinero", ["Huntsman"] = "Cazador",
        ["Jeweler"] = "Joyero", ["Leatherworker"] = "Peletero", ["Tailor"] = "Sastre", ["Weaponsmith"] = "Armero", ["Scribe"] = "Escriba",
    };

    public static readonly Dictionary<string, string> Expansiones = new()
    {
        ["GuildWars2"] = "Guild Wars 2", ["HeartOfThorns"] = "Heart of Thorns", ["PathOfFire"] = "Path of Fire",
        ["EndOfDragons"] = "End of Dragons", ["SecretsOfTheObscure"] = "Secrets of the Obscure", ["JanthirWilds"] = "Janthir Wilds",
        ["VisionsOfEternity"] = "Visions of Eternity",
    };

    public static readonly Dictionary<string, string> Regiones = new()
    {
        ["Central Tyria"] = "Tyria central", ["Heart of Thorns"] = "Heart of Thorns", ["Path of Fire"] = "Path of Fire",
        ["Icebrood Saga"] = "Sangre y Hielo", ["End of Dragons"] = "End of Dragons",
        ["Secrets of the Obscure"] = "Secrets of the Obscure", ["Janthir Wilds"] = "Janthir Wilds", ["Visions of Eternity"] = "Visions of Eternity",
        // Los códigos que de verdad da la API (antes salían «Maguuma», «Desert», «Jade»… sin traducir)
        ["Tyria"] = "Tyria central", ["Maguuma"] = "Heart of Thorns", ["Desert"] = "Path of Fire", ["Tundra"] = "Sangre y Hielo",
        ["Jade"] = "End of Dragons", ["Sky"] = "Secrets of the Obscure", ["Wild"] = "Janthir Wilds", ["Magic"] = "Visions of Eternity",
    };

    public static string Tipo(string t) => Tipos.GetValueOrDefault(t, t);
    public static string Profesion(string p) => Profesiones.TryGetValue(p, out var x) ? x.nombre : p;
    public static string ColorProfesion(string p) => Profesiones.TryGetValue(p, out var x) ? x.color : "#8F998F";
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string, bool), Brush> _pinceles = new();
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Brush, string> _hexDe = new();

    /// <summary>De qué color escrito en el código salió un pincel (para rehacerlo al cambiar a un tema claro u oscuro).</summary>
    public static string? HexDe(Brush b) => _hexDe.TryGetValue(b, out var h) ? h : null;

    /// <summary>Un pincel de un color exacto, sin adaptar al tema (las muestras de Ajustes → Colores).</summary>
    public static Brush PincelFijo(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }

    /// <summary>
    /// Un pincel de un color, hecho una vez y congelado. Antes se creaba uno nuevo en cada llamada: miles al pintar Eventos u Oro,
    /// y en el panel del juego, 10 veces por segundo (el texto de tu personaje se volvía a dibujar sin cambiar nada).
    /// </summary>
    /// En un tema claro, el color se oscurece lo justo para leerse sobre fondo claro (ver <see cref="Temas.ParaTema"/>).
    public static Brush Pincel(string hex) => _pinceles.GetOrAdd((hex.ToUpperInvariant(), Temas.EsClaro), k =>
    {
        var b = new SolidColorBrush(Temas.ParaTema(Temas.ColorDe(k.Item1)));
        b.Freeze();
        _hexDe.AddOrUpdate(b, k.Item1);
        return b;
    });

    /// <summary>
    /// Un error dicho para personas, en una frase (antes se enseñaba el mensaje técnico, a veces en inglés o con rutas de Windows).
    /// El detalle sigue yendo al registro.
    /// </summary>
    public static string Error(Exception ex) => ex switch
    {
        // Un error HTTP con código no es «sin conexión»: una clave revocada o la API en mantenimiento se dicen como son
        System.Net.Http.HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.BadRequest }
            => "la clave de API no vale o le faltan permisos (Ajustes → 🔑 Clave de API)",
        System.Net.Http.HttpRequestException { StatusCode: System.Net.HttpStatusCode.TooManyRequests } => "demasiadas consultas a la API; prueba en un minuto",
        System.Net.Http.HttpRequestException { StatusCode: >= System.Net.HttpStatusCode.InternalServerError } => "la API de GW2 está en mantenimiento o sin servicio; prueba en un rato",
        System.Net.Http.HttpRequestException or TaskCanceledException => "sin conexión con la API de GW2; vuelve a intentarlo en un rato",
        InvalidOperationException e when e.Message.Contains("(401)") || e.Message.Contains("(403)") || e.Message.Contains("(400)") => "la clave de API no vale o le faltan permisos (Ajustes → 🔑 Clave de API)",
        // Mensajes que Alfa Wars ya escribe para personas (empiezan por «Tu clave…» o «Falta…»): tal cual
        InvalidOperationException e when e.Message.StartsWith("Tu clave") || e.Message.StartsWith("Falta") => e.Message.TrimEnd('.'),
        InvalidOperationException e when e.Message.Contains("(429)") => "demasiadas consultas a la API; prueba en un minuto",
        InvalidOperationException e when System.Text.RegularExpressions.Regex.IsMatch(e.Message, @"\(5\d\d\)") => "la API de GW2 está en mantenimiento o sin servicio; prueba en un rato",
        UnauthorizedAccessException => "Windows no deja escribir en esa carpeta",
        System.IO.IOException e when e.HResult is unchecked((int)0x80070070) or unchecked((int)0x80070027) => "no queda sitio en el disco",
        System.IO.IOException => "el archivo está en uso por otro programa",
        // Lo demás no se enseña en crudo (a veces sale en inglés o con rutas de Windows): el detalle está en el registro
        _ => "algo falló al leer los datos (mira Ajustes → «Abrir el registro de errores»)",
    };

    /// <summary>«1 paso», «3 pasos»: el número con la palabra en singular o plural (antes salía «1 pasos», «1 órdenes»…).</summary>
    public static string N(long n, string uno, string varios) => $"{n:N0} {(n == 1 ? uno : varios)}";
}

/// <summary>
/// Rejilla de tarjetas que quita columnas cuando no caben (ventana pequeña o texto al 130 %): antes las cifras se aplastaban
/// hasta «1 h 08…» o «9…». <see cref="Columnas"/> es el máximo; cada columna necesita al menos <see cref="AnchoMinimo"/>.
/// </summary>
public class RejillaAdaptable : System.Windows.Controls.Primitives.UniformGrid
{
    public int Columnas { get; set; } = 4;

    /// <summary>Ancho mínimo de cada columna; si es 0, se elige según cuántas columnas pide (tarjetas de cifra, de 3 o de 2).</summary>
    public double AnchoMinimo { get; set; }

    internal static int ColumnasPara(double ancho, int maximo, double minimo)
    {
        if (double.IsInfinity(ancho) || double.IsNaN(ancho) || ancho <= 0) return Math.Max(1, maximo);
        return Math.Clamp((int)(ancho / minimo), 1, Math.Max(1, maximo));
    }

    protected override Size MeasureOverride(Size disponible)
    {
        double minimo = AnchoMinimo > 0 ? AnchoMinimo : Columnas >= 4 ? 170 : Columnas == 3 ? 230 : 330;
        int n = ColumnasPara(disponible.Width, Columnas, minimo);
        if (Columns != n) Columns = n;
        return base.MeasureOverride(disponible);
    }
}

/// <summary>
/// El icono de una dirección, desde la copia guardada en el PC (y con su tamaño reducido). Antes las listas enlazaban la dirección
/// tal cual: cada fila descargaba y decodificaba el icono a tamaño completo, sin usar la copia del disco (y sin conexión, sin iconos).
/// </summary>
public sealed class Icono : IValueConverter
{
    public object? Convert(object v, Type t, object p, CultureInfo c) => v is string url && url.Length > 0 ? VentanaAlfa.Imagen(url) : null;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class ColorRareza : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) =>
        Textos.Pincel(Textos.Rarezas.TryGetValue(v as string ?? "", out var r) ? r.color : "#E8EDE6");
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class NombreRareza : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) =>
        Textos.Rarezas.TryGetValue(v as string ?? "", out var r) ? r.nombre : v ?? "";
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>« · nivel 80»; nada si el objeto no tiene nivel (antes salía «Nv 0»).</summary>
public sealed class TextoNivel : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) => v is int n && n > 0 ? $" · nivel {n}" : "";
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class ColorFuente : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) => Textos.Pincel(v is Fuente f ? f switch
    {
        Fuente.Tienes => "#8BE04E", Fuente.Receta => "#62A4DA", Fuente.Forja => "#B57BFF",
        Fuente.Coleccion => "#E0B04B", Fuente.Reciclar => "#4BC0C0", Fuente.Abrir => "#4BC0C0", Fuente.Bazar => "#FFA405", Fuente.Nota => "#3FB83A", _ => "#E0674B",
    } : "#8F998F");
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>Tarjeta clicable con icono, título y descripción (como las de Alfa Forever).</summary>
public sealed class Tesela : Border
{
    public event RoutedEventHandler? Click;

    // 0.9.7: un Border no se ve para el lector de pantalla; la tesela se presenta como un botón que se puede pulsar
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new PeerTesela(this);
    internal void Pulsar() => Click?.Invoke(this, new RoutedEventArgs());

    private sealed class PeerTesela(Tesela t) : System.Windows.Automation.Peers.FrameworkElementAutomationPeer(t), System.Windows.Automation.Provider.IInvokeProvider
    {
        protected override System.Windows.Automation.Peers.AutomationControlType GetAutomationControlTypeCore() => System.Windows.Automation.Peers.AutomationControlType.Button;
        protected override string GetClassNameCore() => "Tesela";
        protected override bool IsControlElementCore() => true;
        public override object? GetPattern(System.Windows.Automation.Peers.PatternInterface p) => p == System.Windows.Automation.Peers.PatternInterface.Invoke ? this : base.GetPattern(p);
        public void Invoke() => t.Pulsar();
    }
    public string Icono { set => _icono.Text = value; }
    public string Titulo { set { _titulo.Text = value; System.Windows.Automation.AutomationProperties.SetName(this, value); } }
    public string Texto { set => _texto.Text = value; }

    private readonly TextBlock _icono = new() { FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _titulo = new() { FontSize = 15, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _texto = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };

    public Tesela()
    {
        Background = (Brush)Application.Current.Resources["Tarjeta"];
        BorderBrush = (Brush)Application.Current.Resources["Borde"];
        _texto.Foreground = (Brush)Application.Current.Resources["Tenue"];
        BorderThickness = new Thickness(1);
        Padding = new Thickness(16);
        Margin = new Thickness(0, 0, 12, 12);
        Cursor = Cursors.Hand;
        var caja = new Border
        {
            Width = 36, Height = 36, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top,
            Background = (Brush)Application.Current.Resources["AcentoSuave"], Child = _icono,
        };
        var dock = new DockPanel();
        DockPanel.SetDock(caja, Dock.Left);
        dock.Children.Add(caja);
        dock.Children.Add(new StackPanel { Children = { _titulo, _texto } });
        Child = dock;
        MouseEnter += (_, _) => BorderBrush = (Brush)Application.Current.Resources["Acento"];
        MouseLeave += (_, _) => { if (!IsKeyboardFocused) BorderBrush = (Brush)Application.Current.Resources["Borde"]; };
        MouseLeftButtonUp += (s, e) => Click?.Invoke(this, new RoutedEventArgs());
        // Con teclado: se llega con Tab, se marca como al pasar el ratón y se abre con Enter o Espacio
        Focusable = true;
        FocusVisualStyle = null;
        GotKeyboardFocus += (_, _) => BorderBrush = (Brush)Application.Current.Resources["Acento"];
        LostKeyboardFocus += (_, _) => { if (!IsMouseOver) BorderBrush = (Brush)Application.Current.Resources["Borde"]; };
        KeyDown += (_, e) => { if (e.Key is Key.Enter or Key.Space) { Click?.Invoke(this, new RoutedEventArgs()); e.Handled = true; } };
    }
}

/// <summary>Chip de texto pequeño con borde de color.</summary>
public static class Chip
{
    public static Border Crear(string texto, string color) => new()
    {
        BorderBrush = Textos.Pincel(color), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(2),
        Padding = new Thickness(7, 2, 7, 2), Margin = new Thickness(0, 0, 6, 4),
        Child = new TextBlock { Text = texto, FontSize = 11, Foreground = Textos.Pincel(color) },
    };
}
