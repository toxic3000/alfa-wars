using System.Windows;
using System.Windows.Controls;

namespace AlfaWars.Interfaz;

/// <summary>3.8: de dónde sale una cifra. La misma marca en toda la app.</summary>
public enum Origen { Cuenta, Medido, Wiki, Bazar, Estimado }

public static class MarcaOrigen
{
    public static (string signo, string nombre, string color, string que) De(Origen o) => o switch
    {
        Origen.Cuenta => ("●", "de tu cuenta", "#8BE04E", "Leído de tu cuenta con la API oficial"),
        Origen.Medido => ("●", "medido por ti", "#62A4DA", "Medido mientras juegas; se queda en tu PC"),
        Origen.Bazar => ("●", "del Bazar", "#E0B04B", "Precios del Bazar; cambian a cada rato"),
        Origen.Wiki => ("●", "de la wiki", "#B57BFF", "De la wiki de GW2 o de datos incluidos en Alfa Wars"),
        _ => ("○", "estimado", "#B4C0B4", "Cuenta aproximada: puede no coincidir con lo que te pase a ti"),
    };

    /// <summary>La explicación al pasar el ratón, con la fecha si se sabe.</summary>
    public static string Ayuda(Origen o, DateTime? fecha = null) => De(o).que + (fecha is { } f ? $" · {f:dd/MM HH:mm}" : "") + ".";

    /// <summary>Una marca pequeña para poner junto a una cifra.</summary>
    public static TextBlock Crear(Origen o, DateTime? fecha = null, bool conNombre = true)
    {
        var (signo, nombre, color, _) = De(o);
        var t = new TextBlock { Text = conNombre ? $"{signo} {nombre}" : signo, FontSize = 10.5, Foreground = Textos.Pincel(color), ToolTip = Ayuda(o, fecha), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(t, nombre + ". " + Ayuda(o, fecha));
        return t;
    }
}
