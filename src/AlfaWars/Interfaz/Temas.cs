using System.Windows;
using System.Windows.Media;

namespace AlfaWars.Interfaz;

/// <summary>Una paleta de colores para toda la app (ventana y panel del juego).</summary>
public sealed record TemaColor(string Nombre, string Descripcion, string Fondo, string Fondo2, string Tarjeta, string TarjetaHover, string Borde,
    string Acento, string Texto, string Tenue);

/// <summary>
/// Temas de color. Se aplican al arrancar y también al momento desde Ajustes → Colores: las ventanas y los estilos piden sus
/// colores con DynamicResource, así que cambian solos al sustituirlos en el diccionario de Tema.xaml.
/// </summary>
public static class Temas
{
    public static readonly TemaColor[] Todos =
    {
        new("Jauría", "Verde de La Jauría (el de siempre)", "#151A16", "#1C221D", "#202721", "#28312A", "#323B33", "#8BE04E", "#E8EDE6", "#8F998F"),
        new("Océano", "Azul, tranquilo", "#121821", "#18202B", "#1C2532", "#243042", "#2E3B4E", "#5AB4FF", "#E6EDF5", "#8D9AAB"),
        new("Amatista", "Morado", "#16131C", "#1D1924", "#231E2C", "#2C2638", "#3A3249", "#B98CFF", "#EEE8F5", "#9C93A8"),
        new("Brasa", "Naranja cálido", "#1A1511", "#211B16", "#28201A", "#322820", "#43362A", "#FFA040", "#F5EDE4", "#A8998A"),
        new("Carmesí", "Rojo", "#1A1213", "#22191A", "#292021", "#33282A", "#46353A", "#FF6B78", "#F5E8E9", "#A8949A"),
        new("Grafito", "Gris neutro con turquesa", "#141516", "#1B1C1E", "#212325", "#2A2C2F", "#36393D", "#7FD8CF", "#ECEDEE", "#979A9E"),
        new("Alto contraste", "Negro, blanco y amarillo: para ver mejor", "#000000", "#0A0A0A", "#111111", "#1E1E1E", "#FFFFFF", "#FFE600", "#FFFFFF", "#D0D0D0"),
    };

    /// <summary>Colores de acento para elegir a mano (botones, pestaña activa, etiquetas, foco del teclado).</summary>
    public static readonly string[] Acentos = { "#8BE04E", "#5AB4FF", "#B98CFF", "#FFA040", "#FF6B78", "#7FD8CF", "#FFD166", "#FB6FAE", "#4BC0C0", "#E8EDE6" };

    public static TemaColor Elegido(string? nombre) => Todos.FirstOrDefault(t => t.Nombre == nombre) ?? Todos[0];

    public static Color ColorDe(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static bool HexValido(string? hex) =>
        hex is { Length: 7 } && hex[0] == '#' && hex.Skip(1).All(Uri.IsHexDigit);

    /// <summary>Mezcla dos colores (f = parte del segundo, 0…1).</summary>
    internal static Color Mezcla(Color a, Color b, double f) => Color.FromRgb(
        (byte)Math.Round(a.R + (b.R - a.R) * f), (byte)Math.Round(a.G + (b.G - a.G) * f), (byte)Math.Round(a.B + (b.B - a.B) * f));

    /// <summary>Contraste WCAG entre dos colores (1 = ninguno, 21 = negro sobre blanco). Texto normal: 4,5 o más.</summary>
    public static double Contraste(Color a, Color b)
    {
        static double Lum(Color c)
        {
            static double Canal(byte v) { double s = v / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
            return 0.2126 * Canal(c.R) + 0.7152 * Canal(c.G) + 0.0722 * Canal(c.B);
        }
        double l1 = Lum(a), l2 = Lum(b);
        return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
    }

    /// <summary>
    /// El color del texto encima del acento (botón principal, casillas marcadas): oscuro sobre acentos claros y blanco sobre
    /// los oscuros, el que más contraste dé. Así un acento elegido a mano nunca deja el botón ilegible.
    /// </summary>
    public static Color SobreAcento(Color acento)
    {
        var oscuro = ColorDe("#10200A");
        return Contraste(acento, oscuro) >= Contraste(acento, Colors.White) ? oscuro : Colors.White;
    }

    /// <summary>Los colores del tema (y el acento a mano, si es válido) como pinceles, por su nombre en Tema.xaml.</summary>
    public static Dictionary<string, object> Valores(TemaColor t, string? acentoPersonal)
    {
        var acento = ColorDe(HexValido(acentoPersonal) ? acentoPersonal! : t.Acento);
        var fondo = ColorDe(t.Fondo);
        SolidColorBrush P(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        return new()
        {
            ["CFondo"] = fondo,
            ["Fondo"] = P(fondo),
            ["Fondo2"] = P(ColorDe(t.Fondo2)),
            ["Tarjeta"] = P(ColorDe(t.Tarjeta)),
            ["TarjetaHover"] = P(ColorDe(t.TarjetaHover)),
            ["Borde"] = P(ColorDe(t.Borde)),
            ["Acento"] = P(acento),
            ["AcentoSuave"] = P(Mezcla(fondo, acento, 0.18)),
            ["SobreAcento"] = P(SobreAcento(acento)),
            ["Texto"] = P(ColorDe(t.Texto)),
            ["Tenue"] = P(ColorDe(t.Tenue)),
        };
    }

    /// <summary>
    /// Pone el tema en el diccionario de Tema.xaml. Debe hacerse antes de que se use ningún estilo: los estilos buscan sus colores
    /// en su mismo diccionario la primera vez que se crean.
    /// </summary>
    public static void Aplicar(ResourceDictionary tema, TemaColor t, string? acentoPersonal)
    {
        foreach (var (clave, valor) in Valores(t, acentoPersonal)) tema[clave] = valor;
    }

    /// <summary>Avisa cuando cambia el tema (el panel del juego rehace sus fondos semitransparentes).</summary>
    public static event Action? Cambiado;

    /// <summary>
    /// Cambia el tema con la app abierta: todo lo que pide sus colores con DynamicResource (los estilos y las ventanas) se repinta
    /// solo; lo que se dibuja desde el código se rehace con el aviso <see cref="Cambiado"/>.
    /// </summary>
    public static void AplicarAhora(Application app, TemaColor t, string? acentoPersonal)
    {
        if (Diccionario(app) is not { } d) return;
        var antes = Valores(Todos[0], null).Keys.ToDictionary(k => k, k => d[k]);
        Aplicar(d, t, acentoPersonal);
        // Lo dibujado desde el código guarda el pincel que había (o su color escrito a mano): se cambia por el nuevo
        var porPincel = new Dictionary<object, Brush>(ReferenceEqualityComparer.Instance);
        var porColor = new Dictionary<Color, Brush>();
        foreach (var (k, viejo) in antes)
        {
            if (viejo is not SolidColorBrush vb || d[k] is not Brush nuevo) continue;
            porPincel[vb] = nuevo;
            // Por color solo los neutros: el verde del acento de Jauría también significa «hecho» y no debe cambiar
            if (k is "Fondo" or "Fondo2" or "Tarjeta" or "TarjetaHover" or "Borde" or "Texto" or "Tenue") porColor.TryAdd(vb.Color, nuevo);
        }
        foreach (Window w in app.Windows) Repintar(w, porPincel, porColor, new HashSet<object>(ReferenceEqualityComparer.Instance));
        Cambiado?.Invoke();
    }

    /// <summary>Cambia, en todo un árbol de controles, los pinceles del tema anterior puestos a mano por los del nuevo.</summary>
    internal static void Repintar(DependencyObject o, IReadOnlyDictionary<object, Brush> porPincel, IReadOnlyDictionary<Color, Brush> porColor, HashSet<object> vistos)
    {
        if (!vistos.Add(o)) return;
        var cambios = new List<(DependencyProperty, Brush)>();
        var e = o.GetLocalValueEnumerator();
        while (e.MoveNext())
        {
            var v = e.Current;
            if (v.Property.ReadOnly || v.Value is not SolidColorBrush b) continue;
            if (porPincel.TryGetValue(b, out var n) || (b.Color.A == 255 && porColor.TryGetValue(b.Color, out n))) cambios.Add((v.Property, n));
        }
        foreach (var (p, n) in cambios) o.SetValue(p, n);
        foreach (var hijo in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) Repintar(hijo, porPincel, porColor, vistos);
        if (o is Visual or System.Windows.Media.Media3D.Visual3D)
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) Repintar(VisualTreeHelper.GetChild(o, i), porPincel, porColor, vistos);
    }

    /// <summary>El diccionario de Tema.xaml de la app (o null).</summary>
    public static ResourceDictionary? Diccionario(Application app) =>
        app.Resources.MergedDictionaries.FirstOrDefault(d => d.Source?.OriginalString.EndsWith("Tema.xaml", StringComparison.OrdinalIgnoreCase) == true);

    /// <summary>Un color con transparencia a partir de un pincel del tema (fondos del panel del juego).</summary>
    public static Brush ConAlfa(Brush b, byte alfa)
    {
        var c = b is SolidColorBrush s ? s.Color : Colors.Black;
        var r = new SolidColorBrush(Color.FromArgb(alfa, c.R, c.G, c.B)); r.Freeze();
        return r;
    }
}
