using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Personajes;

namespace AlfaWars.Interfaz;

/// <summary>
/// 1.4: comparar la build activa de un personaje con la de una guía (Snow Crows, MetaBattle, Hardstuck…): pegas su código de build y
/// te dice qué especialización, rasgo o habilidad cambiar. También copia el código de tu build para pegarlo en el juego o pasárselo a
/// alguien. El código del juego no lleva el equipo: de eso se enseña lo que llevas para compararlo con la guía a mano.
/// </summary>
public partial class VentanaAlfa
{
    private Dictionary<int, JsonElement> _mascotasPj = new();

    private static BuildIds Ids(Ficha f, Build b) => new(f.Profesion,
        b.Especializaciones.Select(e => (e.Id, e.Rasgos)).ToList(), b.Habilidades, b.Leyendas ?? Array.Empty<int>(), b.Mascotas ?? Array.Empty<int>())
        { HabilidadesAgua = b.HabilidadesAgua, LeyendasAgua = b.LeyendasAgua, MascotasAgua = b.MascotasAgua };

    private int _comparacion;   // la última comparación pedida (un doble clic no deja el resultado de la anterior)

    private string NombreBuild(string tipo, int id) => tipo switch
    {
        "specializations" => Fichas.Nombre(_specsPj, id),
        "traits" => Fichas.Nombre(_rasgosPj, id),
        "skills" => Fichas.Nombre(_habsPj, id),
        "pets" => Fichas.Nombre(_mascotasPj, id),
        "legends" => Fichas.LeyendaHabilidad.TryGetValue(id, out var h) ? Fichas.Nombre(_habsPj, h) : $"leyenda {id}",
        _ => id.ToString(),
    } is { Length: > 0 } n ? n : $"#{id}";

    private UIElement PanelBuildGuia(Ficha f)
    {
        var s = new StackPanel();
        var b = f.BuildActiva;
        if (b is null) { s.Children.Add(new TextBlock { Text = SinBuilds ? "Falta el permiso «builds» en tu clave." : "Sin build.", Style = (Style)FindResource("TextoTenue") }); return s; }
        s.Children.Add(new TextBlock { Text = "Pega el código de build de una guía (Snow Crows, MetaBattle, Hardstuck…; empieza por [&D) y te digo qué cambiar en tu build activa. Se recuerda para este personaje.",
            Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        var fila = new DockPanel();
        var comparar = new Button { Content = "Comparar", Margin = new Thickness(6, 0, 0, 0) };
        DockPanel.SetDock(comparar, Dock.Right);
        fila.Children.Add(comparar);
        var caja = new TextBox { Text = A.BuildsGuia.GetValueOrDefault(f.Nombre, ""), ToolTip = "[&DQ…]" };
        System.Windows.Automation.AutomationProperties.SetName(caja, "Código de build de la guía");
        fila.Children.Add(caja);
        s.Children.Add(fila);
        var resultado = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        s.Children.Add(resultado);

        async Task Comparar()
        {
            int yo = ++_comparacion;
            resultado.Children.Clear();
            var texto = caja.Text.Trim();
            if (texto.Length == 0) { if (A.BuildsGuia.Remove(f.Nombre)) A.Guardar(); return; }
            if (CodigoBuild.Leer(texto) is not { } codigo) { resultado.Children.Add(Linea("Eso no es un código de build del juego (empieza por [&D y lo copias de la guía o de la ventana de plantillas).")); return; }
            if (A.BuildsGuia.GetValueOrDefault(f.Nombre) != texto) { A.BuildsGuia[f.Nombre] = texto; A.Guardar(); }
            resultado.Children.Add(Linea("Leyendo la build…"));
            try
            {
                // Si la guía trae algo que los datos guardados no conocen (una especialización nueva tras un parche), se piden otra vez
                var datos = await Fichas.DatosBuild();
                var guia = datos?.Resolver(codigo);
                if (datos is not null && guia is null) guia = (await Fichas.DatosBuild(true))?.Resolver(codigo);
                if (yo != _comparacion) return;
                if (guia is null) { resultado.Children.Clear(); resultado.Children.Add(Linea(datos is null ? "No se pudieron leer los datos del juego para traducir el código (¿sin conexión?). Prueba otra vez en un rato."
                    : "El código es de una build que los datos del juego no reconocen (¿de otra profesión o de una especialización que no existe?).")); return; }
                // Nombres de lo que trae la guía (puede ser otra especialización, otros rasgos y habilidades)
                _specsPj = await Fichas.Detalles("specializations", guia.Especializaciones.Select(e => e.spec));
                _rasgosPj = await Fichas.Detalles("traits", guia.Especializaciones.SelectMany(e => e.rasgos));
                _habsPj = await Fichas.Detalles("skills", guia.Habilidades.OfType<int>().Concat(guia.Leyendas.Concat(b.Leyendas ?? Array.Empty<int>()).Select(l => Fichas.LeyendaHabilidad.GetValueOrDefault(l))));
                _mascotasPj = await Fichas.Detalles("pets", guia.Mascotas.Concat(b.Mascotas ?? Array.Empty<int>()));
                var dif = CompararBuild.Diferencias(guia, Ids(f, b), NombreBuild);
                if (yo != _comparacion) return;
                resultado.Children.Clear();
                resultado.Children.Add(new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4),
                    Foreground = (Brush)FindResource(dif.Count == 0 ? "Acento" : "Oro"),
                    Text = dif.Count == 0 ? "✔ Tu build activa es igual que la de la guía (especializaciones, rasgos y habilidades)." : $"{Textos.N(dif.Count, "cambio", "cambios")} para llevar la de la guía:" });
                foreach (var d in dif) resultado.Children.Add(Linea("• " + d));
                if (codigo.Armas.Length > 0)
                    resultado.Children.Add(Linea("Armas de la guía: " + string.Join(", ", codigo.Armas.Select(a => CodigoBuild.TiposArma.GetValueOrDefault(a, $"arma {a}"))) + "."));
                var equipo = f.Puesto.Select(Prefijo).OfType<int>().Select(x => Fichas.Nombre(_statsPj, x)).Where(x => x.Length > 0).GroupBy(x => x).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} ×{g.Count()}").ToList();
                resultado.Children.Add(new TextBlock { Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0),
                    Text = "El código de build no lleva el equipo: compara tus atributos con los de la guía." + (equipo.Count > 0 ? " Llevas puesto: " + string.Join(", ", equipo) + "." : "") });
            }
            catch (Exception ex) { Api.Registro.Escribir("Build de guía: " + ex.Message); resultado.Children.Clear(); resultado.Children.Add(Linea("No se pudo comparar: " + Textos.Error(ex))); }
        }
        comparar.Click += async (_, _) => await Comparar();
        caja.KeyDown += async (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) await Comparar(); };
        if (caja.Text.Length > 0) _ = Comparar();

        var copiar = new Button { Content = "⧉ Copiar el código de tu build", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0),
            ToolTip = "Para pegarlo en el chat, en la ventana de plantillas del juego o pasárselo a alguien" };
        copiar.Click += async (_, _) =>
        {
            try
            {
                var datos = await Fichas.DatosBuild();
                var c = datos?.Codificar(Ids(f, b));
                if (datos is not null && c is null) c = (await Fichas.DatosBuild(true))?.Codificar(Ids(f, b));
                if (c is null) { PieEstado.Text = datos is null ? "No se pudo crear el código: faltan los datos del juego (¿sin conexión?)" : "No se pudo crear el código: tu build tiene algo que los datos del juego no conocen"; return; }
                var codigo = c.Escribir();
                PieEstado.Text = Textos.Copiar(codigo) ? $"Copiado el código de tu build: {codigo}" : "No se pudo copiar: el portapapeles está ocupado";
            }
            catch (Exception ex) { Api.Registro.Escribir("Código de build: " + ex.Message); PieEstado.Text = "No se pudo crear el código: " + Textos.Error(ex); }
        };
        s.Children.Add(copiar);
        return s;
    }
}
