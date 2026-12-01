using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Interfaz;

public sealed record CategoriaVM(int Id, string Nombre, string Icono, string Cuenta, Brush ColorCuenta, string Grupo)
{
    public Visibility VisGrupo => Grupo.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public override string ToString() => Nombre + (Cuenta.Length > 0 ? $", {Cuenta}" : "");
}
public sealed record LogroVM(Logro Logro, string Nombre, string Detalle, string Icono, double Avance, string Marca, Brush ColorMarca)
{
    public override string ToString() => $"{Nombre}, {Detalle}" + (Marca.Length > 0 ? $", {Marca}" : "");
}

/// <summary>Pestaña Logros: categorías, progreso de la cuenta, ficha y seguir como objetivo.</summary>
public partial class VentanaAlfa
{
    private const int CasiCompletados = -1, ColeccionesEnCurso = -2, LogrosQueSigues = -3, TerminarConOro = -4;
    private List<ColeccionConOro>? _conOro;
    private Catalogo? _conOroCat;
    private bool _conOroConCuenta;
    private DateTime _conOroFecha;
    private bool _calculandoConOro;
    private Logro? _logroFicha;
    private bool _logrosPintados;
    private Api.DatosCuenta? _logrosDeCuenta;

    // ---------------- progreso ----------------

    private static bool Hecho(Logro l) => Estado.Cuenta?.LogrosHechos.Contains(l.Id) == true;

    private static double AvanceDe(Logro l)
    {
        if (Hecho(l)) return 1;
        var av = Estado.Cuenta?.AvanceLogros.GetValueOrDefault(l.Id);
        return av is { total: > 0 } a ? Math.Clamp(a.hechos / (double)a.total, 0, 1) : 0;
    }

    /// <summary>Se puede intentar: no es histórico (o ya está hecho) y el juego no lo deja fuera de «casi completados».</summary>
    private static bool ParaCasi(Logro l) => Estado.Catalogo is { } cat && PuntosLogro.ParaCasi(cat, l);

    /// <summary>Lo que se cuenta como «logro» para el progreso (sin diarios ni repetibles).</summary>
    private static bool Cuenta(Logro l) => !l.Diario && !l.Repetible && l.Nombre.Length > 0;

    // ---------------- pintar ----------------

    private void PintarLogros()
    {
        var cat = Estado.Catalogo;
        if (cat is null) { LogrosResumen.Text = "Descarga la enciclopedia primero: botón «⬇ Descargar enciclopedia» en Inicio, o Ctrl+K → «descargar»."; return; }
        if (cat.Categorias.Count == 0) { LogrosResumen.Text = "Actualizando la enciclopedia para traer las categorías de logros…"; return; }

        var validos = cat.Logros.Where(Cuenta).ToList();
        var cuenta = Estado.Cuenta;
        LogrosCifras.Children.Clear();
        if (cuenta is null)
            LogrosCifras.Children.Add(Cifra("TU PROGRESO", "—", "Conecta tu clave de API para ver tus logros", "#E0B04B"));
        else
        {
            // Los históricos que no hiciste ya no se pueden hacer: no cuentan en el total
            var posibles = validos.Where(l => Hecho(l) || !PuntosLogro.Historico(cat, l)).ToList();
            int hechos = posibles.Count(Hecho);
            int puntos = PuntosLogro.Total(cat, cuenta);
            int deRepetir = puntos - cuenta.PuntosDiarios - cuenta.PuntosMensuales - cat.Logros.Sum(l => PuntosLogro.DeLogro(l, Hecho(l), cuenta.AvanceLogros.GetValueOrDefault(l.Id).hechos));
            int colecciones = posibles.Count(l => l.Coleccion && Hecho(l));
            // La misma cuenta que la lista «Casi completados» (antes contaba también los que estaban al 100 % sin cerrar)
            int casi = validos.Count(l => !Hecho(l) && ParaCasi(l) && AvanceDe(l) is >= 0.75 and < 1);
            var extra = new List<string>();
            if (cuenta.PuntosDiarios + cuenta.PuntosMensuales > 0) extra.Add($"{cuenta.PuntosDiarios + cuenta.PuntosMensuales:N0} de diarios y mensuales");
            if (deRepetir > 0) extra.Add($"{deRepetir:N0} de repetibles");
            LogrosCifras.Children.Add(Cifra("PUNTOS DE LOGRO", $"{puntos:N0}", extra.Count > 0 ? "incluye " + string.Join(" y ", extra) : "según la API", "#E0B04B"));
            LogrosCifras.Children.Add(Cifra("LOGROS", $"{hechos:N0} / {posibles.Count:N0}", "completados (sin los históricos que ya no se pueden hacer)", "#8BE04E"));
            LogrosCifras.Children.Add(Cifra("COLECCIONES", $"{colecciones:N0} / {posibles.Count(l => l.Coleccion):N0}", "completadas", "#B57BFF"));
            LogrosCifras.Children.Add(Cifra("CASI LOS TIENES", casi.ToString("N0"), "al 75 % o más (en «Casi completados»)", "#62A4DA"));
        }

        // También al llegar otra lectura de la cuenta: antes las cuentas «12/45» de cada categoría no cambiaban nunca (y si abrías
        // Logros antes de leer la cuenta, se quedaban en «45»)
        if (!_logrosPintados || ListaCategorias.ItemsSource is null || !ReferenceEquals(_logrosDeCuenta, cuenta))
        {
            _logrosDeCuenta = cuenta;
            var seleccion = (ListaCategorias.SelectedItem as CategoriaVM)?.Id;
            var lista = new List<CategoriaVM>
            {
                new(CasiCompletados, "★ Casi completados", "", "", Brushes.Transparent, "PARA TI"),
                new(ColeccionesEnCurso, "📚 Colecciones en curso", "", "", Brushes.Transparent, ""),
                new(TerminarConOro, "💰 Termínalas comprando", "", "", Brushes.Transparent, ""),
                new(LogrosQueSigues, "🎯 Los que sigues", "", "", Brushes.Transparent, ""),
            };
            var verde = Textos.Pincel("#8BE04E"); var tenue = (Brush)FindResource("Tenue");
            foreach (var g in cat.Grupos.OrderBy(g => g.Orden))
            {
                bool primero = true;
                foreach (var c in g.Categorias.Select(id => cat.Categorias.FirstOrDefault(x => x.Id == id)).OfType<CategoriaLogro>().OrderBy(c => c.Orden))
                {
                    var ls = c.Logros.Select(cat.LogroPorId.GetValueOrDefault).OfType<Logro>().Where(Cuenta).ToList();
                    if (ls.Count == 0) continue;
                    int h = ls.Count(Hecho);
                    lista.Add(new CategoriaVM(c.Id, c.Nombre, c.Icono, cuenta is null ? ls.Count.ToString() : $"{h}/{ls.Count}",
                        h == ls.Count && cuenta is not null ? verde : tenue, primero ? g.Nombre.ToUpperInvariant() : ""));
                    primero = false;
                }
            }
            ListaCategorias.ItemsSource = lista;
            _logrosPintados = true;
            if (seleccion is int sel && lista.FirstOrDefault(x => x.Id == sel) is { } vuelta) ListaCategorias.SelectedItem = vuelta;
            // Sin clave, las vistas de tu avance («Casi completados»…) salen vacías: se abre la primera categoría del juego
            if (ListaCategorias.SelectedItem is null)
                ListaCategorias.SelectedIndex = Estado.Cuenta is null ? Math.Max(0, lista.FindIndex(x => x.Id >= 0)) : 0;
        }
        else FiltrarLogros();
    }

    private void Categoria_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (ListaCategorias.SelectedItem is null) return;
        if (BuscarLogro.Text.Length > 0) BuscarLogro.Text = "";
        else FiltrarLogros();
    }

    private void BuscarLogro_Cambio(object s, TextChangedEventArgs e)
    {
        PistaLogro.Visibility = BuscarLogro.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        Luego("logros", FiltrarLogros);   // ~9.000 logros: se filtra al dejar de escribir
    }

    private void FiltroLogros_Click(object s, RoutedEventArgs e) => FiltrarLogros();

    private (Catalogo cat, Dictionary<int, string> nombres, Dictionary<int, string> textos)? _logrosNormalizados;

    /// <summary>Nombres y descripciones de los logros sin tildes (se preparan una vez por enciclopedia: son ~9.000).</summary>
    private (Dictionary<int, string> nombres, Dictionary<int, string> textos) Normalizados(Catalogo cat)
    {
        if (_logrosNormalizados is { } n && ReferenceEquals(n.cat, cat)) return (n.nombres, n.textos);
        var nombres = new Dictionary<int, string>(); var textos = new Dictionary<int, string>();
        foreach (var l in cat.Logros) { nombres[l.Id] = Datos.Buscador.Normalizar(l.Nombre ?? ""); textos[l.Id] = nombres[l.Id] + " " + Datos.Buscador.Normalizar(l.Descripcion ?? ""); }
        _logrosNormalizados = (cat, nombres, textos);
        return (nombres, textos);
    }

    private void FiltrarLogros()
    {
        var cat = Estado.Catalogo;
        if (cat is null) return;
        var t = BuscarLogro.Text.Trim();
        IEnumerable<Logro> q;
        string titulo;
        if (t.Length >= 2)
        {
            // 1.5: como en la Enciclopedia: palabras en cualquier orden, sin tildes, y también por lo que piden (la descripción);
            // primero lo que coincide en el nombre (antes, solo el nombre y las palabras seguidas)
            var consulta = Datos.Buscador.Normalizar(t);
            var palabras = consulta.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var (nombres, textos) = Normalizados(cat);
            q = cat.Logros.Where(Cuenta).Select(l =>
            {
                int p = Datos.Buscador.Puntuar(nombres[l.Id], consulta, palabras);
                if (p < 0 && palabras.Length > 0 && palabras.All(w => textos[l.Id].Contains(w, StringComparison.Ordinal))) p = 8;
                return (l, p);
            }).Where(x => x.p >= 0).OrderBy(x => x.p).ThenBy(x => x.l.Nombre.Length).Select(x => x.l).ToList();
            titulo = $"Resultados de «{t}»";
        }
        else if (ListaCategorias.SelectedItem is CategoriaVM c)
        {
            titulo = c.Nombre;
            q = c.Id switch
            {
                CasiCompletados => cat.Logros.Where(l => Cuenta(l) && !Hecho(l) && ParaCasi(l) && AvanceDe(l) is > 0 and < 1).OrderByDescending(AvanceDe),
                ColeccionesEnCurso => cat.Logros.Where(l => Cuenta(l) && l.Coleccion && !Hecho(l) && !PuntosLogro.Historico(cat, l) && AvanceDe(l) > 0).OrderByDescending(AvanceDe),
                LogrosQueSigues => A.Objetivos.Where(o => o < 0).Select(o => cat.LogroPorId.GetValueOrDefault(-o)).OfType<Logro>(),
                TerminarConOro => ColeccionesQueSeTerminanConOro(),
                _ => (cat.Categorias.FirstOrDefault(x => x.Id == c.Id)?.Logros ?? Array.Empty<int>()).Select(cat.LogroPorId.GetValueOrDefault).OfType<Logro>().Where(Cuenta),
            };
        }
        else return;

        if (LogOcultarHechos.IsChecked == true) q = q.Where(l => !Hecho(l));
        if (LogConObjeto.IsChecked == true) q = q.Where(l => l.Recompensas.Length > 0);
        // Los 80 primeros después de los filtros (antes se cortaba primero: con «con objeto» salían solo los de premio entre esos 80)
        int? alCasi = null;
        if (t.Length < 2 && ListaCategorias.SelectedItem is CategoriaVM { Id: CasiCompletados }) { alCasi = q.Count(l => AvanceDe(l) >= 0.75); q = q.Take(80); }   // 0.9.12: contados antes de cortar
        var verde = Textos.Pincel("#8BE04E"); var oro = Textos.Pincel("#E0B04B");
        var lista = q.Take(400).Select(l =>
        {
            double av = AvanceDe(l);
            var a = Estado.Cuenta?.AvanceLogros.GetValueOrDefault(l.Id);
            string marca = Hecho(l) ? "✔" : a is { total: > 0 } x ? $"{x.hechos}/{x.total}" : l.Puntos > 0 ? $"{l.Puntos} pts" : "";
            var detalle = (l.Coleccion ? "Colección · " : "") + Catalogo.SinMarcas(l.Descripcion.Length > 0 ? l.Requisito : l.Texto);
            if (_conOro?.FirstOrDefault(x => x.Logro.Id == l.Id) is { } co && ListaCategorias.SelectedItem is CategoriaVM { Id: TerminarConOro })
            {
                var monedas = Api.ClienteGw2.MonedasCache;
                // Si no cuesta oro, a la derecha va lo que sí cuesta (p. ej. el karma)
                marca = co.Oro > 0 || co.Monedas.Count == 0 ? $"~{GeneradorRuta.Moneda(co.Oro)}"
                    : $"{co.Monedas.First().Value:N0} {monedas?.GetValueOrDefault(co.Monedas.First().Key)?.Nombre ?? ""}".Trim();
                var extra = new List<string>();
                foreach (var (m, n) in co.Monedas) extra.Add($"{n:N0} {monedas?.GetValueOrDefault(m)?.Nombre ?? "moneda " + m}");
                foreach (var (d, nivel) in co.Disciplinas) extra.Add($"sube {Textos.Disciplinas.GetValueOrDefault(d, d)} a {nivel}");
                detalle = $"Colección · {Textos.N(co.Pasos, "paso", "pasos")}" + (extra.Count > 0 ? " · " + string.Join(" · ", extra) : " · solo con oro");
            }
            string icono = l.Icono.Length > 0 ? l.Icono : cat.CategoriaDe.GetValueOrDefault(l.Id)?.Icono ?? "";
            return new LogroVM(l, l.Nombre, detalle, icono, av, marca, Hecho(l) ? verde : oro);
        }).ToList();
        var antes = _logroFicha?.Id;
        ListaLogros.ItemsSource = lista;
        LogrosResumen.Text = $"{titulo} · {Textos.N(lista.Count, "logro", "logros")}" + (lista.Count >= 400 ? " (afina la búsqueda)" : "")
            // 1.8: sin seguir ninguno, cómo se sigue (antes solo «0 logros»)
            + (lista.Count == 0 && t.Length < 2 && ListaCategorias.SelectedItem is CategoriaVM { Id: LogrosQueSigues } ? " · elige un logro y pulsa «Seguir como objetivo» para tener aquí su ruta" : "")
            + (lista.Count == 0 && t.Length >= 2 ? " · prueba con menos palabras o busca en todo con Ctrl+K" : "")
            + (t.Length < 2 && ListaCategorias.SelectedItem is CategoriaVM { Id: CasiCompletados } ? $" ({alCasi ?? lista.Count(x => x.Avance >= 0.75)} al 75 % o más)" : "");
        if (antes is int id && lista.FirstOrDefault(v => v.Logro.Id == id) is { } sel) ListaLogros.SelectedItem = sel;
    }

    /// <summary>Las colecciones que se terminan solo con oro (se calculan la primera vez que se piden: unos segundos).</summary>
    private IEnumerable<Logro> ColeccionesQueSeTerminanConOro()
    {
        // Se recalcula si cambió la enciclopedia, si se calculó sin tu cuenta o hace más de 10 minutos (antes valía toda la sesión:
        // si fallaba la conexión quedaba vacío, y no se enteraba de las colecciones que terminabas)
        if (_conOro is not null && (!ReferenceEquals(_conOroCat, Estado.Catalogo) || (!_conOroConCuenta && Estado.Cuenta is not null) || DateTime.Now - _conOroFecha > TimeSpan.FromMinutes(10)))
            _conOro = null;
        if (_conOro is not null) return _conOro.Select(x => x.Logro);
        if (!_calculandoConOro && Estado.Catalogo is { } cat)
        {
            _calculandoConOro = true;
            Dispatcher.BeginInvoke(() => { if (_calculandoConOro) LogrosResumen.Text = "Calculando qué colecciones puedes terminar comprando… (unos segundos)"; });
            _ = ColeccionesConOro.CalcularAsync(cat, Estado.Cuenta).ContinueWith(t => Dispatcher.Invoke(() =>
            {
                _calculandoConOro = false;
                _conOro = t.IsCompletedSuccessfully ? t.Result : new();
                _conOroCat = cat; _conOroConCuenta = Estado.Cuenta is not null;
                // Si falló (sin conexión), se reintenta al cabo de un minuto en vez de quedarse vacío
                _conOroFecha = t.IsCompletedSuccessfully ? DateTime.Now : DateTime.Now.AddMinutes(-9);
                FiltrarLogros();
                if (!t.IsCompletedSuccessfully) { LogrosResumen.Text = "No se pudo calcular ahora (¿sin conexión con el Bazar?): se reintenta en un minuto."; return; }
                var subir = ColeccionesConOro.QueSubir(_conOro).FirstOrDefault();
                LogrosResumen.Text = $"Termínalas comprando · {_conOro.Count(x => x.SoloOro)} solo con oro, {_conOro.Count(x => !x.SoloOro && x.Disciplinas.Count == 0)} con oro y monedas que ya tienes"
                    + $" y {_conOro.Count(x => x.Disciplinas.Count > 0)} si subes una disciplina · {_conOro.Sum(x => x.Logro.Puntos)} puntos de logro en total"
                    + (subir.colecciones > 0 ? $" · subir {Textos.Disciplinas.GetValueOrDefault(subir.disciplina, subir.disciplina)} a {subir.nivel} te abre {subir.colecciones}" : "");
            }));
        }
        return Enumerable.Empty<Logro>();
    }

    private void Logro_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (ListaLogros.SelectedItem is LogroVM v) MostrarLogro(v.Logro);
    }

    /// <summary>Abre la ficha de un logro (desde la lista, una ficha de objeto o un objetivo).</summary>
    public void AbrirLogro(int id)
    {
        if (Estado.Catalogo?.LogroPorId.GetValueOrDefault(id) is not { } l) return;
        TabLogros.IsChecked = true;
        MostrarLogro(l);
    }

    private void MostrarLogro(Logro l)
    {
        var cat = Estado.Catalogo!;
        _logroFicha = l;
        LogroVacio.Visibility = Visibility.Collapsed;
        LogroFicha.Visibility = Visibility.Visible;
        var categoria = cat.CategoriaDe.GetValueOrDefault(l.Id);
        LogroIcono.Source = Imagen(l.Icono.Length > 0 ? l.Icono : categoria?.Icono ?? "");
        LogroCategoria.Text = categoria is null ? "LOGRO" : $"{categoria.Grupo.ToUpperInvariant()} · {categoria.Nombre.ToUpperInvariant()}";
        LogroNombre.Text = l.Nombre;
        LogroTexto.Text = Catalogo.SinMarcas(l.Texto);
        LogroTexto.Visibility = l.Texto.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        LogroRequisito.Text = Catalogo.SinMarcas(l.Requisito);

        LogroChips.Children.Clear();
        if (Hecho(l)) LogroChips.Children.Add(Chip.Crear("Completado", "#8BE04E"));
        if (l.Coleccion) LogroChips.Children.Add(Chip.Crear("Colección", "#B57BFF"));
        if (l.Puntos > 0) LogroChips.Children.Add(Chip.Crear($"{l.Puntos} puntos de logro", "#E0B04B"));
        if (l.Repetible) LogroChips.Children.Add(Chip.Crear("Repetible", "#62A4DA"));
        if (l.Oculto) LogroChips.Children.Add(Chip.Crear("Oculto", "#8F998F"));
        if (Estado.Cuenta is null) LogroChips.Children.Add(Chip.Crear("Sin clave de API: no sé cómo vas", "#8F998F"));

        double av = AvanceDe(l);
        var a = Estado.Cuenta?.AvanceLogros.GetValueOrDefault(l.Id);
        LogroBarra.Value = av;
        LogroAvance.Text = Hecho(l) ? "¡Completado!" : a is { total: > 0 } x ? $"Llevas {x.hechos} de {x.total} ({av:P0})"
            : Estado.Cuenta is null ? "" : "Aún no lo has empezado";
        if (l.Niveles is { Length: > 1 } n && l.PuntosNivel is { } pn)
            LogroAvance.Text += " · niveles: " + string.Join(" → ", n.Zip(pn).Select(z => $"{z.First} ({z.Second} pts)"));

        bool siguiendo = A.Objetivos.Contains(-l.Id);
        BotonSeguirLogro.Content = siguiendo ? "✔  Ya lo sigues" : "🎯  Seguir como objetivo";
        BotonSeguirLogro.IsEnabled = !Hecho(l);

        // Recompensas
        LogroPremios.Children.Clear();
        foreach (var o in l.Recompensas.Select(cat.Buscar).OfType<Objeto>())
        {
            var b = new Button { Content = o.Nombre, Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 6),
                Foreground = (Brush)new ColorRareza().Convert(o.Rareza, null!, null!, null!), ToolTip = "Abrir su ficha" };
            b.Click += (_, _) => AbrirFicha(o.Id);
            LogroPremios.Children.Add(b);
        }
        foreach (var p in l.OtrosPremios ?? Array.Empty<string>())
        {
            var partes = p.Split(':', 2);
            string texto = partes[0] switch
            {
                "Monedas" => "💰 " + GeneradorRuta.Moneda(int.TryParse(partes[1], out var c) ? c : 0),
                "Maestría" => "Punto de maestría" + (partes[1].Length > 0 ? $" ({Textos.Regiones.GetValueOrDefault(partes[1], partes[1])})" : ""),
                "Title" or "Título" => "Un título",
                _ => p,
            };
            LogroPremios.Children.Add(Chip.Crear(texto, "#E0B04B"));
        }
        LogroTituloPremios.Visibility = LogroPremios.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        // Requisitos previos
        LogroPrevios.Children.Clear();
        foreach (var pid in l.Previos ?? Array.Empty<int>())
        {
            var previo = cat.LogroPorId.GetValueOrDefault(pid);
            var t = new TextBlock { Text = (previo is not null && Hecho(previo) ? "✔ " : "○ ") + (previo?.Nombre ?? $"Logro {pid}"), Margin = new Thickness(0, 0, 0, 4),
                Cursor = Cursors.Hand, TextDecorations = TextDecorations.Underline, Foreground = (Brush)FindResource("Texto") };
            LogroPrevios.Children.Add(Clic.Boton(t, () => AbrirLogro(pid), $"{t.Text}: abrir el logro"));
        }
        LogroTituloPrevios.Visibility = LogroPrevios.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        // Pasos (bits)
        LogroPasos.Children.Clear();
        var hechos = Estado.Cuenta?.PasosHechos.GetValueOrDefault(l.Id);
        // Primero lo que te falta (antes, en «50 de 51» el único pendiente quedaba al final de la lista), en el orden del juego
        foreach (int i in Enumerable.Range(0, l.Pedidos.Length).OrderBy(i => Hecho(l) || hechos?.Contains(i) == true))
        {
            var p = l.Pedidos[i];
            // 0.9.12: si pide N de M y la terminaste, solo los que hiciste (antes salían todos ✔)
            bool parcial = l.Pasos > 0 && l.Pasos < l.Pedidos.Length && hechos is not null;
            bool ok = hechos?.Contains(i) == true || (Hecho(l) && !parcial);
            var o = p.Id > 0 ? cat.Buscar(p.Id) : null;
            // Pasos que piden una mini o un aspecto: su nombre y el objeto que lo da (antes salía «Paso 1», «Paso 2»…)
            string? nombrePaso = null, comoPaso = null;
            if (o is null && p.Texto.Length == 0 && Api.Desbloqueos.PasoDeColeccion(l.Id, i) is { } pc)
            {
                nombrePaso = Api.Desbloqueos.Nombre(pc.tipo, pc.id) ?? (pc.tipo == 'm' ? "Una mini" : "Un aspecto");
                var (comerciables, ligados) = Api.Desbloqueos.ObjetosQueDan(pc.tipo, pc.id);
                o = comerciables.Concat(ligados).Select(cat.Buscar).FirstOrDefault(x => x is not null);
                comoPaso = (pc.tipo == 'm' ? "mini" : "aspecto") + (o is not null && o.Nombre != nombrePaso ? $" · lo da «{o.Nombre}»" : "");
            }
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var marca = new TextBlock { Text = ok ? "✔" : "○", Width = 20, Foreground = Textos.Pincel(ok ? "#8BE04E" : "#8F998F") };
            DockPanel.SetDock(marca, Dock.Left);
            f.Children.Add(marca);
            if (o is not null)
            {
                var img = new Image { Source = Imagen(o.Icono), Width = 22, Height = 22, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Top };
                DockPanel.SetDock(img, Dock.Left);
                f.Children.Add(img);
                f.Cursor = Cursors.Hand; f.Background = Brushes.Transparent; f.ToolTip = "Abrir su ficha";
            }
            var textos = new StackPanel();
            textos.Children.Add(new TextBlock { Text = nombrePaso ?? o?.Nombre ?? (p.Texto.Length > 0 ? Catalogo.SinMarcas(p.Texto) : $"Paso {i + 1}"), TextWrapping = TextWrapping.Wrap, Foreground = (Brush)FindResource(ok ? "Tenue" : "Texto") });
            var sub = comoPaso ?? (o is not null && p.Texto.Length > 0 ? Catalogo.SinMarcas(p.Texto) : null);
            if (sub is not null) textos.Children.Add(new TextBlock { Text = sub, FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = (Brush)FindResource("Tenue") });
            f.Children.Add(textos);
            LogroPasos.Children.Add(o is { } oPaso ? Clic.Boton(f, () => AbrirFicha(oPaso.Id), $"{(ok ? "Hecho" : "Pendiente")}: {oPaso.Nombre}. Abrir su ficha") : f);
        }
        LogroTituloPasos.Text = l.Pedidos.Length == 0 ? "" : (l.Pasos > 0 && l.Pasos < l.Pedidos.Length
            ? $"PASOS ({Math.Min(hechos?.Count ?? (Hecho(l) ? l.Pasos : 0), l.Pasos)} de {l.Pasos}, entre {l.Pedidos.Length})"   // 0.9.12: pide N de M
            : $"PASOS ({(hechos?.Count ?? 0) + (Hecho(l) ? l.Pedidos.Length - (hechos?.Count ?? 0) : 0)} de {l.Pedidos.Length})");
        LogroTituloPasos.Visibility = l.Pedidos.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SeguirLogro_Click(object s, RoutedEventArgs e)
    {
        if (_logroFicha is null) return;
        int clave = -_logroFicha.Id;
        Estado.Seguir(clave);
        A.ObjetivoActivo = clave;
        A.Guardar();
        Estado.Avisar();
        TabObjetivos.IsChecked = true;
        ListaObjetivos.SelectedItem = ((List<ObjetivoVM>)ListaObjetivos.ItemsSource).FirstOrDefault(o => o.Id == clave);
    }

    private static readonly HttpClient HttpWiki = new() { Timeout = TimeSpan.FromSeconds(15) };

    /// <summary>La wiki está en inglés: se pide el nombre en inglés a la API para abrir la página exacta.</summary>
    private async void WikiLogro_Click(object s, RoutedEventArgs e)
    {
        if (_logroFicha is null) return;
        string nombre = _logroFicha.Nombre;
        try
        {
            using var doc = JsonDocument.Parse(await HttpWiki.GetStringAsync($"https://api.guildwars2.com/v2/achievements/{_logroFicha.Id}?lang=en"));
            nombre = doc.RootElement.GetProperty("name").GetString() ?? nombre;
        }
        catch { }
        Abrir($"https://wiki.guildwars2.com/index.php?search={Uri.EscapeDataString(nombre)}");
    }
}
