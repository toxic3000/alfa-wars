using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using AlfaWars.Exploracion;

namespace AlfaWars.Interfaz;

/// <summary>Lo común a las ventanitas de dentro del juego: sin marco, encima, y sin quitarle el teclado al juego.</summary>
public abstract class VentanaJuego : Window
{
    private static readonly Dictionary<string, Brush> _pinceles = new();
    protected static Brush Pincel(string h)
    {
        if (_pinceles.TryGetValue(h, out var ya)) return ya;
        var b = new SolidColorBrush(VisualRuta.DeHex(h)); b.Freeze();
        return _pinceles[h] = b;
    }
    protected static readonly Brush Fondo = Pincel("#F2121712"), Blanco = Brushes.White, Tenue = Pincel("#B4C0B4"), Suave = Pincel("#22FFFFFF");
    protected static readonly FontFamily Simbolos = new("Segoe UI Symbol, Segoe UI Emoji");

    protected VentanaJuego()
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true;
        ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; FontFamily = new FontFamily("Segoe UI");
        SourceInitialized += (_, _) => Superposicion.Estilo(this, atravesar: false);
    }

    /// <summary>3.9: lo grande que se ve, como el panel: tu escala y la de la interfaz del juego. Antes el cuadro y el menú tenían siempre el mismo tamaño.</summary>
    public double Escala { get; private set; } = 1;
    public void Escalar(double e)
    {
        e = Math.Clamp(e, 0.6, 1.9);
        if (Math.Abs(e - Escala) < 0.01 || Content is not FrameworkElement c) return;
        Escala = e;
        c.LayoutTransform = Math.Abs(e - 1) < 0.01 ? Transform.Identity : new ScaleTransform(e, e);
        AlEscalar();
    }
    protected virtual void AlEscalar() { }

    protected static TextBlock Texto(double tam, Brush b, bool negrita = false) => new()
    { FontSize = tam, Foreground = b, FontWeight = negrita ? FontWeights.Bold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis };

    /// <summary>Un botón redondeado que se marca al pasar el ratón.</summary>
    protected static Border Boton(UIElement dentro, Action al, string nombre, double radio = 8, string fondo = "#22FFFFFF", Brush? resalte = null)
    {
        var b = new Border { Child = dentro, CornerRadius = new CornerRadius(radio), Background = Pincel(fondo), Cursor = Cursors.Hand, BorderThickness = new Thickness(1.5), BorderBrush = Brushes.Transparent, ToolTip = nombre };
        AutomationProperties.SetName(b, nombre);
        b.MouseEnter += (_, _) => b.BorderBrush = resalte ?? Brushes.White;
        b.MouseLeave += (_, _) => b.BorderBrush = Brushes.Transparent;
        b.MouseLeftButtonDown += (_, e) => e.Handled = true;   // que no arrastre la ventana
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; al(); };
        return b;
    }
}

/// <summary>
/// 3.3: el cuadro pequeño del juego. Solo adónde ir (una flecha grande y los metros) y el próximo paso. Los botones salen al pasar el
/// ratón. Sin ruta no se ve (salvo un aviso, unos segundos). Se arrastra a donde quieras.
/// </summary>
public sealed class GuiaJuego : VentanaJuego
{
    private const double Ancho = 330;
    private readonly RotateTransform _giro = new();
    private readonly Path _flecha;
    private readonly Ellipse _aro;
    private readonly TextBlock _icono, _donde, _que, _metros, _luego, _aviso, _atajoTexto, _ofertaTexto;
    private readonly Border _barra, _marco, _cajaAviso, _cajaOferta, _atajo;
    private readonly UniformGrid _botones = new() { Rows = 1, Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
    private readonly StackPanel _ruta = new();
    private readonly DispatcherTimer _relojAviso = new();
    private DateTime _ofertaHasta;
    private Action? _si;
    private Punto? _copiar;
    private Action<double, double>? _guardar;
    private Rect _juego;
    private bool _arrastrando;
    private EstadoGuia? _estadoBotones;
    private bool _haySeguir, _varios, _vuelta;

    public Action? AlHecho, AlSaltar, AlParar, AlSeguir, AlFijar, AlVuelta;
    // 3.8: una pregunta con sus botones debajo de la ruta (no la tapa): la prueba guiada y «¿Atascado?»
    private readonly Border _cajaPregunta;
    private readonly TextBlock _preguntaTitulo, _preguntaTexto;
    private readonly UniformGrid _preguntaBotones = new() { Columns = 2, Margin = new Thickness(0, 8, -6, -6) };
    private DateTime _preguntaHasta;
    private bool _fijar;
    public Action<bool>? AlVotar;   // 3.5: 👍 / 👎 a la flecha
    private readonly Border _voto;
    public Action<Punto>? AlCopiar;

    public GuiaJuego()
    {
        Title = "Alfa Wars (guía)";
        Width = Ancho; SizeToContent = SizeToContent.Height;
        _flecha = new Path { Data = Geometry.Parse("M 0,-24 L 17,20 L 0,10 L -17,20 Z"), StrokeThickness = 1.5, Stroke = Brushes.Black, RenderTransform = _giro };
        var lienzo = new Canvas { Width = 0, Height = 0, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { _flecha } };
        _aro = new Ellipse { StrokeThickness = 3, Fill = Pincel("#55000000") };
        _icono = Texto(30, Blanco); _icono.HorizontalAlignment = HorizontalAlignment.Center; _icono.VerticalAlignment = VerticalAlignment.Center; _icono.FontFamily = Simbolos;
        var brujula = new Grid { Width = 68, Height = 68, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Children = { _aro, _icono, lienzo } };
        DockPanel.SetDock(brujula, Dock.Left);

        _donde = Texto(16, Blanco, true); _que = Texto(12.5, Tenue); _metros = Texto(24, Blanco, true); _luego = Texto(12, Tenue);
        _metros.LineHeight = 27; _metros.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _ruta.Children.Add(new DockPanel { Children = { brujula, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _metros, _donde, _que } } } });
        _atajoTexto = Texto(12.5, Pincel("#FFE7A3"));
        _atajo = Boton(_atajoTexto, () => { if (_copiar is { } p) AlCopiar?.Invoke(p); }, "Copia el código del punto de ruta. En el juego: Enter, Ctrl+V y Enter; al enviarlo sale el enlace: haz clic en él y el mapa se abre allí", 7, "#33FFC24B");
        _atajo.Padding = new Thickness(9, 4, 9, 4); _atajo.Margin = new Thickness(0, 8, 0, 0);
        _ruta.Children.Add(_atajo);
        _luego.Margin = new Thickness(2, 7, 0, 0);
        _ruta.Children.Add(_luego);
        _barra = new Border { CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left, Height = 4 };
        _ruta.Children.Add(new Grid { Height = 4, Margin = new Thickness(0, 8, 0, 0), Children = { new Border { CornerRadius = new CornerRadius(2), Background = Suave }, _barra } });
        _ruta.Children.Add(_botones);
        // 3.5: la primera vez en cada ruta, ¿te llevó bien la flecha? Un 👎 guarda dónde, para arreglarlo
        var bien = Boton(Centro("👍 Sí", "#FFFFFF"), () => AlVotar?.Invoke(true), "Sí, me llevó bien");
        var mal = Boton(Centro("👎 No", "#FFFFFF"), () => AlVotar?.Invoke(false), "No: apuntaba mal");
        bien.Width = mal.Width = 64; mal.Margin = new Thickness(6, 0, 0, 0);
        var pregunta = Texto(12.5, Tenue); pregunta.Text = "¿Te llevó bien la flecha?"; pregunta.VerticalAlignment = VerticalAlignment.Center;
        var votos = new StackPanel { Orientation = Orientation.Horizontal, Children = { bien, mal } }; DockPanel.SetDock(votos, Dock.Right);
        _voto = new Border { Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed, Child = new DockPanel { Children = { votos, pregunta } } };
        _ruta.Children.Add(_voto);

        _ofertaTexto = Texto(14.5, Blanco, true); _ofertaTexto.TextWrapping = TextWrapping.Wrap;
        var si = Boton(Centro("✔  Sí, guíame", "#101410"), () => { var a = _si; QuitarOferta(); a?.Invoke(); }, "Sí, guíame", 8, "#8BE04E");
        var no = Boton(Centro("Ahora no", "#FFFFFF"), QuitarOferta, "Ahora no");
        no.Margin = new Thickness(8, 0, 0, 0);
        _cajaOferta = new Border { Visibility = Visibility.Collapsed, Child = new StackPanel { Children = { _ofertaTexto, new UniformGrid { Rows = 1, Margin = new Thickness(0, 10, 0, 0), Children = { si, no } } } } };

        _preguntaTitulo = Texto(14, Blanco, true); _preguntaTitulo.TextWrapping = TextWrapping.Wrap;
        _preguntaTexto = Texto(12.5, Tenue); _preguntaTexto.TextWrapping = TextWrapping.Wrap; _preguntaTexto.Margin = new Thickness(0, 3, 0, 0);
        _cajaPregunta = new Border { Background = Fondo, CornerRadius = new CornerRadius(12), BorderBrush = Pincel("#62A4DA"), BorderThickness = new Thickness(1.5), Padding = new Thickness(13, 10, 13, 11), Margin = new Thickness(0, 6, 0, 0),
            Visibility = Visibility.Collapsed, Child = new StackPanel { Children = { _preguntaTitulo, _preguntaTexto, _preguntaBotones } } };

        _marco = new Border { Background = Fondo, CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1.5), Padding = new Thickness(13, 11, 13, 11), Child = new StackPanel { Children = { _ruta, _cajaOferta } }, Cursor = Cursors.SizeAll };
        _aviso = Texto(13.5, Blanco, true); _aviso.TextWrapping = TextWrapping.Wrap;
        _cajaAviso = new Border { Background = Fondo, CornerRadius = new CornerRadius(10), BorderBrush = Pincel("#E0B04B"), BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 6, 0, 0), Child = _aviso, Visibility = Visibility.Collapsed };
        Content = new StackPanel { Children = { _marco, _cajaPregunta, _cajaAviso } };

        MouseEnter += (_, _) => VerBotones(true);
        MouseLeave += (_, _) => VerBotones(false);
        // 3.6: sin DragMove (activaba el cuadro y el juego perdía el teclado)
        ArrastreSinFoco.Conectar(_marco, this, movido =>
        {
            if (!movido) return;   // un clic sin mover no lo deja fijo
            var m = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
            var p = m.Transform(new Point(Left, Top));
            _guardar?.Invoke(Math.Max(0, p.X - _juego.X), Math.Max(0, p.Y - _juego.Y));
        }, a => _arrastrando = a);
        _relojAviso.Tick += (_, _) => { _relojAviso.Stop(); _cajaAviso.Visibility = Visibility.Collapsed; };
    }

    private static TextBlock Centro(string t, string color) => new() { Text = t, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Pincel(color), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 6) };

    private void VerBotones(bool ver) =>
        _botones.Visibility = ver && _ruta.Visibility == Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;

    private void PonerBotones(EstadoGuia e, string? seguir)
    {
        bool varios = Explorador.Pendientes().Count > 1;
        bool fijar = e == EstadoGuia.Terminado && AlFijar is not null && PuedeFijar;
        bool vuelta = e == EstadoGuia.Terminado && AlVuelta is not null && Objetivos.Farmeo.Guiando;   // 4.0
        if (_estadoBotones == e && _haySeguir == seguir is not null && _varios == varios && _fijar == fijar && _vuelta == vuelta) return;
        _fijar = fijar; _estadoBotones = e; _haySeguir = seguir is not null; _varios = varios; _vuelta = vuelta;
        _botones.Children.Clear();
        void Uno(string t, string ayuda, Action a) { var b = Boton(Centro(t, "#FFFFFF"), a, ayuda); b.Margin = new Thickness(_botones.Children.Count == 0 ? 0 : 6, 0, 0, 0); _botones.Children.Add(b); }
        if (e == EstadoGuia.Terminado)
        {
            if (vuelta) Uno("🌾 Vuelta hecha", "Acabaste una vuelta de farmeo: se apunta y te llevo al principio otra vez", () => AlVuelta?.Invoke());
            if (fijar) Uno("📍 Es aquí", "Estás en el sitio del evento: la próxima vez la flecha te trae justo aquí", () => AlFijar?.Invoke());
            if (seguir is not null) Uno("▶ Seguir", seguir, () => AlSeguir?.Invoke());
            Uno("✕ Cerrar", "Quitar la ruta", () => AlParar?.Invoke());
        }
        else
        {
            Uno("✔ Hecho", "Ya lo hice: al siguiente", () => AlHecho?.Invoke());
            if (varios) Uno("⏭ Luego", "Dejarlo para el final", () => AlSaltar?.Invoke());
            Uno("■ Parar", "Dejar de guiarme", () => AlParar?.Invoke());
        }
    }

    /// <summary>3.8: estás en el mapa del evento al que te llevó: se puede fijar su sitio.</summary>
    public bool PuedeFijar { get; set; }

    public void Preguntar(string titulo, string texto, IEnumerable<(string rotulo, string ayuda, Action al)> botones, TimeSpan dura)
    {
        _preguntaTitulo.Text = titulo; _preguntaTexto.Text = texto; _preguntaTexto.Visibility = texto.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        _preguntaBotones.Children.Clear();
        foreach (var (rotulo, ayuda, al) in botones)
        {
            var b = Boton(Centro(rotulo, "#FFFFFF"), () => { QuitarPregunta(); al(); }, ayuda);
            b.Margin = new Thickness(0, 0, 6, 6); _preguntaBotones.Children.Add(b);
        }
        _preguntaHasta = dura == TimeSpan.MaxValue ? DateTime.MaxValue : DateTime.UtcNow + dura;
    }
    public bool Preguntando => DateTime.UtcNow < _preguntaHasta;
    public void QuitarPregunta() => _preguntaHasta = DateTime.MinValue;

    /// <summary>3.5: enseña o quita la pregunta «¿Te llevó bien la flecha?».</summary>
    public void PedirVoto(bool ver)
    {
        var v = ver ? Visibility.Visible : Visibility.Collapsed;
        if (_voto.Visibility != v) _voto.Visibility = v;
    }

    /// <summary>Un aviso, unos segundos, debajo del cuadro (o solo, si no hay ruta).</summary>
    public void Aviso(string t, TimeSpan dura)
    {
        _aviso.Text = t; _cajaAviso.Visibility = Visibility.Visible;
        _relojAviso.Stop(); _relojAviso.Interval = dura; _relojAviso.Start();
    }

    /// <summary>«¿Te guío por este mapa?», 20 segundos.</summary>
    public void Ofrecer(string t, Action si, int segundos = 20) { _ofertaTexto.Text = t; _si = si; _ofertaHasta = DateTime.UtcNow.AddSeconds(segundos); }
    /// <summary>Hay una pregunta puesta ahora mismo (no se pisa con otra).</summary>
    public bool Ofreciendo => DateTime.UtcNow < _ofertaHasta;
    public void QuitarOferta() { _si = null; _ofertaHasta = DateTime.MinValue; }

    /// <summary>Pinta el paso. Devuelve si hay algo que enseñar.</summary>
    public bool Pintar(PasoGuia? p, string? seguir = null)
    {
        bool oferta = (p is null || p.Estado == EstadoGuia.Terminado) && DateTime.UtcNow < _ofertaHasta;
        if (oferta) p = null;   // entraste en otro mapa: la pregunta, en vez del «¡terminado!» del anterior
        _cajaPregunta.Visibility = Preguntando ? Visibility.Visible : Visibility.Collapsed;
        _ruta.Visibility = p is null ? Visibility.Collapsed : Visibility.Visible;
        _cajaOferta.Visibility = oferta ? Visibility.Visible : Visibility.Collapsed;
        _marco.Visibility = p is not null || oferta ? Visibility.Visible : Visibility.Collapsed;
        if (p is null) { _marco.BorderBrush = Pincel("#668BE04E"); return oferta || Preguntando || _cajaAviso.Visibility == Visibility.Visible; }
        var color = Pincel(p.Tipo is { } t ? VisualRuta.Color(t) : "#8BE04E");
        bool ir = p.Estado == EstadoGuia.Ir;
        _aro.Stroke = color; _flecha.Fill = color; _metros.Foreground = color; _barra.Background = color;
        _marco.BorderBrush = ir && p.Metros < 15 ? color : Pincel("#33FFFFFF");
        _flecha.Visibility = ir ? Visibility.Visible : Visibility.Collapsed;
        _icono.Visibility = ir ? Visibility.Collapsed : Visibility.Visible;
        _icono.Text = p.Estado == EstadoGuia.OtroMapa ? "➤" : p.Icono; _icono.Foreground = color;
        _giro.Angle = p.Angulo;
        _metros.Text = p.Metros < 8 ? (p.Altura.Length > 0 && p.Altura[0] is '▲' or '▼' ? "Justo aquí, en otra altura" : "¡Es aquí!") : p.Metros >= 1000 ? $"{p.Metros / 1000:0.0} km" : $"{p.Metros:0} m";
        _metros.Visibility = ir ? Visibility.Visible : Visibility.Collapsed;
        _donde.Text = p.Estado == EstadoGuia.OtroMapa ? "Ve a " + p.Donde : ir ? $"{p.Icono}  {p.Donde}" : p.Donde;
        // De lejos basta con adónde; qué hacer allí, al llegar. 4.1: tu nota de la parada, todo el camino (es para prepararte)
        _que.Text = string.Join("\n", new[] { p.Reloj, p.Altura, !ir || (p.Metros < 40 && p.Reloj.Length == 0) || p.Que.StartsWith(PasoGuia.MarcaNota, StringComparison.Ordinal) ? p.Que : "" }.Where(x => x.Length > 0));
        _que.Visibility = _que.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _copiar = p.Atajo;
        _atajo.Visibility = p.Atajo is null ? Visibility.Collapsed : Visibility.Visible;
        if (p.Atajo is { } w) _atajoTexto.Text = ir ? "⚡ Más rápido: " + w.Nombre : "✈ Viaja a: " + w.Nombre;   // 4.1.1: en otro mapa, el camino es el aro dorado (al pulsar, se copia su código por si lo quieres en el chat)
        var luego = seguir is not null ? seguir : p.Luego.Length == 0 ? "" : (p.Estado == EstadoGuia.OtroMapa ? "Allí: " : "Luego: ") + p.Luego;
        _luego.Text = luego; _luego.Visibility = luego.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        _barra.Width = (Ancho - 29) * Math.Clamp(p.Avance, 0, 1);
        PonerBotones(p.Estado, seguir);
        VerBotones(p.Estado == EstadoGuia.Terminado || IsMouseOver || (ir && p.Metros < 20));
        return true;
    }

    protected override void AlEscalar() => Width = Ancho * Escala;

    /// <summary>Arriba en el centro del juego, o donde lo dejaste.</summary>
    public void Colocar(Point pos, bool centrado, Rect juego, Action<double, double> guardar)
    {
        _juego = juego; _guardar = guardar;
        if (_arrastrando) return;
        double x = centrado ? pos.X - Width / 2 : pos.X;
        if (!(Math.Abs(Left - x) <= 0.5)) Left = x;   // también si aún no tiene sitio (NaN)
        if (!(Math.Abs(Top - pos.Y) <= 0.5)) Top = pos.Y;
    }
}

/// <summary>Un mosaico del menú: icono grande, nombre y, debajo, cuánto queda.</summary>
public sealed record Mosaico(string Icono, string Nombre, string Debajo, string Color, Action Al);

/// <summary>3.3: el menú del lobo: «¿Qué quieres hacer?», con mosaicos grandes y pocas palabras.</summary>
public sealed class MenuJuego : VentanaJuego
{
    private readonly TextBlock _titulo = Texto(17, Blanco, true);
    private readonly StackPanel _cuerpo = new() { Margin = new Thickness(0, 10, 0, 0) };
    private readonly Border _atras;
    private Action? _alAtras;

    public MenuJuego()
    {
        Title = "Alfa Wars (menú)";
        SizeToContent = SizeToContent.WidthAndHeight;
        _atras = Boton(new TextBlock { Text = "‹", FontSize = 20, Foreground = Blanco, Margin = new Thickness(9, -3, 9, 2) }, () => _alAtras?.Invoke(), "Atrás");
        _atras.Margin = new Thickness(0, 0, 10, 0);
        var cerrar = Boton(new TextBlock { Text = "✕", FontSize = 13, Foreground = Tenue, Margin = new Thickness(8, 4, 8, 4) }, Hide, "Cerrar el menú");
        DockPanel.SetDock(cerrar, Dock.Right); DockPanel.SetDock(_atras, Dock.Left);
        _titulo.VerticalAlignment = VerticalAlignment.Center;
        Content = new Border
        {
            Background = Fondo, CornerRadius = new CornerRadius(16), BorderBrush = Pincel("#668BE04E"), BorderThickness = new Thickness(1.5), Padding = new Thickness(16),
            Child = new StackPanel { Width = 396, Children = { new DockPanel { Children = { cerrar, _atras, _titulo } }, _cuerpo } },
        };
    }

    public void Pagina(string titulo, IEnumerable<Mosaico> mosaicos, string? nota = null, Action? atras = null, (string texto, Action al)? siguiendo = null, bool enFilas = false, Mosaico? grande = null)
    {
        _titulo.Text = titulo; _alAtras = atras; _atras.Visibility = atras is null ? Visibility.Collapsed : Visibility.Visible;
        _cuerpo.Children.Clear();
        if (siguiendo is { } s)
        {
            var parar = Boton(new TextBlock { Text = "■ Parar", FontSize = 12.5, Foreground = Blanco, Margin = new Thickness(10, 4, 10, 4) }, s.al, "Dejar de guiarme", 7, "#55FF6B6B");
            DockPanel.SetDock(parar, Dock.Right);
            var t = Texto(13, Pincel("#8BE04E"), true); t.Text = "▶ " + s.texto; t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(0, 0, 8, 0);
            _cuerpo.Children.Add(new DockPanel { Margin = new Thickness(0, 0, 0, 10), Children = { parar, t } });
        }
        if (nota is not null) _cuerpo.Children.Add(new TextBlock { Text = nota, TextWrapping = TextWrapping.Wrap, FontSize = 13, Foreground = Tenue, Margin = new Thickness(0, 0, 0, 10) });
        if (grande is not null)
        {
            // 3.4: lo primero del menú, a todo lo ancho
            var dentroGrande = new StackPanel { Margin = new Thickness(12, 9, 12, 10) };
            dentroGrande.Children.Add(new TextBlock { Text = $"{grande.Icono}  {grande.Nombre}", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = Pincel("#101410"), TextAlignment = TextAlignment.Center });
            if (grande.Debajo.Length > 0) dentroGrande.Children.Add(new TextBlock { Text = grande.Debajo, FontSize = 12, Foreground = Pincel("#101410"), TextAlignment = TextAlignment.Center });
            var g = Boton(dentroGrande, grande.Al, grande.Nombre, 12, grande.Color);
            g.Margin = new Thickness(0, 0, 0, 10);
            _cuerpo.Children.Add(g);
        }
        System.Windows.Controls.Panel panel = enFilas ? new StackPanel() : new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, -8, -8) };
        foreach (var m in mosaicos)
        {
            var color = Pincel(m.Color);
            var icono = new TextBlock { Text = m.Icono, FontSize = enFilas ? 22 : 36, Foreground = color, FontFamily = Simbolos, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center };
            var nombre = new TextBlock { Text = m.Nombre, FontSize = 13.5, FontWeight = FontWeights.SemiBold, Foreground = Blanco, TextWrapping = TextWrapping.Wrap, TextAlignment = enFilas ? TextAlignment.Left : TextAlignment.Center };
            var debajo = new TextBlock { Text = m.Debajo, Visibility = enFilas && m.Debajo.Length == 0 ? Visibility.Collapsed : Visibility.Visible, FontSize = 11.5, Foreground = color, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = enFilas ? TextAlignment.Left : TextAlignment.Center, Margin = new Thickness(0, 2, 0, 0) };
            FrameworkElement dentro;
            if (enFilas)
            {
                icono.Width = 40; DockPanel.SetDock(icono, Dock.Left);
                dentro = new DockPanel { Margin = new Thickness(6, 9, 10, 9), Children = { icono, new StackPanel { Children = { nombre, debajo } } } };
            }
            else
            {
                icono.Height = 50; icono.LineHeight = 50; icono.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
                dentro = new StackPanel { Height = 112, Margin = new Thickness(4, 8, 4, 4), Children = { icono, nombre, debajo } };
            }
            var b = Boton(dentro, m.Al, m.Nombre, 12, "#1CFFFFFF", color);
            b.Margin = enFilas ? new Thickness(0, 0, 0, 6) : new Thickness(0, 0, 8, 8);
            panel.Children.Add(b);
        }
        _cuerpo.Children.Add(panel);
    }
}
