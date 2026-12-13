using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Exploracion;

namespace AlfaWars.Interfaz;

/// <summary>3.8: el resumen de la última partida en Inicio y, en Ajustes → Salud, los datos, la prueba guiada, las grabaciones y lo aprendido.</summary>
public partial class VentanaAlfa
{
    /// <summary>La tarjeta de la última partida: sale al cerrar el juego, sin ventana emergente, y se quita con ✕.</summary>
    private void PintarPartida()
    {
        PintarSemana();   // 3.9
        if (A.UltimaPartida is not { Fin: not null, Vista: false } p || Estado.Jugador is not null) return;
        var cerrar = new Button { Content = "✕", Padding = new Thickness(8, 2, 8, 2), ToolTip = "Quitar", VerticalAlignment = VerticalAlignment.Top };
        System.Windows.Automation.AutomationProperties.SetName(cerrar, "Quitar el resumen de la partida");
        cerrar.Click += (_, _) => { p.Vista = true; A.Guardar(); PintarAhora(); };
        DockPanel.SetDock(cerrar, Dock.Right);
        var titulo = new TextBlock { Text = $"Tu última partida · {Estado.Duracion(p.Duracion)}", FontSize = 17, FontWeight = FontWeights.Bold };
        var s = new StackPanel { Children = { new DockPanel { Children = { cerrar, titulo } } } };
        foreach (var l in Partidas.Resumen(p)) s.Children.Add(new TextBlock { Text = Privacidad.Texto(l), FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        s.Children.Add(MarcaOrigen.Crear(Origen.Medido, p.Fin?.ToLocalTime()));
        if (A.ObjetivoMostrado is int id && Estado.Ruta(id) is { Hecho: false } r && Objetivos.GeneradorRuta.Pasos(r).FirstOrDefault() is { } paso)
        {
            var sigue = new Button { Content = new TextBlock { Text = "➤  Por dónde seguir: " + Privacidad.Texto(paso.Texto), TextTrimming = TextTrimming.CharacterEllipsis }, Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(14, 6, 14, 6), HorizontalAlignment = HorizontalAlignment.Left };
            sigue.Click += (_, _) => IrAComando("tab:Objetivos");
            s.Children.Add(sigue);
        }
        InicioAhora.Children.Add(new Border { Background = (Brush)FindResource("Tarjeta"), BorderBrush = (Brush)FindResource("Borde"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(18, 12, 14, 14), Margin = new Thickness(0, 0, 12, 12), Child = s });
    }

    /// <summary>3.9: tu semana: horas, oro, metas y lo que mejor pagó. Con dos partidas o más en 7 días y el juego cerrado.</summary>
    private void PintarSemana()
    {
        var ahora = DateTime.UtcNow;
        if (Estado.Jugador is not null || A.SemanaQuitada is { } q && ahora - q < TimeSpan.FromDays(7) || Partidas.Desde(A, ahora.AddDays(-7)).Count < 2) return;
        var cerrar = new Button { Content = "✕", Padding = new Thickness(8, 2, 8, 2), ToolTip = "Quitar hasta la semana que viene", VerticalAlignment = VerticalAlignment.Top };
        System.Windows.Automation.AutomationProperties.SetName(cerrar, "Quitar el resumen de tu semana");
        cerrar.Click += (_, _) => { A.SemanaQuitada = DateTime.UtcNow; A.Guardar(); PintarAhora(); };
        DockPanel.SetDock(cerrar, Dock.Right);
        var s = new StackPanel { Children = { new DockPanel { Children = { cerrar, new TextBlock { Text = "Tu semana", FontSize = 17, FontWeight = FontWeights.Bold } } } } };
        foreach (var l in Partidas.Semana(A, ahora)) s.Children.Add(new TextBlock { Text = Privacidad.Texto(l), FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        var marca = MarcaOrigen.Crear(Origen.Medido);
        marca.ToolTip = "Medido mientras juegas, en los últimos 7 días. Se queda en tu PC.";
        s.Children.Add(marca);
        InicioAhora.Children.Add(new Border { Background = (Brush)FindResource("Tarjeta"), BorderBrush = (Brush)FindResource("Borde"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 12, 14), Child = s });
    }

    private async Task MirarDatos(bool siempre = false)
    {
        if (!siempre && !DatosNuevos.Toca(A.DatosAlDia, A.UltimosDatos, DateTime.UtcNow)) return;
        var n = await DatosNuevos.Buscar();
        // Si no se pudo, se vuelve a intentar al abrir otra vez
        if (n is not null) { A.UltimosDatos = DateTime.UtcNow; A.Guardar(); }
        if (siempre) PieEstado.Text = n switch { null => "No se pudo mirar si hay datos nuevos: se usan los que tienes.", 0 => "✔ Los datos están al día", _ => $"✔ {Textos.N(n.Value, "archivo corregido", "archivos corregidos")}: se usan la próxima vez que abras Alfa Wars" };
    }

    private void PintarSalud38()
    {
        void Fila(bool bien, string titulo, string detalle, params (string rotulo, Action al)[] botones)
        {
            var t = new TextBlock { TextWrapping = TextWrapping.Wrap };
            t.Inlines.Add(new System.Windows.Documents.Run((bien ? "✔  " : "⚠  ") + titulo) { Foreground = bien ? (Brush)FindResource("Texto") : Textos.Pincel("#E0B04B") });
            if (detalle.Length > 0) t.Inlines.Add(new System.Windows.Documents.Run("\n     " + detalle) { Foreground = (Brush)FindResource("Tenue"), FontSize = 12 });
            SaludLista.Children.Add(t);
            var w = new WrapPanel { Margin = new Thickness(18, 3, 0, 6) };
            foreach (var (rotulo, al) in botones)
            {
                var b = new Button { Content = rotulo, Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 0, 6, 4) };
                b.Click += (_, _) => al(); w.Children.Add(b);
            }
            SaludLista.Children.Add(w);
        }
        var (fecha, descargados) = DatosNuevos.EnUso();
        if (Parche.QueRevisar(A, fecha) is { } revisar) Fila(false, $"GW2 se actualizó el {A.ParcheVisto:dd/MM}", revisar, ("Entendido", () => { A.ParcheVisto = null; A.Guardar(); PintarSalud(); }));
        Fila(true, $"Datos del {(fecha.Length > 0 ? fecha : "día de esta versión")}" + (descargados ? " (corregidos después de esta versión)" : ""),
            A.DatosAlDia ? "Una vez al día se mira en GitHub si hay correcciones. Solo se baja: no se envía nada tuyo." : "No se buscan correcciones: se usan los de esta versión.",
            ("🔄 Mirar ahora", async () => { PieEstado.Text = "Mirando si hay datos nuevos…"; await MirarDatos(siempre: true); PintarSalud(); }),
            (A.DatosAlDia ? "No buscarlos" : "Buscarlos cada día", () => { A.DatosAlDia = !A.DatosAlDia; A.Guardar(); DatosNuevos.Olvidar(); PintarSalud(); }));

        var (bien, mal, faltan) = PruebaGuiada.Cuenta(A, App.VersionCorta);
        Fila(mal.Count == 0, $"Prueba en el juego: {bien} bien, {mal.Count} mal, {faltan} sin probar",
            mal.Count > 0 ? "Mal: " + string.Join(" · ", mal.Select(x => x.Haz)) : "En el juego: lobo → Más → Probar. Cada paso se responde con un clic, y algunos se marcan solos.",
            bien + mal.Count > 0 ? new (string, Action)[] { ("⧉ Copiar", () => CopiarPrueba(mal, bien, faltan)), ("↺ Empezar de nuevo", () => { A.PruebaJuego.Clear(); A.Guardar(); PintarSalud(); }) } : Array.Empty<(string, Action)>());

        var grabadas = Grabadora.Lista();
        Fila(true, grabadas.Count == 0 ? "Partidas grabadas: ninguna" : $"Partidas grabadas: {grabadas.Count}",
            "En el juego: lobo → Más → Grabar partida. Guarda por dónde vas y lo que dice la flecha; sin tu nombre, sin el chat y solo en este PC.",
            grabadas.Count == 0 ? Array.Empty<(string, Action)>() : new (string, Action)[] { ("▶ Repetir", () => new VentanaRepetir(grabadas) { Owner = this }.Show()), ("Borrarlas", () => BorrarGrabaciones()) });

        // 4.0: tus rutas: pasarlas a tu gremio y abrir las que te pasen
        Fila(true, A.MisRutas.Count == 0 ? "Tus rutas: ninguna" : $"Tus rutas: {A.MisRutas.Count}",
            "Se hacen desde una partida grabada (Repetir → «Guardar como ruta tuya») y se siguen en el juego: lobo → Más → Tus rutas. Se pueden pasar como archivo a tu gremio.",
            ("⛳ Ver, pasar o abrir…", () => { new VentanaMisRutas { Owner = this }.ShowDialog(); PintarSalud(); }));

        int medidas = A.Tiempos.Values.Sum(x => x.Veces);
        Fila(true, $"Aprendido jugando: {Textos.N(A.SitiosEventos.Count, "sitio de evento", "sitios de eventos")}, {Textos.N(Alturas.Sabidas, "altura", "alturas")}, {Textos.N(medidas, "tiempo medido", "tiempos medidos")}",
            "Sirve para afinar las flechas y los minutos. Se queda en tu PC.",
            A.SitiosEventos.Count > 0 ? new (string, Action)[] { ("Olvidar mis sitios de eventos", () =>
            {
                var antes = new Dictionary<string, double[]>(A.SitiosEventos);
                A.SitiosEventos.Clear(); A.Guardar(); PintarSalud();
                OfrecerDeshacer("Sitios de eventos olvidados", () => { foreach (var (k, v) in antes) A.SitiosEventos[k] = v; A.Guardar(); PintarSalud(); });
            }) } : Array.Empty<(string, Action)>());
    }

    private void CopiarPrueba(List<PasoPrueba> mal, int bien, int faltan)
    {
        var t = $"Prueba de Alfa Wars {App.VersionCorta}: {bien} bien, {mal.Count} mal, {faltan} sin probar\n" + string.Join("\n", PruebaGuiada.Pasos.Select(p =>
            (PruebaGuiada.Resultado(A, p, App.VersionCorta) switch { true => "[bien] ", false => "[MAL]  ", _ => "[ ]    " }) + p.Haz + " → " + p.Debe));
        try { Clipboard.SetText(t); PieEstado.Text = "⧉ Prueba copiada"; } catch (Exception ex) { PieEstado.Text = "No se pudo copiar: " + Textos.Error(ex); }
    }

    private void BorrarGrabaciones()
    {
        if (MessageBox.Show(this, "¿Borrar todas las partidas grabadas? No se pueden recuperar.", "Alfa Wars", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        // La que se esté grabando está en uso y no se deja borrar: se queda
        foreach (var f in Grabadora.Lista()) try { System.IO.File.Delete(f); } catch (System.IO.IOException) { } catch (UnauthorizedAccessException) { }
        PintarSalud();
    }
}

/// <summary>3.8: repite una partida grabada sobre el mapa, sin abrir el juego: por dónde fuiste, a dónde apuntaba la flecha y dónde falló.</summary>
public sealed class VentanaRepetir : Window
{
    private readonly MapaDibujo _mapa = new() { MinHeight = 300 };
    private readonly Slider _tiempo = new() { Minimum = 0, Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true };
    private readonly TextBlock _que = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), MinHeight = 40 };
    private readonly TextBlock _resumen = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
    private readonly ListBox _momentos = new() { Width = 260, Margin = new Thickness(10, 0, 0, 0) };
    private readonly System.Windows.Threading.DispatcherTimer _reloj = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly Button _ver = new() { Content = "▶", Width = 44, FontSize = 16, ToolTip = "Ver a 10 veces la velocidad" };
    private List<Muestra> _l = new();

    public VentanaRepetir(IReadOnlyList<string> archivos)
    {
        Title = "Alfa Wars · Repetir partida"; Width = 1000; Height = 720; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "Fondo"); SetResourceReference(ForegroundProperty, "Texto");
        var cual = new ComboBox { Margin = new Thickness(0, 0, 0, 8), MaxWidth = 360, HorizontalAlignment = HorizontalAlignment.Left };
        System.Windows.Automation.AutomationProperties.SetName(cual, "Qué partida"); System.Windows.Automation.AutomationProperties.SetName(_tiempo, "Momento de la partida"); System.Windows.Automation.AutomationProperties.SetName(_ver, "Ver o parar");
        foreach (var f in archivos) cual.Items.Add(new ComboBoxItem { Content = $"Partida del {System.IO.File.GetCreationTime(f):dd/MM HH:mm}", Tag = f });
        cual.SelectionChanged += (_, _) => { if (cual.SelectedItem is ComboBoxItem { Tag: string f }) Abrir(f); };
        _tiempo.ValueChanged += (_, _) => Pintar();
        _momentos.SelectionChanged += (_, _) => { if (_momentos.SelectedItem is ListBoxItem { Tag: int t }) _tiempo.Value = t; };
        _ver.Click += (_, _) => { if (_reloj.IsEnabled) Parar(); else { if (_tiempo.Value >= _tiempo.Maximum) _tiempo.Value = 0; _reloj.Start(); _ver.Content = "⏸"; } };
        _reloj.Tick += (_, _) => { _tiempo.Value += 1000; if (_tiempo.Value >= _tiempo.Maximum) Parar(); };
        Closed += (_, _) => _reloj.Stop();
        // 3.9: de una partida grabada, una ruta tuya con flechas (en el juego: lobo → Más → Tus rutas)
        var guardar = new Button { Content = "⛳ Guardar como ruta tuya", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(8, 0, 0, 0), ToolTip = "Para repetirla con flechas: en el juego, lobo → Más → Tus rutas" };
        guardar.Click += (_, _) =>
        {
            var fecha = cual.SelectedItem is ComboBoxItem { Tag: string f } ? System.IO.File.GetCreationTime(f) : DateTime.Now;
            if (MisRutas.De(_l, fecha) is not { } r) { _que.Text = "No hay por dónde hacer una ruta: la grabación es muy corta o no se reconocen los mapas."; return; }
            MisRutas.Guardar(Estado.Ajustes.MisRutas, r); Estado.Ajustes.Guardar();
            _que.Text = $"✔ Guardada «{r.Nombre}», con {r.Paradas.Count} paradas. En el juego: lobo → Más → Tus rutas.";
        };
        var arriba = new StackPanel { Orientation = Orientation.Horizontal, Children = { cual, guardar } };
        cual.Margin = new Thickness(0);
        arriba.Margin = new Thickness(0, 0, 0, 8);
        var barra = new DockPanel { Margin = new Thickness(0, 8, 0, 0) }; DockPanel.SetDock(_ver, Dock.Left); barra.Children.Add(_ver); barra.Children.Add(_tiempo);
        var d = new DockPanel { Margin = new Thickness(16) };
        foreach (var (e, lado) in new (UIElement, Dock)[] { (arriba, Dock.Top), (_resumen, Dock.Top), (_que, Dock.Bottom), (barra, Dock.Bottom), (_momentos, Dock.Right) }) { DockPanel.SetDock(e, lado); d.Children.Add(e); }
        d.Children.Add(_mapa);
        Content = d;
        cual.SelectedIndex = 0;
        Loaded += async (_, _) => { try { await Mapas.Lista(); Pintar(); } catch (Exception ex) { Registro.Escribir("Repetir partida (mapas): " + ex.Message); } };   // los nombres
    }

    private void Parar() { _reloj.Stop(); _ver.Content = "▶"; }

    private void Abrir(string f)
    {
        Parar();
        try
        {
            // Compartido: la que se está grabando también se puede ver
            using var fs = new System.IO.FileStream(f, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite);
            using var r = new System.IO.StreamReader(fs);
            _l = Grabadora.Leer(r.ReadToEnd().Split('\n'));
        }
        catch (Exception ex) { _l = new(); Registro.Escribir("Repetir partida: " + ex.Message); }
        _momentos.Items.Clear();
        if (_l.Count == 0) { _resumen.Text = "Esta grabación está vacía o no se puede leer."; _que.Text = ""; return; }
        var a = Grabadora.Repasar(_l);
        _resumen.Text = $"{Estado.Duracion(a.Duracion)} · {a.Metros / 1000:0.0} km andados" + (a.ConFlecha == 0 ? " · sin flecha" : a.Distintas == 0 ? " · la flecha de esta versión apunta igual que entonces"
            : $" · en el {100.0 * a.Distintas / a.ConFlecha:0} % de los momentos, la flecha de esta versión apunta distinto que entonces");
        foreach (var (t, que) in a.Momentos) _momentos.Items.Add(new ListBoxItem { Content = new TextBlock { Text = $"{TimeSpan.FromMilliseconds(t):h\\:mm\\:ss}  {que}", TextWrapping = TextWrapping.Wrap, MaxWidth = 225 }, Tag = t });
        _tiempo.Maximum = _l[^1].T; _tiempo.Value = 0; Pintar();
    }

    private void Pintar()
    {
        if (_l.Count == 0) return;
        int i = _l.FindLastIndex(m => m.T <= _tiempo.Value); var m = _l[Math.Max(0, i)];
        var punto = m.Punto.Length > 0 ? new Punto(TipoPunto.Destino, 0, m.Donde, m.PX, m.PY) : null;
        _mapa.Andado = _l.Take(i + 1).Where(x => x.M == m.M).Select(x => ((double)x.X, (double)x.Y)).ToList();
        _mapa.Poner((int)m.M, punto is null ? Array.Empty<(Punto, bool)>() : new[] { (punto, false) }, punto is null ? Array.Empty<Punto>() : new[] { punto }, "#8BE04E", (m.X, m.Y));
        _que.Text = $"{TimeSpan.FromMilliseconds(m.T):h\\:mm\\:ss} · " + (Mapas.Buscar(m.M)?.Nombre ?? $"mapa {m.M}") + (m.Donde.Length > 0 ? $" · {m.Donde}" : "") +
            (m.Estado == nameof(EstadoGuia.Ir) ? $" · {m.Metros:0} m · flecha a {m.Angulo:0}°" : "") + (m.Combate ? " · en combate" : "") + (m.Nota is { } n ? "\n" + n : "");
    }
}
