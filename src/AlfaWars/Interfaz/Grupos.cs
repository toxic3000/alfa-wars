using System.Windows;
using System.Windows.Controls;

namespace AlfaWars.Interfaz;

/// <summary>
/// 3.5: de 12 pestañas a 7 grupos. Arriba, los grupos; debajo, las secciones del grupo (si tiene más de una).
/// Las 12 pestañas de antes siguen existiendo por dentro (cada una con su página), así que nada cambia de sitio en el código.
/// </summary>
public partial class VentanaAlfa
{
    internal sealed record GrupoPestanas(string Nombre, string Icono, string Ayuda, string[] Pestanas);

    internal static readonly GrupoPestanas[] GruposDef =
    {
        new("Ahora", "✦", "Ahora: qué hacer y lo de hoy (Ctrl+1)", new[] { "Inicio", "Hoy" }),
        new("Eventos", "⏰", "Eventos: jefes del mundo y metaeventos, con su hora (Ctrl+2)", new[] { "Eventos" }),
        new("Mi cuenta", "🛡", "Mi cuenta: cartera, personajes y logros (Ctrl+3)", new[] { "Cuenta", "Personajes", "Logros" }),
        new("Oro", "◉", "Oro: qué vender, fabricar, revender y tu sesión de farmeo (Ctrl+4)", new[] { "Oro" }),
        new("Metas", "🚩", "Metas: lo que quieres conseguir, lo que sigues y las rutas por el mapa (Ctrl+5)", new[] { "Metas", "Objetivos", "Guias" }),
        new("Enciclopedia", "📖", "Enciclopedia: todos los objetos del juego y cómo se consiguen (Ctrl+6)", new[] { "Enciclopedia" }),
        new("Ajustes", "⚙", "Ajustes (Ctrl+,)", new[] { "Ajustes" }),
    };

    /// <summary>Las pestañas de dentro, en el orden de los grupos (Ctrl+Tab las recorre así).</summary>
    internal static readonly string[] OrdenPestanas = GruposDef.SelectMany(g => g.Pestanas).ToArray();

    internal static GrupoPestanas GrupoDe(string pestana) => GruposDef.First(g => g.Pestanas.Contains(pestana));

    private readonly Dictionary<string, string> _ultimaDelGrupo = new();
    private bool _pintandoGrupos;

    private void CrearGrupos()
    {
        foreach (var g in GruposDef)
        {
            var b = new RadioButton { Tag = g.Nombre, GroupName = "Grupos", Content = $"{g.Icono}  {g.Nombre}", ToolTip = g.Ayuda, Style = (Style)FindResource("Pestana") };
            System.Windows.Automation.AutomationProperties.SetName(b, g.Nombre);
            b.Checked += (_, _) =>
            {
                if (_pintandoGrupos) return;
                var destino = _ultimaDelGrupo.TryGetValue(g.Nombre, out var u) ? u : g.Pestanas[0];
                Pestana(destino).IsChecked = true;
            };
            Grupos.Children.Add(b);
        }
        // Las secciones, un poco más pequeñas que los grupos
        foreach (RadioButton r in Pestanas.Children) { r.FontSize = 13; r.Margin = new Thickness(0, 0, 2, 0); }
    }

    internal RadioButton Pestana(string tag) => Pestanas.Children.OfType<RadioButton>().First(r => (string)r.Tag == tag);

    /// <summary>Marca el grupo de la pestaña abierta y enseña solo sus secciones.</summary>
    private void PintarGrupos()
    {
        if (Grupos is null || Grupos.Children.Count == 0) return;
        var abierta = Pestanas.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true);
        if (abierta is null) return;
        var g = GrupoDe((string)abierta.Tag);
        _ultimaDelGrupo[g.Nombre] = (string)abierta.Tag;
        _pintandoGrupos = true;
        try { foreach (RadioButton b in Grupos.Children) b.IsChecked = (string)b.Tag == g.Nombre; }
        finally { _pintandoGrupos = false; }
        foreach (RadioButton r in Pestanas.Children) r.Visibility = g.Pestanas.Contains((string)r.Tag) ? Visibility.Visible : Visibility.Collapsed;
        Pestanas.Visibility = g.Pestanas.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
    }
}
