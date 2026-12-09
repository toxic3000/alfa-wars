using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Exploracion;
using AlfaWars.Objetivos;

namespace AlfaWars.Interfaz;

public sealed record MisionVM(Mision Mision, string Nombre, string Detalle)
{
    public override string ToString() => $"{Nombre}, {Detalle}";
}

/// <summary>
/// 3.3: lo visual de la ventana. Inicio con mosaicos grandes («¿Qué quieres hacer hoy?») y los datos guardados en «Ver todos mis datos»;
/// Guías con el mapa dibujado, las rutas por tipo y las misiones.
/// </summary>
public partial class VentanaAlfa
{
    // ---------------- Inicio ----------------

    private Pulsable MosaicoInicio(string icono, string nombre, string debajo, string color, Action al, double? fraccion = null)
    {
        var pincel = Textos.Pincel(color);
        var ic = new TextBlock { Text = icono, FontSize = 34, Foreground = pincel, FontFamily = new FontFamily("Segoe UI Symbol, Segoe UI Emoji"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        FrameworkElement cabeza = fraccion is double f ? new Anillo(f, pincel, ic, 78) : new Grid { Width = 78, Height = 78, Children = { ic } };
        if (fraccion is null) ic.FontSize = 46;
        cabeza.HorizontalAlignment = HorizontalAlignment.Center;
        var marco = new Border
        {
            Background = (Brush)FindResource("Tarjeta"), BorderBrush = (Brush)FindResource("Borde"), BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 18, 12, 16), MinHeight = 182,
            Child = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    cabeza,
                    new TextBlock { Text = nombre, FontSize = 16, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) },
                    new TextBlock { Text = debajo, FontSize = 12.5, Foreground = pincel, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 3, 0, 0) },
                },
            },
        };
        marco.MouseEnter += (_, _) => marco.BorderBrush = pincel;
        marco.MouseLeave += (_, _) => marco.BorderBrush = (Brush)FindResource("Borde");
        var b = Clic.Boton(marco, al, debajo.Length > 0 ? $"{nombre}: {debajo}" : nombre);
        b.Margin = new Thickness(0, 0, 12, 12);
        return b;
    }

    private static string Corto(string s, int n) => s.Length <= n ? s : s[..(n - 1)].TrimEnd() + "…";

    /// <summary>«¿Qué quieres hacer hoy?»: ocho mosaicos, con un anillo en los que tienen progreso.</summary>
    private void PintarMosaicos()
    {
        InicioMosaicos.Children.Clear();
        PintarResto();
        PintarAhora();
        var c = Estado.Cuenta;
        var j = Estado.Jugador;
        PintarSaludo();

        var mapa = j is null ? null : Mapas.Buscar(j.MapaId);
        string Aqui(TipoRuta m) => mapa is null ? "" : Explorador.Quedan(mapa.Id, m) is var (q, t) && t > 0 ? (q == 0 ? "✔ todos en este mapa" : $"quedan {q} en este mapa") : "ver mapas";
        double? Frac(TipoRuta m) => mapa is null ? null : Explorador.Quedan(mapa.Id, m) is var (q, t) && t > 0 ? (t - q) / (double)t : null;

        void Uno(string ic, string n, string d, string col, Action al, double? f = null) => InicioMosaicos.Children.Add(MosaicoInicio(ic, n, d, col, al, f));
        Uno(VisualRuta.Icono(TipoRuta.Todo), "Explorar un mapa", mapa?.Nombre ?? "elige uno", VisualRuta.Color(TipoRuta.Todo), () => AbrirGuias(TipoRuta.Todo), Frac(TipoRuta.Todo));
        Uno("✦", "Puntos de héroe", Aqui(TipoRuta.Heroe) is { Length: > 0 } ah ? ah : "para tu especialización", VisualRuta.Color(TipoRuta.Heroe), () => AbrirGuias(TipoRuta.Heroe), Frac(TipoRuta.Heroe));
        Uno("✧", "Puntos de dominio", Aqui(TipoRuta.Dominio) is { Length: > 0 } ad ? ad : "para tus maestrías", VisualRuta.Color(TipoRuta.Dominio), () => AbrirGuias(TipoRuta.Dominio), Frac(TipoRuta.Dominio));
        Uno("★", "Hacer una misión", "te llevo hasta ella", VisualRuta.Color(TipoRuta.Mision), IrAMisiones);

        var obj = A.ObjetivoMostrado is int id ? Estado.Ruta(id) : null;
        Uno("🎯", "Mi meta", obj is null ? "elige qué conseguir" : Corto(obj.Nombre, 30), "#E0B04B", () => IrAComando(obj is null ? "tab:Enciclopedia" : "tab:Objetivos"), obj is null ? null : Estado.Avance(obj));
        var ahora = DateTime.UtcNow;
        var ev = Eventos.Calendario.Proximos(ahora, 3).Where(o => !Eventos.Calendario.EsRelleno(o.Fase) && o.InicioUtc > ahora && !Eventos.Calendario.Hecho(o)).OrderBy(o => o.InicioUtc).FirstOrDefault();
        Uno("⏰", "Ir a un evento", ev is null ? "" : $"{Corto(Eventos.Calendario.Nombre(ev.Fase, A.NombresEnIngles), 24)} · {Math.Max(1, (int)(ev.InicioUtc - ahora).TotalMinutes)} min", "#62A4DA", () => IrAComando("tab:Eventos"));
        var b = c?.BovedaDiaria;
        Uno("☀", "Tareas de hoy", b is null ? "Bóveda del Brujo" : b.MetaReclamada ? "✔ premio recogido" : $"{b.MetaActual} de {b.MetaTotal}", "#FFB86B", () => IrAComando("tab:Hoy"), b is { MetaTotal: > 0 } ? b.MetaActual / (double)b.MetaTotal : null);
        Uno("💰", "Ganar oro", c is null || c.SinCartera ? "ideas para hoy" : $"tienes {GeneradorRuta.Moneda(c.Oro).Split(' ')[0]}", "#FFD75E", () => IrAComando("tab:Oro"));
    }

    private void PintarSaludo()
    {
        var j = Estado.Jugador;
        bool activa = Explorador.Activo;
        InicioSaludo.Text = activa ? $"Te estoy guiando: {Explorador.Titulo}" : Hola();
        InicioSaludoSub.Text = activa ? (PasoGuia.Ahora(j) is { Estado: EstadoGuia.Ir } p ? $"Siguiente: {p.Icono} {p.Donde}, a {p.Metros:0} m" : j is null ? "Abre el juego y sigue las flechas del suelo." : PasoGuia.Ahora(j)?.Donde ?? "")
            : j is null ? "Elige y, al entrar al juego, sigue las flechas del suelo." : "Elige y sigue las flechas del suelo en el juego.";
        InicioParar.Visibility = activa ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>3.5: «Hola» y cómo está Tyria (día o noche, y cuánto falta para el reinicio). La pregunta «¿Qué quieres hacer?» es solo del lobo.</summary>
    private static string Hola()
    {
        var ahora = DateTime.UtcNow;
        string dia = "";
        if (Eventos.Calendario.Grupos.FirstOrDefault(g => g.Id == "core-dn") is { } dn
            && Eventos.Calendario.Proximos(ahora, 0.01, new[] { dn }).FirstOrDefault(o => o.EnCurso(ahora)) is { } o)
            dia = $" · en Tyria es {Eventos.Calendario.Nombre(o.Fase.Nombre, false).ToLowerInvariant()}";
        return $"Hola{dia} · reinicio en {Estado.Duracion(Estado.Reinicios().diario)}";
    }

    private readonly System.Windows.Threading.DispatcherTimer _relojVivo = new() { Interval = TimeSpan.FromSeconds(2) };
    private string _vivo = "";

    /// <summary>Con la ventana a la vista mientras juegas (otro monitor): el saludo, tu sitio en el mapa y lo que vas haciendo.</summary>
    private void PintarVivo()
    {
        if (Estado.Jugador is not { } j) return;
        if (PagInicio.Visibility == Visibility.Visible) { PintarSaludo(); return; }
        if (TabGuias.IsChecked != true || _verMisiones || _mapaFicha is not { } m || !Mapas.Es(j.MapaId, m.Id)) return;
        var hechos = _puntosFicha.Count(p => Explorador.EstaHecho(m.Id, p)).ToString();
        if (_vivo != hechos) { _vivo = hechos; PintarFichaMapa(); } else DibujarRuta(m);
    }

    private void InicioParar_Click(object s, RoutedEventArgs e) { Explorador.Terminar(); PintarMosaicos(); }

    /// <summary>Lo de abajo (la enciclopedia ya descargada, las búsquedas) solo con «Ver todos mis datos» abierto.</summary>
    private void PintarResto()
    {
        CajaCatalogo.Visibility = Estado.Catalogo is null || InicioTodo.IsExpanded ? Visibility.Visible : Visibility.Collapsed;
        InicioAccesosTitulo.Visibility = InicioAccesos.Visibility = InicioTodo.IsExpanded ? Visibility.Visible : Visibility.Collapsed;
    }

    private bool _abriendoTodo;
    private void InicioTodo_Cambio(object s, RoutedEventArgs e)
    {
        if (_iniciando || _abriendoTodo || InicioTodo is null) return;
        A.InicioTodo = InicioTodo.IsExpanded; A.Guardar();
        PintarResto();
    }

    // ---------------- Guías: rutas por tipo, el mapa y las misiones ----------------

    private TipoRuta _modoFicha = TipoRuta.Todo;
    private bool _verMisiones;
    private Mision? _misionFicha;

    private static readonly TipoRuta[] Modos = { TipoRuta.Todo, TipoRuta.Heroe, TipoRuta.Dominio, TipoRuta.Vistas, TipoRuta.Corazones, TipoRuta.PuntosRuta };

    /// <summary>Abre Guías con ese tipo de ruta; en un mapa donde te quede algo, si en el de ahora no hay.</summary>
    private async void AbrirGuias(TipoRuta modo)
    {
        _modoFicha = modo;
        TabGuias.IsChecked = true;
        VerMisiones(false);
        await PintarMapas();
        if (modo == TipoRuta.Todo && Estado.Jugador is null) { PintarFichaMapa(); return; }
        int aqui = Estado.Jugador is { } j && Mapas.Buscar(j.MapaId) is { } mj ? mj.Id : _mapaFicha?.Id ?? 15;
        int nivel = Estado.Cuenta?.Personajes.FirstOrDefault(p => p.Nombre == Explorador.Personaje)?.Nivel ?? 80;
        int ir = modo == TipoRuta.Todo || Explorador.Quedan(aqui, modo).quedan > 0 ? aqui
            : Explorador.SiguienteMapa(modo, aqui, nivel)?.mapa.Id ?? aqui;
        if (_mapaFicha?.Id == ir) PintarFichaMapa(); else AbrirMapa(ir);
    }

    private DateTime _hechosLeidos = DateTime.MinValue;
    private string _hechosDe = "";

    /// <summary>Qué puntos de héroe y de dominio tienes ya según la API (también con el juego cerrado): cada 5 minutos como mucho.</summary>
    private async Task LeerHechos()
    {
        if (Estado.Cuenta is not { } c || !c.PermisosClave.Contains("progression") || (_hechosDe == Explorador.Personaje && DateTime.UtcNow - _hechosLeidos < TimeSpan.FromMinutes(5))) return;
        var pj = Explorador.Personaje;
        _hechosLeidos = DateTime.UtcNow; _hechosDe = pj;
        var h = c.PermisosClave.Contains("characters") && c.Personajes.Any(p => p.Nombre == pj) ? await Api.ClienteGw2.DesafiosHechos(pj) : null;
        Explorador.Confirmar(pj, h, await Api.ClienteGw2.DominioHechos());
        if (TabGuias.IsChecked == true && !_verMisiones) PintarFichaMapa();
    }

    /// <summary>Abre Guías en las misiones (desde Inicio y el menú del juego).</summary>
    internal void IrAMisiones() { TabGuias.IsChecked = true; VerMisiones(true); BuscarMapa.Focus(); }

    private void GuiasMapas_Click(object s, RoutedEventArgs e) => VerMisiones(false);
    private void GuiasMisiones_Click(object s, RoutedEventArgs e) => VerMisiones(true);

    private void VerMisiones(bool si)
    {
        GuiasMapas.IsChecked = !si; GuiasMisiones.IsChecked = si;
        if (si == _verMisiones) return;
        _verMisiones = si;
        ListaMapas.Visibility = FiltrosMapa.Visibility = si ? Visibility.Collapsed : Visibility.Visible;
        ListaMisiones.Visibility = si ? Visibility.Visible : Visibility.Collapsed;
        PistaMapa.Text = si ? "🔍  Buscar misión…" : "🔍  Buscar mapa…";
        BuscarMapa.Text = "";
        if (si) FiltrarMisiones();
        else { _misionFicha = null; if (_mapas.Count > 0) FiltrarMapas(); PintarFichaMapa(); }
        if (si && _misionFicha is null) { MapaFicha.Visibility = Visibility.Collapsed; MapaVacio.Visibility = Visibility.Visible; MapaVacio.Text = "Elige una misión de la lista\ny te llevo hasta ella."; }
        else if (!si && _mapaFicha is null) { MapaFicha.Visibility = Visibility.Collapsed; MapaVacio.Visibility = Visibility.Visible; MapaVacio.Text = "Elige un mapa de la lista."; }
        else if (!si) { MapaFicha.Visibility = Visibility.Visible; MapaVacio.Visibility = Visibility.Collapsed; }
    }

    private void FiltrarMisiones()
    {
        var t = BuscarMapa.Text.Trim();
        var cmp = CultureInfo.InvariantCulture.CompareInfo;
        var lista = DatosMapas.Misiones.Where(q => q.Paradas.Length > 0 && (t.Length == 0 || cmp.IndexOf(q.Nombre, t, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0
                || q.Paradas.Any(p => cmp.IndexOf(p.Nombre, t, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)))
            .Select(q => new MisionVM(q, q.Nombre, string.Join(" · ", new[] { q.Temporada, q.Nivel > 1 ? $"nivel {q.Nivel}" : "", Mapas.Buscar((uint)q.Paradas[0].Mapa)?.Nombre ?? "" }.Where(x => x.Length > 0)))).ToList();
        ListaMisiones.ItemsSource = lista;
        MapasResumen.Text = Textos.N(lista.Count, "misión", "misiones");
        if (_misionFicha is { } f) ListaMisiones.SelectedItem = lista.FirstOrDefault(v => v.Mision.Id == f.Id);
    }

    private void ListaMisiones_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (ListaMisiones.SelectedItem is not MisionVM v || !_verMisiones) return;
        _misionFicha = v.Mision;
        PintarFichaMision();
    }

    private void PintarFichaMision()
    {
        if (_misionFicha is not { } q) return;
        MapaVacio.Visibility = Visibility.Collapsed; MapaFicha.Visibility = Visibility.Visible;
        MapaModos.Visibility = MapaDetalles.Visibility = MapaExtra.Visibility = MapaBarra.Visibility = Visibility.Collapsed;
        MapaRegion.Text = (q.Temporada.Length > 0 ? q.Temporada : "Historia").ToUpperInvariant();
        MapaNombre.Text = q.Nombre;
        var primera = Explorador.Comienzo(q) ?? q.Paradas[0];
        var mapa = Mapas.Buscar((uint)primera.Mapa);
        MapaInfoTexto.Text = (q.Objetivos.Length > 0 ? string.Join("\n", q.Objetivos.Take(3).Select((o, i) => $"{i + 1}. {o}")) + "\n" : "")
            + (mapa is null ? "" : $"📍 {mapa.Nombre}" + (primera.SoloMapa ? " (no se sabe el sitio exacto: te llevo hasta el mapa)" : primera.Nombre.Length > 0 ? $" · {primera.Nombre}" : ""));
        BotonGuiar.Content = Explorador.Mision?.Id == q.Id ? "✔  Guiando en el juego" : "▶  Guiarme";
        var paradas = new[] { primera }.Where(p => !p.SoloMapa).Select((p, i) => new Punto(TipoPunto.Destino, i, p.Nombre, p.X, p.Y)).ToList();
        Dibujo.Poner(primera.Mapa, paradas.Select(p => (p, false)).ToList(), paradas, VisualRuta.Color(TipoRuta.Mision), Yo(primera.Mapa));
    }

    private static (double, double)? Yo(int mapa) => Estado.Jugador is { } j && Mapas.Es(j.MapaId, mapa) ? (j.ContX, j.ContY) : null;

    /// <summary>Los botones grandes de tipo de ruta, con cuántos quedan, y el mapa dibujado.</summary>
    private void PintarRutaFicha(MapaInfo m)
    {
        MapaModos.Visibility = MapaDetalles.Visibility = MapaExtra.Visibility = MapaBarra.Visibility = Visibility.Visible;
        MapaModos.Children.Clear();
        foreach (var modo in Modos)
        {
            var (quedan, total) = Explorador.Quedan(m.Id, modo);
            bool elegido = modo == _modoFicha;
            var color = Textos.Pincel(total == 0 ? "#5A635A" : VisualRuta.Color(modo));
            var caja = new Border
            {
                CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 6, 14, 6), BorderThickness = new Thickness(2), BorderBrush = elegido ? color : Brushes.Transparent,
                Background = (Brush)FindResource("Tarjeta"),
                Child = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new TextBlock { Text = VisualRuta.Icono(modo), FontSize = 20, Foreground = color, FontFamily = new FontFamily("Segoe UI Symbol"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 9, 0) },
                        new StackPanel { Children = { new TextBlock { Text = Explorador.NombreModo(modo), FontSize = 13, FontWeight = FontWeights.SemiBold }, new TextBlock { Text = total == 0 ? "no hay" : quedan == 0 ? "✔ todos" : $"quedan {quedan} de {total}", FontSize = 11, Foreground = color } } },
                    },
                },
            };
            var b = Clic.Boton(caja, () => { _modoFicha = modo; PintarFichaMapa(); }, Explorador.NombreModo(modo));
            b.Margin = new Thickness(0, 0, 8, 8);
            MapaModos.Children.Add(b);
        }
        DibujarRuta(m);
    }

    private void DibujarRuta(MapaInfo m)
    {
        // Con una ruta de un tipo, solo se ven esos puntos: el mapa respira
        var vistos = _puntosFicha.Where(p => Explorador.EnRuta(_modoFicha, p.Tipo)).Select(p => (p, hecho: Explorador.EstaHecho(m.Id, p))).ToList();
        var yo = Yo(m.Id);
        var ruta = Mapas.Ordenar(vistos.Where(x => !x.hecho).Select(x => x.p).ToList(), yo is { } q ? ((float)q.Item1, (float)q.Item2) : null);
        Dibujo.Poner(m.Id, vistos, ruta, VisualRuta.Color(_modoFicha), yo);
    }

    private static string TextoRuta(int quedan, double metros) => quedan == 0 ? "¡Aquí ya no te queda nada!" : $"{(quedan == 1 ? "Queda 1 punto" : $"Quedan {quedan} puntos")} · unos {Math.Max(0.1, metros / 1000):0.0} km";
}
