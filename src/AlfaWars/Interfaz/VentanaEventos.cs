using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using AlfaWars.Eventos;

namespace AlfaWars.Interfaz;

/// <summary>Pestaña Eventos: jefes del mundo y metaeventos con su horario, favoritos, avisos y línea de tiempo.</summary>
public partial class VentanaAlfa
{
    private Fase? _faseHorario;
    private Grupo? _grupoHorario;

    private static readonly Dictionary<string, string> ColorCategoria = new()
    {
        ["Core Tyria"] = "#8BE04E", ["Living World Season 2"] = "#E0B04B", ["Heart of Thorns"] = "#4BC0C0", ["Living World Season 3"] = "#E0B04B",
        ["Path of Fire"] = "#FFA405", ["Living World Season 4"] = "#E0B04B", ["The Icebrood Saga"] = "#72C1D9", ["End of Dragons"] = "#62A4DA",
        ["Secrets of the Obscure"] = "#B57BFF", ["Janthir Wilds"] = "#52A76F", ["Visions of Eternity"] = "#FB3E8D", ["Public Instances"] = "#8F998F", ["Special Events"] = "#E0674B",
    };

    private static string ColorDe(Grupo g) => ColorCategoria.GetValueOrDefault(g.Categoria, "#8F998F");

    private string? _eventoPedido, _eventoSinFiltros;

    private async Task PintarEventos()
    {
        var p = EventosContenido;
        if (p is null) return;
        await Calendario.CargarNombres();
        if (Calendario.RepararFavoritos(A.EventosFavoritos, A.EventosFavoritosNombre, Calendario.Grupos)) A.Guardar();
        p.Children.Clear();
        var ahora = DateTime.UtcNow;
        var grupos = Calendario.Grupos;
        if (grupos.Count == 0) { p.Children.Add(Aviso("No hay datos de eventos. Comprueba la conexión en Ajustes → Diagnóstico.")); return; }

        // Cifras: reloj, día/noche y reinicio
        var cifras = new RejillaAdaptable { Columnas = 4 };
        cifras.Children.Add(Cifra("HORA", DateTime.Now.ToString("HH:mm"), $"{ahora:HH:mm} UTC", "#8BE04E"));
        foreach (var (id, nombre) in new[] { ("core-dn", "TYRIA"), ("eod-dn", "CANTHA") })
            if (grupos.FirstOrDefault(g => g.Id == id) is { } dn && Calendario.Proximos(ahora, 0.01, new[] { dn }).FirstOrDefault(o => o.EnCurso(ahora)) is { } o)
                cifras.Children.Add(Cifra(nombre, Traducir(o.Fase.Nombre), $"cambia en {Restante(o.FinUtc - ahora)}", "#62A4DA"));
        cifras.Children.Add(Cifra("REINICIO DIARIO", Estado.Duracion(Estado.Reinicios().diario), $"a las {Estado.ProximosReinicios().diario:HH:mm} (tu hora)", "#E0B04B"));
        p.Children.Add(cifras);

        // Filtros
        var filtros = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        foreach (var cat in grupos.Select(g => g.Categoria).Distinct())
        {
            bool visible = !A.CategoriasOcultas.Contains(cat);
            var b = new Button { Content = Calendario.Categoria(cat), Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 6, 6), FontSize = 12,
                Foreground = Textos.Pincel(visible ? ColorCategoria.GetValueOrDefault(cat, "#8F998F") : "#5A635A"), ToolTip = visible ? "Clic para ocultar" : "Clic para mostrar" };
            b.Click += (_, _) => { if (!A.CategoriasOcultas.Remove(cat)) A.CategoriasOcultas.Add(cat); A.Guardar(); _ = PintarEventos(); };
            filtros.Children.Add(b);
        }
        var opciones = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        var soloFav = new CheckBox { Content = "Solo favoritos ★", IsChecked = A.SoloFavoritos, Margin = new Thickness(0, 0, 16, 0) };
        var ocultarHechos = new CheckBox { Content = "Ocultar lo ya hecho hoy", IsChecked = A.OcultarEventosHechos, Margin = new Thickness(0, 0, 16, 0) };
        soloFav.Click += (_, _) => { A.SoloFavoritos = soloFav.IsChecked == true; A.Guardar(); _ = PintarEventos(); };
        ocultarHechos.Click += (_, _) => { A.OcultarEventosHechos = ocultarHechos.IsChecked == true; A.Guardar(); _ = PintarEventos(); };
        var ventana = new ComboBox { ItemsSource = new[] { "1 hora", "2 horas", "4 horas", "8 horas" }, Width = 110 };
        ventana.SelectedIndex = A.VentanaEventosHoras switch { <= 1 => 0, <= 2 => 1, <= 4 => 2, _ => 3 };
        ventana.SelectionChanged += (_, _) => { A.VentanaEventosHoras = new[] { 1, 2, 4, 8 }[ventana.SelectedIndex]; A.Guardar(); _ = PintarEventos(); };
        opciones.Children.Add(soloFav); opciones.Children.Add(ocultarHechos);
        opciones.Children.Add(new TextBlock { Text = "Mostrar las próximas:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        opciones.Children.Add(ventana);
        var ingles = new CheckBox { Content = "Nombres en inglés", IsChecked = A.NombresEnIngles, Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            ToolTip = "Los nombres en español son traducción de Alfa Wars; el original sale siempre al pasar el ratón por encima" };
        ingles.Click += (_, _) => { A.NombresEnIngles = ingles.IsChecked == true; A.Guardar(); _ = PintarEventos(); };
        opciones.Children.Add(ingles);
        var buscar = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        if (_buscarEventos is null)
        {
            _buscarEventos = new TextBox { Width = 260, Padding = new Thickness(4, 2, 4, 2), ToolTip = "Busca por jefe, evento o mapa (en español o inglés)" };
            _buscarEventos.TextChanged += (_, _) => Luego("eventos", () => _ = PintarEventos());   // antes: la página entera en cada tecla
        }
        (_buscarEventos.Parent as System.Windows.Controls.Panel)?.Children.Remove(_buscarEventos);
        // Desde la paleta Ctrl+K: el evento elegido (al cambiar el texto se vuelve a pintar, ya filtrado)
        if (_eventoPedido is { } pedido) { _eventoPedido = null; _eventoSinFiltros = pedido; _buscarEventos.Text = pedido; }
        // Mientras siga buscado lo que elegiste en la paleta: sin tus filtros (favoritos, hechos, categorías) y hasta 24 h
        bool sinFiltros = _eventoSinFiltros is { } sf && _buscarEventos.Text == sf;
        if (!sinFiltros) _eventoSinFiltros = null;
        var lblBuscar = new TextBlock { Text = "🔍 Buscar:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        DockPanel.SetDock(lblBuscar, Dock.Left); buscar.Children.Add(lblBuscar);
        var ics = new Button { Content = "📅 Exportar favoritos (.ics)", Padding = new Thickness(8, 2, 8, 2), ToolTip = "Guarda tus favoritos de los próximos 7 días para Google Calendar u Outlook" };
        ics.Click += (_, _) => ExportarIcs();
        DockPanel.SetDock(ics, Dock.Right); buscar.Children.Add(ics);
        _buscarEventos.HorizontalAlignment = HorizontalAlignment.Left;
        buscar.Children.Add(_buscarEventos);
        var cajaFiltros = new StackPanel(); cajaFiltros.Children.Add(filtros); cajaFiltros.Children.Add(opciones); cajaFiltros.Children.Add(buscar);
        p.Children.Add(Tarjeta("FILTROS", cajaFiltros));

        var visibles = grupos.Where(g => !A.CategoriasOcultas.Contains(g.Categoria) && !g.Id.EndsWith("-dn")).ToList();
        if (sinFiltros) visibles = grupos.Where(g => !g.Id.EndsWith("-dn")).ToList();
        var lista = Calendario.Proximos(ahora, sinFiltros ? 24 : A.VentanaEventosHoras, visibles)
            .Where(o => sinFiltros || !A.SoloFavoritos || A.EventosFavoritos.Contains(o.Clave))
            .Where(o => sinFiltros || !A.OcultarEventosHechos || !Calendario.Hecho(o))
            .Where(o => Calendario.Coincide(o, _buscarEventos?.Text ?? ""))
            .Where(o => !EsRelleno(o.Fase)).ToList();

        var dos = new Grid();
        dos.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
        dos.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        var izq = new StackPanel();
        var enCurso = new StackPanel();
        foreach (var o in lista.Where(o => o.EnCurso(ahora))) enCurso.Children.Add(FilaEvento(o, ahora));
        if (enCurso.Children.Count == 0) enCurso.Children.Add(new TextBlock { Text = "Nada en curso con estos filtros.", Style = (Style)FindResource("TextoTenue") });
        izq.Children.Add(Tarjeta("AHORA MISMO", enCurso));
        var proximos = new StackPanel();
        foreach (var o in lista.Where(o => !o.EnCurso(ahora)).Take(60)) proximos.Children.Add(FilaEvento(o, ahora));
        if (proximos.Children.Count == 0) proximos.Children.Add(new TextBlock { Text = "Nada más en este rato.", Style = (Style)FindResource("TextoTenue") });
        izq.Children.Add(Tarjeta($"PRÓXIMAS {A.VentanaEventosHoras:0} H", proximos));
        Grid.SetColumn(izq, 0);
        dos.Children.Add(izq);

        var der = new StackPanel();
        der.Children.Add(Tarjeta("HORARIO DE HOY", PanelHorario(ahora)));
        der.Children.Add(Tarjeta("TREN DE JEFES (LOS QUE TE FALTAN HOY)", PanelTren(ahora)));
        var fav = new StackPanel();
        var proximas48 = A.EventosFavoritos.Count > 0 ? Calendario.Proximos(ahora, 48) : null;   // una vez, no una por favorito
        // 0.9.12: por orden de hora (antes, en cualquier orden) y con el día si no es hoy («08:00» sin más no decía cuál)
        foreach (var o in A.EventosFavoritos.ToList().Select(clave => Calendario.Siguiente(clave, ahora, proximas48)).OfType<Ocurrencia>().OrderBy(o => o.InicioUtc))
        {
            var local = o.InicioUtc.ToLocalTime();
            var dia = local.Date == DateTime.Today ? "" : local.Date == DateTime.Today.AddDays(1) ? "mañana " : local.ToString("dddd ", new System.Globalization.CultureInfo("es-ES"));
            fav.Children.Add(FilaDoble($"★ {Traducir(o.Fase.Nombre)}", o.EnCurso(ahora) ? "¡ahora!" : $"en {Restante(o.InicioUtc - ahora)} · {dia}{local:HH:mm}"));
        }
        if (fav.Children.Count == 0) fav.Children.Add(new TextBlock { Text = "Marca eventos con ★ y te aviso en el juego antes de que empiecen.", Style = (Style)FindResource("TextoTenue") });
        var aviso = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        var min = new ComboBox { ItemsSource = new[] { "1", "3", "5", "10", "15" }, Width = 60, SelectedItem = A.AvisoEventosMin.ToString() };
        min.SelectionChanged += (_, _) => { if (min.SelectedItem is string m) { A.AvisoEventosMin = int.Parse(m); A.Guardar(); } };
        DockPanel.SetDock(min, Dock.Right);
        aviso.Children.Add(min);
        aviso.Children.Add(new TextBlock { Text = "Avisar en el panel estos minutos antes:", VerticalAlignment = VerticalAlignment.Center });
        fav.Children.Add(aviso);
        der.Children.Add(Tarjeta("TUS FAVORITOS", fav));
        Grid.SetColumn(der, 1);
        dos.Children.Add(der);
        p.Children.Add(dos);

        p.Children.Add(Tarjeta("LÍNEA DE TIEMPO (DE HACE 30 MIN A DENTRO DE 2 H)", LineaDeTiempo(visibles, ahora)));
        p.Children.Add(new TextBlock { Text = $"Horario del temporizador de la wiki de GW2 ({Calendario.Version}, {Calendario.Fecha[..Math.Min(10, Calendario.Fecha.Length)]}), licencia GNU FDL 1.2. Se actualiza solo cada semana. Los nombres en español son traducción de Alfa Wars (la wiki solo los da en inglés): el original sale al pasar el ratón por encima. ✔ = jefe hecho hoy o cofre de la meta del mapa reclamado (API).",
            Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 6, 0, 0) });
    }

    /// <summary>Fases que no son un evento en sí (descansos o el «reinicio» entre metas).</summary>
    private static bool EsRelleno(Fase f) => Calendario.EsRelleno(f);

    /// <summary>Traducción de las pocas palabras sueltas que sí conviene traducir.</summary>
    private string Traducir(string n) => Calendario.Nombre(n, A.NombresEnIngles);

    private static string Restante(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes:00} min" : t.TotalMinutes >= 1 ? $"{(int)t.TotalMinutes} min" : "< 1 min";

    private DockPanel FilaEvento(Ocurrencia o, DateTime ahora)
    {
        var f = new DockPanel { Margin = new Thickness(0, 0, 0, 7), Background = Brushes.Transparent };
        bool enCurso = o.EnCurso(ahora);
        bool hecho = Calendario.Hecho(o);
        var hora = new StackPanel { Width = 96 };
        hora.Children.Add(new TextBlock { Text = o.InicioUtc.ToLocalTime().ToString("HH:mm"), FontWeight = FontWeights.SemiBold, Foreground = Textos.Pincel(enCurso ? "#8BE04E" : "#E8EDE6") });
        hora.Children.Add(new TextBlock { Text = enCurso ? $"quedan {Restante(o.FinUtc - ahora)}" : $"en {Restante(o.InicioUtc - ahora)}", FontSize = 10, Foreground = (Brush)FindResource("Tenue"), TextWrapping = TextWrapping.Wrap });
        DockPanel.SetDock(hora, Dock.Left);
        f.Children.Add(hora);
        var raya = new Border { Width = 3, Background = Textos.Pincel(ColorDe(o.Grupo)), Margin = new Thickness(0, 0, 10, 0) };
        DockPanel.SetDock(raya, Dock.Left);
        f.Children.Add(raya);

        bool favorito = A.EventosFavoritos.Contains(o.Clave);
        var estrella = new Button { Content = favorito ? "★" : "☆", Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(6, 0, 0, 0), Foreground = Textos.Pincel(favorito ? "#E0B04B" : "#8F998F"),
            ToolTip = favorito ? "Quitar de favoritos" : "Favorito: te aviso en el juego antes de que empiece", VerticalAlignment = VerticalAlignment.Center };
        estrella.Click += (_, _) =>
        {
            if (!A.EventosFavoritos.Remove(o.Clave)) { A.EventosFavoritos.Add(o.Clave); A.EventosFavoritosNombre[o.Clave] = o.Fase.Nombre; }
            else A.EventosFavoritosNombre.Remove(o.Clave);
            A.Guardar(); _ = PintarEventos();
        };
        DockPanel.SetDock(estrella, Dock.Right);
        f.Children.Add(estrella);
        if (EventosGuia.Sitio(o) is not null)
        {
            // 3.4: hasta allí con las flechas
            var ir = new Button { Content = "➤ Llévame", Style = (Style)FindResource("BotonPrincipal"), Padding = new Thickness(10, 2, 10, 2), Margin = new Thickness(6, 0, 0, 0), ToolTip = "Sigue las flechas dentro del juego hasta el evento", VerticalAlignment = VerticalAlignment.Center };
            ir.Click += (_, _) => PieEstado.Text = EventosGuia.Ir(o) ? TextoListo : "No se sabe dónde es ese evento.";
            DockPanel.SetDock(ir, Dock.Right);
            f.Children.Add(ir);
        }
        if (o.Fase.Chat is string chat)
        {
            var copiar = new Button { Content = "⧉", Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(6, 0, 0, 0), ToolTip = $"Copiar el punto de ruta {chat} para pegarlo en el chat", VerticalAlignment = VerticalAlignment.Center };
            copiar.Click += (_, _) => { Textos.Copiar(chat); PieEstado.Text = $"Copiado {chat}: pégalo en el chat del juego"; };
            DockPanel.SetDock(copiar, Dock.Right);
            f.Children.Add(copiar);
            // 1.3: un texto para el buscador de grupos (o el chat de mapa/escuadrón): evento, cuándo y punto de ruta
            var lfg = new Button { Content = "LFG", Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(6, 0, 0, 0), ToolTip = "Copiar un texto para buscar grupo: evento, cuándo empieza y punto de ruta", VerticalAlignment = VerticalAlignment.Center };
            lfg.Click += (_, _) =>
            {
                var texto = TextoLfg(Traducir(o.Fase.Nombre), o.InicioUtc, o.FinUtc, DateTime.UtcNow, chat);
                PieEstado.Text = Textos.Copiar(texto) ? $"Copiado: {texto}" : "No se pudo copiar: el portapapeles está ocupado";
            };
            DockPanel.SetDock(lfg, Dock.Right);
            f.Children.Add(lfg);
        }
        var t = new StackPanel { Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = "Ver su horario de hoy" };

        t.Children.Add(new TextBlock { Text = (hecho ? "✔ " : "") + Traducir(o.Fase.Nombre), ToolTip = $"{o.Fase.Nombre} · {o.Grupo.Nombre}", FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource(hecho ? "Tenue" : "Texto"), TextTrimming = TextTrimming.CharacterEllipsis });
        var lugar = Calendario.Lugar(o.Fase.Chat);
        string donde = TextoDonde(Traducir(o.Fase.Nombre), lugar, Calendario.Nombre(o.Grupo.Nombre, A.NombresEnIngles));
        t.Children.Add(new TextBlock { Text = (donde.Length > 0 ? donde + " · " : "") + Calendario.Categoria(o.Grupo.Categoria) + (hecho ? " · ya lo hiciste hoy" : ""), FontSize = 11, Foreground = (Brush)FindResource("Tenue"), TextTrimming = TextTrimming.CharacterEllipsis });
        f.Children.Add(Clic.Boton(t, () => { _faseHorario = o.Fase; _grupoHorario = o.Grupo; _ = PintarEventos(); }, $"{Traducir(o.Fase.Nombre)}: ver su horario de hoy"));
        return f;
    }

    /// <summary>1.3: el texto para buscar grupo («LFG Tequatl · empieza en 12 min · [&B…]»), corto para el chat (199 caracteres).</summary>
    internal static string TextoLfg(string evento, DateTime inicioUtc, DateTime finUtc, DateTime ahoraUtc, string chat)
    {
        string cuando = ahoraUtc >= inicioUtc && ahoraUtc < finUtc ? "ya empezó"
            : $"empieza en {Math.Max(1, (int)Math.Round((inicioUtc - ahoraUtc).TotalMinutes))} min";
        var t = $"LFG {evento} · {cuando} · {chat}";
        return t.Length <= 199 ? t : $"LFG {evento[..Math.Max(1, evento.Length - (t.Length - 199))]} · {cuando} · {chat}";
    }

    /// <summary>Mapa y punto de ruta, sin repetir el mapa si el evento se llama igual («Selvas Brisbanas · Selvas Brisbanas · …»).</summary>
    internal static string TextoDonde(string evento, (string punto, string mapa)? lugar, string grupo) =>
        lugar is { } l ? (string.Equals(l.mapa, evento, StringComparison.OrdinalIgnoreCase) ? l.punto : $"{l.mapa} · {l.punto}")
                       : string.Equals(grupo, evento, StringComparison.OrdinalIgnoreCase) ? "" : grupo;

    private TextBox? _buscarEventos;

    private UIElement PanelTren(DateTime ahora)
    {
        var s = new StackPanel();
        var tren = Calendario.Tren(ahora);
        foreach (var o in tren)
        {
            var donde = Calendario.Lugar(o.Fase.Chat) is { } l ? l.mapa : "";
            var fila = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            if (o.Fase.Chat is string chat)
            {
                var c = new Button { Content = "⧉", Padding = new Thickness(6, 0, 6, 0), ToolTip = $"Copiar {chat}" };
                c.Click += (_, _) => { Textos.Copiar(chat); PieEstado.Text = $"Copiado {chat}: pégalo en el chat del juego"; };
                DockPanel.SetDock(c, Dock.Right); fila.Children.Add(c);
            }
            var hora = new TextBlock { Text = o.EnCurso(ahora) ? "ahora" : o.InicioUtc.ToLocalTime().ToString("HH:mm"), Width = 46, FontWeight = FontWeights.SemiBold, Foreground = Textos.Pincel(o.EnCurso(ahora) ? "#8BE04E" : "#E0B04B") };
            DockPanel.SetDock(hora, Dock.Left); fila.Children.Add(hora);
            fila.Children.Add(new TextBlock { Text = $"{Traducir(o.Fase.Nombre)} · {donde}", TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = o.Fase.Nombre });
            s.Children.Add(fila);
        }
        if (tren.Count == 0) s.Children.Add(new TextBlock { Text = Estado.Cuenta is null ? "Conecta tu clave de API para saber qué jefes te faltan." : "¡Ya hiciste todos los jefes de las próximas horas! 🐺", Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap });
        else
        {
            var todos = new Button { Content = "⧉ Copiar la ruta entera", Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 2, 8, 2),
                ToolTip = "Copia los puntos de ruta en orden, para pegarlos en el chat del grupo" };
            var texto = string.Join(" → ", tren.Where(o => o.Fase.Chat is not null).Select(o => $"{o.InicioUtc.ToLocalTime():HH:mm} {o.Fase.Chat}"));
            todos.Click += (_, _) => { Textos.Copiar(texto); PieEstado.Text = "Ruta de jefes copiada"; };
            s.Children.Add(todos);
        }
        return s;
    }

    private void ExportarIcs()
    {
        if (A.EventosFavoritos.Count == 0) { PieEstado.Text = "Marca algún evento con ★ para exportarlo"; return; }
        var dlg = new Microsoft.Win32.SaveFileDialog { FileName = "AlfaWars-eventos.ics", Filter = "Calendario (*.ics)|*.ics" };
        if (dlg.ShowDialog(this) != true) return;
        System.IO.File.WriteAllText(dlg.FileName, Calendario.Ics(A.EventosFavoritos, DateTime.UtcNow, avisoMin: A.AvisoEventosMin));
        PieEstado.Text = "Calendario guardado: ábrelo con Google Calendar u Outlook";
    }

    private UIElement PanelHorario(DateTime ahora)
    {
        var s = new StackPanel();
        if (_faseHorario is null || _grupoHorario is null)
        {
            s.Children.Add(new TextBlock { Text = "Haz clic en un evento para ver todas sus horas de hoy.", Style = (Style)FindResource("TextoTenue") });
            return s;
        }
        s.Children.Add(new TextBlock { Text = Traducir(_faseHorario.Nombre), FontWeight = FontWeights.SemiBold, FontSize = 14 });
        if (Calendario.Lugar(_faseHorario.Chat) is { } l) s.Children.Add(new TextBlock { Text = $"{l.mapa} · {l.punto}", Style = (Style)FindResource("TextoTenue") });
        // El grupo por su id: tras la actualización semanal de los horarios, el guardado puede ser el de antes
        if (Calendario.Grupos.FirstOrDefault(g => g.Id == _grupoHorario.Id) is { } actual) _grupoHorario = actual;
        var horas = Calendario.SinRepetir(Calendario.Dia(ahora.ToLocalTime().Date.ToUniversalTime().AddDays(-1), new[] { _grupoHorario })
            .Concat(Calendario.Dia(ahora.ToLocalTime().Date.ToUniversalTime(), new[] { _grupoHorario }))
            .Concat(Calendario.Dia(ahora.ToLocalTime().Date.ToUniversalTime().AddDays(1), new[] { _grupoHorario })))
            // 0.9.12: también la que empezó antes de tu medianoche y sigue en marcha (antes no salía como «ahora»)
            .Where(o => o.Fase.Clave == _faseHorario.Clave && (o.InicioUtc.ToLocalTime().Date == ahora.ToLocalTime().Date || o.EnCurso(ahora))).ToList();
        var w = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        // 0.9.8: «ahora», «próxima» y «pasada» también con texto (antes solo con el color del borde: no se distinguía sin verlo)
        var proxima = horas.FirstOrDefault(x => x.InicioUtc > ahora);
        foreach (var o in horas)
        {
            bool pasada = o.FinUtc < ahora;
            string estado = o.EnCurso(ahora) ? "ahora" : o == proxima ? "próxima" : pasada ? "pasada" : "";
            var chip = new Border
            {
                BorderBrush = Textos.Pincel(o.EnCurso(ahora) ? "#8BE04E" : pasada ? "#323B33" : "#E0B04B"), BorderThickness = new Thickness(1), Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(0, 0, 6, 6),
                Child = new TextBlock { Text = o.InicioUtc.ToLocalTime().ToString("HH:mm") + (estado is "ahora" or "próxima" ? $" · {estado}" : ""),
                    Foreground = (Brush)FindResource(pasada ? "Tenue" : "Texto"), TextDecorations = pasada ? TextDecorations.Strikethrough : null },
            };
            System.Windows.Automation.AutomationProperties.SetName(chip.Child, o.InicioUtc.ToLocalTime().ToString("HH:mm") + (estado.Length > 0 ? $", {estado}" : ""));
            w.Children.Add(chip);
        }
        s.Children.Add(w);
        s.Children.Add(new TextBlock { Text = $"{Textos.N(horas.Count, "vez", "veces")} hoy (hora local)", Style = (Style)FindResource("TextoTenue") });
        return s;
    }

    /// <summary>Una fila por mapa con sus fases, de hace 30 minutos a dentro de 2 horas, y una raya en «ahora».</summary>
    private UIElement LineaDeTiempo(List<Grupo> grupos, DateTime ahora)
    {
        const double ancho = 900, etiqueta = 190, alto = 22;
        var desde = ahora.AddMinutes(-30); double minutos = 150;
        var s = new StackPanel();
        var cab = new Canvas { Width = etiqueta + ancho, Height = 16, Margin = new Thickness(0, 0, 0, 4) };
        var primera = new DateTime(desde.Year, desde.Month, desde.Day, desde.Hour, desde.Minute < 30 ? 30 : 0, 0, DateTimeKind.Utc).AddHours(desde.Minute < 30 ? 0 : 1);
        for (var h = primera; h < desde.AddMinutes(minutos); h = h.AddMinutes(30))
        {
            var marca = new TextBlock { Text = h.ToLocalTime().ToString("HH:mm"), FontSize = 10, Foreground = (Brush)FindResource("Tenue") };
            Canvas.SetLeft(marca, etiqueta + (h - desde).TotalMinutes / minutos * ancho - 14);
            cab.Children.Add(marca);
        }
        s.Children.Add(cab);
        foreach (var g in grupos)
        {
            var ocurr = Calendario.Proximos(desde, minutos / 60.0, new[] { g });
            if (ocurr.Count == 0) continue;
            var fila = new Canvas { Width = etiqueta + ancho, Height = alto, Margin = new Thickness(0, 0, 0, 3) };
            fila.Children.Add(new TextBlock { Text = Calendario.Nombre(g.Nombre, A.NombresEnIngles), Width = etiqueta - 8, TextTrimming = TextTrimming.CharacterEllipsis, FontSize = 11, Foreground = Textos.Pincel(ColorDe(g)) });
            foreach (var o in ocurr)
            {
                double x0 = Math.Max(0, (o.InicioUtc - desde).TotalMinutes) / minutos * ancho;
                double x1 = Math.Min(minutos, (o.FinUtc - desde).TotalMinutes) / minutos * ancho;
                if (x1 - x0 < 1) continue;
                var r = new Border
                {
                    Width = x1 - x0 - 1, Height = alto - 4, Background = Textos.Pincel(EsRelleno(o.Fase) ? "#232A24" : "#2E3A2F"),
                    BorderBrush = Textos.Pincel(ColorDe(g)), BorderThickness = new Thickness(EsRelleno(o.Fase) ? 0 : 1),
                    ToolTip = $"{Traducir(o.Fase.Nombre)} · {o.InicioUtc.ToLocalTime():HH:mm}–{o.FinUtc.ToLocalTime():HH:mm}",
                    Child = new TextBlock { Text = Traducir(o.Fase.Nombre), FontSize = 10, Margin = new Thickness(3, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis, Foreground = (Brush)FindResource("Texto") },
                };
                Canvas.SetLeft(r, etiqueta + x0); Canvas.SetTop(r, 2);
                fila.Children.Add(r);
            }
            var linea = new Line { X1 = etiqueta + 30 / minutos * ancho, X2 = etiqueta + 30 / minutos * ancho, Y1 = 0, Y2 = alto, Stroke = Textos.Pincel("#8BE04E"), StrokeThickness = 2 };
            fila.Children.Add(linea);
            s.Children.Add(fila);
        }
        return new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = s };
    }
}
