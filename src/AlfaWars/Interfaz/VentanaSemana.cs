using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Interfaz;

/// <summary>
/// 1.6: «Esta semana» en Hoy: lo que se reinicia el lunes de un vistazo (la Bóveda semanal frente a los días que quedan, las alas de
/// incursión que te faltan) y lo que tus objetivos piden fabricar 1 vez al día. Antes la semanal solo salía el último día.
/// </summary>
public partial class VentanaAlfa
{
    /// <summary>Todos los elementos de un tipo dentro de otro (para llegar a una tarjeta por su título).</summary>
    internal static IEnumerable<T> Todos<T>(DependencyObject d) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
        {
            var h = VisualTreeHelper.GetChild(d, i);
            if (h is T t) yield return t;
            foreach (var x in Todos<T>(h)) yield return x;
        }
    }

    private Border TarjetaSemana(DatosCuenta c)
    {
        var (_, semanal) = Estado.Reinicios();
        var s = new StackPanel();
        s.Children.Add(new TextBlock { Text = $"La semana se reinicia en {Estado.Duracion(semanal)} ({Estado.ProximosReinicios().semanal.ToString("dddd 'a las' HH:mm", Textos.Es)})",
            FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        var tres = new RejillaAdaptable { Columnas = 3 };

        // La Bóveda semanal frente a los días que quedan
        var bov = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        bov.Children.Add(new TextBlock { Text = "BÓVEDA SEMANAL", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 4) });
        if (c.BovedaSemanal is { } b)
        {
            int faltan = b.MetaTotal - b.MetaActual;
            int dias = Math.Max(1, (int)Math.Floor(semanal.TotalDays) + 1);   // con hoy
            bov.Children.Add(Linea(b.MetaActual >= b.MetaTotal ? (b.MetaReclamada ? "✔ Hecha y reclamada" : "🎁 Hecha: reclama el premio en el juego")
                : $"{b.MetaActual} de {b.MetaTotal} tareas · te {(faltan == 1 ? "falta 1" : $"faltan {faltan}")} en {Textos.N(dias, "día", "días")}"
                  + (faltan > dias ? $" (unas {Math.Ceiling(faltan / (double)dias):0} al día)" : "")));
            foreach (var t in b.Tareas.Where(t => !t.Reclamada && t.Actual < t.Total).Take(3))
                bov.Children.Add(new TextBlock { Text = $"○ {t.Titulo} ({t.Actual}/{t.Total})", FontSize = 11, Foreground = (Brush)FindResource("Tenue"), TextWrapping = TextWrapping.Wrap });
        }
        else bov.Children.Add(Linea("Aún sin datos de la Bóveda semanal."));
        tres.Children.Add(bov);

        // Las alas de incursión que te faltan
        var inc = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        inc.Children.Add(new TextBlock { Text = "INCURSIONES", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 4) });
        var alas = Diarios.Incursiones.Select(a => (a.nombre, hechos: a.encuentros.Count(e => Diarios.Hecho(c.IncursionesSemana, e.id)), total: a.encuentros.Length)).ToList();
        int hechas = alas.Count(a => a.hechos == a.total);
        inc.Children.Add(Linea($"{hechas} de {alas.Count} alas completas · {alas.Sum(a => a.hechos)} de {alas.Sum(a => a.total)} encuentros"));
        var faltanAlas = alas.Where(a => a.hechos < a.total).Select(a => a.nombre.Split(" · ")[0] + (a.hechos > 0 ? $" ({a.hechos}/{a.total})" : "")).ToList();
        if (faltanAlas.Count > 0)
            inc.Children.Add(new TextBlock { Text = "Te faltan: " + string.Join(", ", faltanAlas), FontSize = 11, Foreground = (Brush)FindResource("Tenue"), TextWrapping = TextWrapping.Wrap });
        tres.Children.Add(inc);

        // Lo que tus objetivos piden fabricar 1 vez al día
        var obj = new StackPanel();
        obj.Children.Add(new TextBlock { Text = "TUS OBJETIVOS", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 4) });
        var plazos = A.Objetivos.Select(id => Estado.Ruta(id)).OfType<NodoRuta>().Where(r => !r.Hecho)
            .Select(r => (r.Nombre, p: GeneradorRuta.Plazos(r))).Where(x => x.p.dias > 1 || x.p.bloqueos.Count > 0).ToList();
        if (plazos.Count == 0) obj.Children.Add(Linea(A.Objetivos.Count == 0 ? "No sigues ningún objetivo." : "Nada de tus objetivos tiene que esperar: todo se consigue con oro o jugando cuando quieras."));
        foreach (var (nombre, p) in plazos.OrderByDescending(x => x.p.dias).Take(3))
            obj.Children.Add(Linea($"«{nombre}»: " + (p.dias > 1 ? $"al menos {Textos.N(p.dias, "día", "días")} ({p.porQue} 1 vez al día)" : "")
                + (p.bloqueos.Count > 0 ? (p.dias > 1 ? " · " : "") + $"{Textos.N(p.bloqueos.Count, "paso", "pasos")} que hay que jugar" : "")));
        tres.Children.Add(obj);
        s.Children.Add(tres);
        return Tarjeta("ESTA SEMANA", s);
    }
}
