using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Guias;
using AlfaWars.Objetivos;
using Microsoft.Win32;

namespace AlfaWars.Interfaz;

public sealed record FilaVM(int Id, string Nombre, string Rareza, string Tipo, int Nivel, string Icono, string Marca);
public sealed record ObjetivoVM(int Id, string Nombre, string Icono, double Avance, string Resumen, string Activo);
public sealed record PasoVM(string Numero, string Icono, string Texto, string Nota, bool Hecho, Brush ColorNota, NodoRuta Nodo);
public sealed record CompraVM(string Icono, string Texto, string Precio);

public partial class VentanaAlfa : Window
{
    private readonly DispatcherTimer _esperaBusqueda = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly DispatcherTimer _reloj = new() { Interval = TimeSpan.FromSeconds(20) };
    private FilaVM? _seleccion;
    private NodoRuta? _rutaFicha;
    private NodoRuta? _rutaObjetivo;
    private List<PasoRuta> _pasosObjetivo = new();
    private bool _iniciando = true;
    private static Progreso A => Estado.Ajustes;

    public VentanaAlfa()
    {
        InitializeComponent();
        PieVersion.Text = $"Alfa Wars {typeof(App).Assembly.GetName().Version?.ToString(3)} · toxic3000 · La Jauría";
        _esperaBusqueda.Tick += (_, _) => { _esperaBusqueda.Stop(); Filtrar(); };
        _reloj.Tick += (_, _) => { PintarCabecera(); PintarPie(); if (PagHoy.Visibility == Visibility.Visible) PintarHoy(); };
        _reloj.Start();

        FiltroTipo.ItemsSource = new[] { "Todo tipo" }.Concat(Textos.Tipos.Values.Distinct().OrderBy(x => x)).ToList();
        FiltroRareza.ItemsSource = new[] { "Toda rareza" }.Concat(Textos.Rarezas.Values.Select(r => r.nombre)).ToList();
        FiltroTipo.SelectedIndex = 0; FiltroRareza.SelectedIndex = 0;

        Opacidad.Value = A.Opacidad;
        OcultarMapa.IsChecked = A.OcultarConMapa;
        Compacto.IsChecked = A.PanelCompacto;
        ChkWindows.IsChecked = Arranque.Activo;
        ListaGuias.ItemsSource = CargadorGuias.CargarTodas(Guias.Rutas.GuiasIncluidas, Guias.Rutas.GuiasUsuario);

        // Recordar tamaño y posición
        Width = A.VentanaAncho; Height = A.VentanaAlto;
        if (!double.IsNaN(A.VentanaX) && A.VentanaX > SystemParameters.VirtualScreenLeft - 50 && A.VentanaX < SystemParameters.VirtualScreenWidth - 100)
        { WindowStartupLocation = WindowStartupLocation.Manual; Left = A.VentanaX; Top = A.VentanaY; }
        if (A.VentanaMaximizada) WindowState = WindowState.Maximized;
        StateChanged += (_, _) => BorderThickness = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        Closing += (_, _) => GuardarVentana();

        Estado.Cambio += Refrescar;
        Closed += (_, _) => { Estado.Cambio -= Refrescar; _reloj.Stop(); };
        _iniciando = false;

        foreach (RadioButton r in Pestanas.Children) if ((string)r.Tag == A.UltimaPestana) r.IsChecked = true;
        Asistente.Visibility = !A.AsistenteVisto && (Estado.Catalogo is null || Estado.Cuenta is null) ? Visibility.Visible : Visibility.Collapsed;
        Refrescar();
    }

    private void GuardarVentana()
    {
        A.VentanaMaximizada = WindowState == WindowState.Maximized;
        if (WindowState == WindowState.Normal) { A.VentanaX = Left; A.VentanaY = Top; A.VentanaAncho = Width; A.VentanaAlto = Height; }
        A.Guardar();
    }

    // ---------------- barra de título ----------------

    private void Minimizar_Click(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximizar_Click(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CerrarVentana_Click(object s, RoutedEventArgs e) => Close();

    // ---------------- general ----------------

    private void Refrescar()
    {
        PintarCabecera();
        PintarPie();
        PintarCatalogo();
        PintarInicio();
        PintarObjetivos();
        if (PagHoy.Visibility == Visibility.Visible) PintarHoy();
        if (PagCuenta.Visibility == Visibility.Visible) PintarCuenta();
        if (_seleccion is not null && PagEnciclopedia.Visibility == Visibility.Visible) _ = MostrarFicha(_seleccion, false);
    }

    private void PintarCabecera()
    {
        var c = Estado.Cuenta;
        CabCuenta.Text = c is null ? "Sin API key" : c.Cuenta;
        CabDetalle.Text = c is null ? "Ajustes → API key para ver tu progreso"
            : $"{c.Personajes.Count} personajes · {c.LogrosHechos.Count:N0} logros · act. {c.Fecha:HH:mm}";
        CabOro.Text = c is null ? "" : "◉ " + GeneradorRuta.Moneda(c.Oro);
        CabReinicio.Text = $"Reinicio diario en {Estado.Duracion(Estado.Reinicios().diario)}";
    }

    private void PintarPie()
    {
        var verde = (Brush)FindResource("Acento"); var gris = (Brush)FindResource("Tenue");
        PieApi.Text = Estado.Cuenta is null ? "● API sin conectar" : $"● API: {Estado.Cuenta.Cuenta}";
        PieApi.Foreground = Estado.Cuenta is null ? gris : verde;
        PieCatalogo.Text = Estado.Catalogo is null ? "● Sin enciclopedia" : $"● Enciclopedia: {Estado.Catalogo.Objetos.Count:N0} objetos";
        PieCatalogo.Foreground = Estado.Catalogo is null ? gris : verde;
        var j = Estado.Jugador;
        PieJuego.Text = j is null ? "● Juego cerrado" : $"● En el juego: {j.Personaje}";
        PieJuego.Foreground = j is null ? gris : verde;
    }

    private void Tab_Cambio(object s, RoutedEventArgs e)
    {
        if (_iniciando || PagInicio is null) return;
        PagInicio.Visibility = Vis(TabInicio);
        PagHoy.Visibility = Vis(TabHoy);
        PagCuenta.Visibility = Vis(TabCuenta);
        PagEnciclopedia.Visibility = Vis(TabEnciclopedia);
        PagObjetivos.Visibility = Vis(TabObjetivos);
        PagGuias.Visibility = Vis(TabGuias);
        PagAjustes.Visibility = Vis(TabAjustes);
        if (s is RadioButton r) { A.UltimaPestana = (string)r.Tag; A.Guardar(); }
        if (TabEnciclopedia.IsChecked == true && Lista.ItemsSource is null) Filtrar();
        if (TabHoy.IsChecked == true) PintarHoy();
        if (TabCuenta.IsChecked == true) PintarCuenta();
        static Visibility Vis(RadioButton r) => r.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void IrEnciclopedia_Click(object s, RoutedEventArgs e) => TabEnciclopedia.IsChecked = true;
    private void IrObjetivos_Click(object s, RoutedEventArgs e) => TabObjetivos.IsChecked = true;
    private void IrHoy_Click(object s, RoutedEventArgs e) => TabHoy.IsChecked = true;
    private void IrCuenta_Click(object s, RoutedEventArgs e) => TabCuenta.IsChecked = true;

    private void Clave_Click(object s, RoutedEventArgs e)
    {
        new VentanaClave { Owner = this }.ShowDialog();
        _ = Estado.Actualizar();
    }

    private async void Actualizar_Click(object s, RoutedEventArgs e) => await Estado.Actualizar();

    private void CerrarAsistente_Click(object s, RoutedEventArgs e)
    {
        A.AsistenteVisto = true; A.Guardar();
        Asistente.Visibility = Visibility.Collapsed;
    }

    // ---------------- catálogo ----------------

    private void PintarCatalogo()
    {
        var cat = Estado.Catalogo;
        bool hay = cat is not null;
        CatTitulo.Text = hay ? $"Enciclopedia lista: {cat!.Objetos.Count:N0} objetos" : "La enciclopedia todavía no está en este equipo";
        CatSub.Text = hay ? $"{cat!.Recetas.Count:N0} recetas y {cat.Logros.Count:N0} logros y colecciones · descargada el {cat.Fecha:dd/MM/yyyy}"
                          : "Se descarga una vez de la API oficial: todos los objetos, recetas, logros y colecciones del juego (unos 3 minutos).";
        BotonDescargar.Content = hay ? "⟳  Actualizar" : "⬇  Descargar enciclopedia";
        AjCatalogo.Text = CatSub.Text + (hay ? " · se actualiza sola cada 7 días" : "");
        AsisPaso1.Text = Estado.Cuenta is null ? "1 · Conecta tu cuenta" : $"1 · Cuenta conectada: {Estado.Cuenta.Cuenta} ✓";
        AsisPaso2.Text = hay ? "2 · Enciclopedia descargada ✓" : "2 · Descarga la enciclopedia";
    }

    private async void Descargar_Click(object s, RoutedEventArgs e)
    {
        BotonDescargar.IsEnabled = AsisDescargar.IsEnabled = false;
        CatBarra.Visibility = AsisBarra.Visibility = Visibility.Visible;
        if (Asistente.Visibility != Visibility.Visible) TabInicio.IsChecked = true;
        try
        {
            var prog = new Progress<(string fase, double avance)>(p =>
            {
                CatTitulo.Text = $"Descargando: {p.fase}…";
                CatBarra.Value = AsisBarra.Value = p.avance;
                PieEstado.Text = $"{p.fase} {p.avance:P0}";
            });
            Estado.Catalogo = await Task.Run(() => Catalogo.Descargar(prog));
            Lista.ItemsSource = null;
            PieEstado.Text = "Enciclopedia descargada";
            Estado.Avisar();
        }
        catch (Exception ex) { CatTitulo.Text = "No se pudo descargar: " + ex.Message; Registro.Escribir("Descarga: " + ex); }
        finally { BotonDescargar.IsEnabled = AsisDescargar.IsEnabled = true; CatBarra.Visibility = AsisBarra.Visibility = Visibility.Collapsed; }
    }

    private void Registro_Click(object s, RoutedEventArgs e)
    {
        if (!File.Exists(Registro.Ruta)) File.WriteAllText(Registro.Ruta, "");
        Abrir(Registro.Ruta);
    }

    // ---------------- inicio ----------------

    private void PintarInicio()
    {
        var id = A.ObjetivoActivo;
        var ruta = id is int i ? Estado.Ruta(i) : null;
        if (ruta is null)
        {
            InicioTitulo.Text = "Aún no sigues ningún objeto";
            InicioBarra.Value = 0; InicioSiguiente.Text = ""; InicioIcono.Source = null;
        }
        else
        {
            var pasos = GeneradorRuta.Pasos(ruta);
            InicioTitulo.Text = ruta.Nombre + (ruta.Necesitas > 1 ? $" ×{ruta.Necesitas}" : "");
            InicioIcono.Source = Imagen(ruta.Icono);
            InicioBarra.Value = Estado.Avance(ruta);
            InicioSub.Text = ruta.Hecho ? "¡Conseguido! Elige tu siguiente objetivo." : $"Llevas {InicioBarra.Value:P0}. Quedan {pasos.Count} pasos; el panel del juego te dice el siguiente.";
            InicioSiguiente.Text = pasos.Count > 0 ? $"Siguiente: {pasos[0].Texto}" : "";
        }

        // Cifras rápidas
        InicioCifras.Children.Clear();
        var c = Estado.Cuenta;
        var (diario, semanal) = Estado.Reinicios();
        InicioCifras.Children.Add(Cifra("ORO", c is null ? "—" : GeneradorRuta.Moneda(c.Oro), c is null ? "Conecta la API key" : "en la cartera", "#E0B04B"));
        InicioCifras.Children.Add(Cifra("BÓVEDA DIARIA", c?.BovedaDiaria is { } b ? $"{b.MetaActual} / {b.MetaTotal}" : "—", c?.BovedaDiaria is { } b2 ? (b2.MetaReclamada ? "premio reclamado" : "tareas hechas") : "", "#8BE04E"));
        InicioCifras.Children.Add(Cifra("REINICIO DIARIO", Estado.Duracion(diario), $"semanal en {Estado.Duracion(semanal)}", "#62A4DA"));
        InicioCifras.Children.Add(Cifra("OBJETIVOS", A.Objetivos.Count.ToString(), "objetos que sigues", "#B57BFF"));

        // Accesos: recientes y favoritos
        InicioAccesos.Children.Clear();
        var cat = Estado.Catalogo;
        if (cat is not null)
        {
            foreach (var f in A.Favoritos.Select(cat.Buscar).OfType<Objeto>()) InicioAccesos.Children.Add(Acceso("★ " + f.Nombre, f.Id));
            foreach (var r in A.Recientes) InicioAccesos.Children.Add(AccesoTexto("🔍 " + r, r));
        }
        if (InicioAccesos.Children.Count == 0) InicioAccesos.Children.Add(new TextBlock { Text = "Aquí aparecerán tus búsquedas y favoritos.", Style = (Style)FindResource("TextoTenue") });
    }

    private Button Acceso(string texto, int id)
    {
        var b = new Button { Content = texto, Margin = new Thickness(0, 0, 8, 8) };
        b.Click += (_, _) => AbrirFicha(id);
        return b;
    }

    private Button AccesoTexto(string texto, string busqueda)
    {
        var b = new Button { Content = texto, Margin = new Thickness(0, 0, 8, 8) };
        b.Click += (_, _) => { TabEnciclopedia.IsChecked = true; Buscar.Text = busqueda; };
        return b;
    }

    // ---------------- enciclopedia ----------------

    private void BuscarArriba_Cambio(object s, TextChangedEventArgs e)
    {
        PistaBuscar.Visibility = BuscarArriba.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        if (BuscarArriba.Text.Length == 0) return;
        TabEnciclopedia.IsChecked = true;
        Buscar.Text = BuscarArriba.Text;
    }

    private void Buscar_Cambio(object s, TextChangedEventArgs e)
    {
        PistaBuscar2.Visibility = Buscar.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        _esperaBusqueda.Stop(); _esperaBusqueda.Start();
    }
    private void Filtro_Cambio(object s, SelectionChangedEventArgs e) { if (!_iniciando) Filtrar(); }
    private void Filtro_Click(object s, RoutedEventArgs e) => Filtrar();

    private void Filtrar()
    {
        var cat = Estado.Catalogo;
        if (cat is null) { Resultados.Text = "Primero descarga la enciclopedia en Inicio."; Lista.ItemsSource = Array.Empty<FilaVM>(); return; }

        var texto = Buscar.Text.Trim();
        var cmp = CultureInfo.InvariantCulture.CompareInfo;
        const CompareOptions op = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        string? tipo = FiltroTipo.SelectedIndex > 0 ? (string)FiltroTipo.SelectedItem : null;
        string? rareza = FiltroRareza.SelectedIndex > 0 ? Textos.Rarezas.First(r => r.Value.nombre == (string)FiltroRareza.SelectedItem).Key : null;
        var cuenta = Estado.Cuenta;
        bool fabricar = FiltroFabricar.IsChecked == true, tengo = FiltroTengo.IsChecked == true, favs = FiltroFavoritos.IsChecked == true;
        var favoritos = A.Favoritos.ToHashSet();

        bool PuedoFabricar(int id) => cuenta is not null && cat.RecetasDe.TryGetValue(id, out var rs)
            && rs.Any(r => !r.Forja && r.Disciplinas.Any(d => cuenta.MejorNivel(d) >= r.Nivel));

        var q = cat.Objetos.Where(o => o.Nombre.Length > 0
            && (texto.Length == 0 || cmp.IndexOf(o.Nombre, texto, op) >= 0)
            && (tipo is null || Textos.Tipo(o.Tipo) == tipo)
            && (rareza is null || o.Rareza == rareza)
            && (!favs || favoritos.Contains(o.Id))
            && (!tengo || cuenta?.Cantidad(o.Id) > 0)
            && (!fabricar || PuedoFabricar(o.Id)));
        q = texto.Length > 0
            ? q.OrderBy(o => cmp.IsPrefix(o.Nombre, texto, op) ? 0 : 1).ThenBy(o => o.Nombre.Length)
            : q.OrderByDescending(o => o.Rareza == "Legendary").ThenBy(o => o.Nombre);

        var lista = q.Take(400).Select(o => new FilaVM(o.Id, o.Nombre, o.Rareza, Textos.Tipo(o.Tipo), o.Nivel, o.Icono,
            (favoritos.Contains(o.Id) ? "★" : "") + (cuenta?.Cantidad(o.Id) is > 0 and var n ? $" ×{n}" : ""))).ToList();
        Lista.ItemsSource = lista;
        Resultados.Text = lista.Count >= 400 ? "Más de 400 resultados: escribe más para afinar" : $"{lista.Count} resultados";
    }

    private void Lista_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (Lista.SelectedItem is not FilaVM f) return;
        _ = MostrarFicha(f, true);
        if (Buscar.Text.Trim().Length >= 3)
        {
            A.Recientes.Remove(f.Nombre);
            A.Recientes.Insert(0, f.Nombre);
            if (A.Recientes.Count > 8) A.Recientes.RemoveAt(8);
            A.Guardar();
        }
    }

    /// <summary>Abre la ficha de un objeto por id (desde el árbol, Inicio o Cuenta).</summary>
    public void AbrirFicha(int id)
    {
        var o = Estado.Catalogo?.Buscar(id);
        if (o is null) return;
        TabEnciclopedia.IsChecked = true;
        _ = MostrarFicha(new FilaVM(o.Id, o.Nombre, o.Rareza, Textos.Tipo(o.Tipo), o.Nivel, o.Icono, ""), true);
    }

    private async Task MostrarFicha(FilaVM f, bool nueva)
    {
        _seleccion = f;
        FichaVacia.Visibility = Visibility.Collapsed;
        Ficha.Visibility = Visibility.Visible;
        FichaNombre.Text = f.Nombre;
        FichaNombre.Foreground = (Brush)new ColorRareza().Convert(f.Rareza, null!, null!, null!);
        FichaMarco.BorderBrush = FichaNombre.Foreground;
        FichaTipo.Text = $"{f.Tipo.ToUpperInvariant()} · {Textos.Rarezas.GetValueOrDefault(f.Rareza).nombre?.ToUpperInvariant()} · NIVEL {f.Nivel}";
        FichaIcono.Source = Imagen(f.Icono);

        _rutaFicha = Estado.Catalogo is null ? null : new GeneradorRuta(Estado.Catalogo, Estado.Cuenta).Generar(f.Id);
        Arbol.ItemsSource = _rutaFicha is null ? null : new[] { _rutaFicha };

        var cat = Estado.Catalogo!;
        var cuenta = Estado.Cuenta;
        FichaChips.Children.Clear();
        if (cat.RecetasDe.TryGetValue(f.Id, out var rs)) FichaChips.Children.Add(rs.Any(r => r.Forja) ? Chip.Crear("Forja Mística", "#B57BFF") : Chip.Crear("Se fabrica", "#62A4DA"));
        if (cat.LogrosQueDan.ContainsKey(f.Id)) FichaChips.Children.Add(Chip.Crear("Premio de colección", "#E0B04B"));
        FichaChips.Children.Add(cat.Buscar(f.Id) is { Ligado: true } ? Chip.Crear("Ligado a la cuenta", "#8F998F") : Chip.Crear("Comerciable", "#FFA405"));
        if (_rutaFicha?.SinDisciplina == true) FichaChips.Children.Add(Chip.Crear("Te falta nivel de artesanía", "#E0674B"));
        if (cuenta is null) FichaChips.Children.Add(Chip.Crear("Sin API key: no sé qué tienes", "#8F998F"));
        else if (_rutaFicha is not null) FichaChips.Children.Add(Chip.Crear(_rutaFicha.Hecho ? "Ya lo tienes" : $"Llevas {Estado.Avance(_rutaFicha):P0}", "#8BE04E"));

        FichaDonde.Text = cuenta is null ? "Conecta la API key para verlo."
            : cuenta.Ubicaciones.TryGetValue(f.Id, out var donde) ? string.Join("\n", donde.Select(d => $"{d.lugar}: {d.n:N0}")) : "No lo tienes.";
        BotonSeguir.Content = A.Objetivos.Contains(f.Id) ? "✔  Ya lo sigues" : "🎯  Seguir este objetivo";
        BotonFavorito.Content = A.Favoritos.Contains(f.Id) ? "★  Favorito" : "☆  Favorito";

        if (!nueva) return;
        FichaDescripcion.Text = ""; FichaPrecio.Text = "Consultando…"; FichaCoste.Text = "";
        var id = f.Id;
        var ruta = _rutaFicha;
        var desc = Catalogo.Descripcion(id);
        var precio = Catalogo.Precio(id);
        long coste = ruta is null ? 0 : await GeneradorRuta.PonerPrecios(ruta);
        var d = await desc;
        var p = await precio;
        if (_seleccion?.Id != id) return;
        FichaDescripcion.Text = d;
        FichaPrecio.Text = p is { } pr ? $"Venta más barata: {GeneradorRuta.Moneda(pr.venta)}\nMejor oferta de compra: {GeneradorRuta.Moneda(pr.compra)}" : "No se vende en el Bazar.";
        FichaCoste.Text = coste > 0 ? $"Comprar lo que te falta para fabricarlo: ~{GeneradorRuta.Moneda(coste)}" : "";
        Arbol.ItemsSource = null; Arbol.ItemsSource = new[] { ruta };
    }

    private void Arbol_DobleClic(object s, MouseButtonEventArgs e)
    {
        if (Arbol.SelectedItem is NodoRuta n && n.Id != 0 && n.Id != _seleccion?.Id) AbrirFicha(n.Id);
    }

    private void Seguir_Click(object s, RoutedEventArgs e)
    {
        if (_seleccion is null) return;
        if (!A.Objetivos.Contains(_seleccion.Id)) A.Objetivos.Add(_seleccion.Id);
        A.ObjetivoActivo = _seleccion.Id;
        A.Guardar();
        Estado.Avisar();
        TabObjetivos.IsChecked = true;
        ListaObjetivos.SelectedItem = ((List<ObjetivoVM>)ListaObjetivos.ItemsSource).FirstOrDefault(o => o.Id == _seleccion.Id);
    }

    private void Favorito_Click(object s, RoutedEventArgs e)
    {
        if (_seleccion is null) return;
        if (!A.Favoritos.Remove(_seleccion.Id)) A.Favoritos.Add(_seleccion.Id);
        A.Guardar();
        BotonFavorito.Content = A.Favoritos.Contains(_seleccion.Id) ? "★  Favorito" : "☆  Favorito";
        PintarInicio();
    }

    private static string CodigoChat(int id)
    {
        var b = BitConverter.GetBytes(id);
        return "[&" + Convert.ToBase64String(new byte[] { 2, 1, b[0], b[1], b[2], 0 }) + "]";
    }

    private void Wiki_Click(object s, RoutedEventArgs e)
    {
        if (_seleccion is not null) Abrir($"https://wiki.guildwars2.com/index.php?search={Uri.EscapeDataString(CodigoChat(_seleccion.Id))}");
    }

    private void Chat_Click(object s, RoutedEventArgs e)
    {
        if (_seleccion is null) return;
        Clipboard.SetText(CodigoChat(_seleccion.Id));
        PieEstado.Text = $"Código de chat copiado: {CodigoChat(_seleccion.Id)}";
    }

    // ---------------- objetivos ----------------

    private void PintarObjetivos()
    {
        var cat = Estado.Catalogo;
        var activo = A.ObjetivoActivo;
        var lista = new List<ObjetivoVM>();
        if (cat is not null)
            foreach (var id in A.Objetivos)
            {
                var ruta = Estado.Ruta(id)!;
                var pasos = GeneradorRuta.Pasos(ruta);
                lista.Add(new ObjetivoVM(id, ruta.Nombre + (ruta.Necesitas > 1 ? $" ×{ruta.Necesitas}" : ""), ruta.Icono, Estado.Avance(ruta),
                    ruta.Hecho ? "¡Conseguido!" : $"{pasos.Count} pasos pendientes", id == activo ? "📌 " : ""));
            }
        var antes = (ListaObjetivos.SelectedItem as ObjetivoVM)?.Id;
        ListaObjetivos.ItemsSource = lista;
        ObjVacio.Visibility = lista.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ListaObjetivos.SelectedItem = lista.FirstOrDefault(o => o.Id == antes) ?? lista.FirstOrDefault(o => o.Id == activo) ?? lista.FirstOrDefault();
    }

    private async void ListaObjetivos_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o) { DetalleObjetivo.Visibility = Visibility.Hidden; return; }
        DetalleObjetivo.Visibility = Visibility.Visible;
        var ruta = _rutaObjetivo = Estado.Ruta(o.Id)!;
        ObjTitulo.Text = ruta.Nombre;
        ObjCantidad.Text = A.Cantidad(o.Id).ToString();
        double av = Estado.Avance(ruta);
        int llenas = (int)Math.Round(av * 10);
        ObjPatitas.Text = string.Concat(Enumerable.Range(0, 10).Select(i => i < llenas ? "🐾 " : "·  "));
        PintarPasos();

        ObjCoste.Text = "Consultando el Bazar…";
        long total = await GeneradorRuta.PonerPrecios(ruta);
        if (_rutaObjetivo != ruta) return;
        var compra = GeneradorRuta.ListaCompra(ruta);
        ListaCompra.ItemsSource = compra.Select(c => new CompraVM(c.nodo.Icono, $"{c.faltan:N0} × {c.nodo.Nombre}",
            c.precio is int p ? GeneradorRuta.Moneda((long)p * c.faltan) : "—")).ToList();
        ObjCoste.Text = total > 0 ? $"Total en el Bazar: ~{GeneradorRuta.Moneda(total)}" + (Estado.Cuenta is { } cu ? $" · tienes {GeneradorRuta.Moneda(cu.Oro)}" : "") : "Nada que comprar en el Bazar.";
        PintarPasos();
    }

    private void PintarPasos()
    {
        if (_rutaObjetivo is null) return;
        var ruta = _rutaObjetivo;
        var pendientes = GeneradorRuta.Pasos(ruta);
        // Los pasos marcados a mano también se listan, para poder desmarcarlos.
        var manuales = GeneradorRuta.Recorrer(ruta).Where(n => n.Manual).Select(n => new PasoRuta(n, n.Nombre, "Marcado a mano como hecho"));
        _pasosObjetivo = pendientes.Concat(manuales).ToList();
        ObjResumen.Text = ruta.Hecho ? "¡Ya lo tienes!" : $"{pendientes.Count} pasos pendientes · llevas {Estado.Avance(ruta):P0}"
            + (Estado.Cuenta is null ? " · conecta la API key para descontar lo que ya tienes" : "");

        IEnumerable<PasoRuta> filtro = _pasosObjetivo;
        if (PasosComprar.IsChecked == true) filtro = filtro.Where(p => p.Nodo.Fuente == Fuente.Bazar);
        else if (PasosFabricar.IsChecked == true) filtro = filtro.Where(p => p.Nodo.Fuente is Fuente.Receta or Fuente.Forja);
        else if (PasosColecciones.IsChecked == true) filtro = filtro.Where(p => p.Nodo.Fuente is Fuente.Coleccion or Fuente.Nota || p.Nodo.Objeto is null);
        var rojo = Textos.Pincel("#E0674B"); var tenue = (Brush)FindResource("Tenue");
        ListaPasos.ItemsSource = filtro.Select((p, i) => new PasoVM($"{i + 1}.", p.Nodo.Icono, p.Texto, p.Nota, p.Nodo.Manual,
            p.Nodo.SinDisciplina ? rojo : tenue, p.Nodo)).ToList();
    }

    private void FiltroPasos_Cambio(object s, RoutedEventArgs e) { if (!_iniciando) PintarPasos(); }

    private void PasoManual_Click(object s, RoutedEventArgs e)
    {
        if (s is not CheckBox { Tag: PasoVM p } c || ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        Estado.MarcarManual(o.Id, p.Nodo, c.IsChecked == true);
    }

    private void Cantidad_Tecla(object s, KeyEventArgs e) { if (e.Key == Key.Enter) Cantidad_Cambio(s, e); }

    private void Cantidad_Cambio(object s, RoutedEventArgs e)
    {
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o || !int.TryParse(ObjCantidad.Text, out var n)) return;
        n = Math.Clamp(n, 1, 100_000);
        if (A.Cantidad(o.Id) == n) return;
        A.Cantidades[o.Id] = n;
        A.Guardar();
        Estado.Avisar();
    }

    private void CopiarCompra_Click(object s, RoutedEventArgs e)
    {
        if (_rutaObjetivo is null) return;
        var lineas = GeneradorRuta.ListaCompra(_rutaObjetivo).Select(c => $"{c.faltan} × {c.nodo.Nombre}" + (c.precio is int p ? $"  ({GeneradorRuta.Moneda((long)p * c.faltan)})" : ""));
        Clipboard.SetText($"Alfa Wars · lista de compras para {_rutaObjetivo.Nombre}\n" + string.Join("\n", lineas));
        PieEstado.Text = "Lista de compras copiada al portapapeles";
    }

    private void Activar_Click(object s, RoutedEventArgs e)
    {
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        A.ObjetivoActivo = o.Id;
        A.Guardar();
        Estado.Avisar();
    }

    private void Quitar_Click(object s, RoutedEventArgs e)
    {
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        A.Objetivos.Remove(o.Id);
        if (A.ObjetivoActivo == o.Id) A.ObjetivoActivo = A.Objetivos.Count > 0 ? A.Objetivos[0] : null;
        A.Guardar();
        Estado.Avisar();
    }

    // ---------------- hoy ----------------

    private static readonly (string id, string nombre)[] ArtesaniaDiaria =
    {
        ("charged_quartz_crystal", "Cristal de cuarzo cargado"), ("glob_of_elder_spirit_residue", "Pegote de residuo de espíritu anciano"),
        ("lump_of_mithrillium", "Trozo de mitrilio"), ("spool_of_silk_weaving_thread", "Carrete de hilo de seda para tejer"),
        ("spool_of_thick_elonian_cord", "Carrete de cordel elonio grueso"),
    };

    private void PintarHoy()
    {
        var p = HoyContenido;
        p.Children.Clear();
        var c = Estado.Cuenta;
        var (diario, semanal) = Estado.Reinicios();

        var reinicios = new UniformGrid { Columns = 4 };
        reinicios.Children.Add(Cifra("REINICIO DIARIO", Estado.Duracion(diario), "00:00 UTC", "#8BE04E"));
        reinicios.Children.Add(Cifra("REINICIO SEMANAL", Estado.Duracion(semanal), "lunes 07:30 UTC", "#62A4DA"));
        reinicios.Children.Add(Cifra("JEFES DEL MUNDO", c is null ? "—" : c.JefesHoy.Length.ToString(), "hechos hoy", "#E0B04B"));
        reinicios.Children.Add(Cifra("COFRES DE MAPA", c is null ? "—" : c.CofresMapaHoy.Length.ToString(), "hechos hoy", "#B57BFF"));
        p.Children.Add(reinicios);

        if (c is null) { p.Children.Add(Aviso("Conecta tu API key (Ajustes) para ver la Bóveda del Brujo y lo que ya hiciste hoy.")); }
        else
        {
            var dos = new UniformGrid { Columns = 2 };
            dos.Children.Add(TarjetaBoveda("BÓVEDA DEL BRUJO · DIARIA", c.BovedaDiaria));
            dos.Children.Add(TarjetaBoveda("BÓVEDA DEL BRUJO · SEMANAL", c.BovedaSemanal));
            p.Children.Add(dos);

            var hecho = new UniformGrid { Columns = 2 };
            var art = new StackPanel();
            foreach (var (id, nombre) in ArtesaniaDiaria)
                art.Children.Add(Linea((c.ArtesaniaHoy.Any(x => x.Equals(id.Replace('_', ' '), StringComparison.OrdinalIgnoreCase)) ? "✔ " : "○ ") + nombre));
            hecho.Children.Add(Tarjeta("ARTESANÍA DIARIA", art));
            var resto = new StackPanel();
            resto.Children.Add(Linea($"Jefes del mundo hoy: {(c.JefesHoy.Length == 0 ? "ninguno" : string.Join(", ", c.JefesHoy))}"));
            resto.Children.Add(Linea($"Mazmorras hoy: {(c.MazmorrasHoy.Length == 0 ? "ninguna" : string.Join(", ", c.MazmorrasHoy))}"));
            resto.Children.Add(Linea($"Incursiones esta semana: {(c.IncursionesSemana.Length == 0 ? "ninguna" : c.IncursionesSemana.Length + " encuentros")}"));
            resto.Children.Add(Linea($"Cofres de mapa hoy: {(c.CofresMapaHoy.Length == 0 ? "ninguno" : string.Join(", ", c.CofresMapaHoy))}"));
            hecho.Children.Add(Tarjeta("HECHO HOY", resto));
            p.Children.Add(hecho);
        }

        // Pendientes propios
        var lista = new StackPanel();
        foreach (var t in A.Pendientes.ToList())
        {
            var fila = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var borrar = new Button { Content = "✕", Padding = new Thickness(6, 0, 6, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
            borrar.Click += (_, _) => { A.Pendientes.Remove(t); A.Guardar(); PintarHoy(); };
            DockPanel.SetDock(borrar, Dock.Right);
            var chk = new CheckBox { Content = t.Texto, IsChecked = t.Hecho };
            chk.Click += (_, _) => { t.Hecho = chk.IsChecked == true; A.Guardar(); };
            fila.Children.Add(borrar); fila.Children.Add(chk);
            lista.Children.Add(fila);
        }
        var nueva = new TextBox { Margin = new Thickness(0, 4, 8, 0) };
        var anadir = new Button { Content = "Añadir", Margin = new Thickness(0, 4, 0, 0) };
        void Anadir() { if (nueva.Text.Trim().Length > 0) { A.Pendientes.Add(new Progreso.Pendiente { Texto = nueva.Text.Trim() }); A.Guardar(); PintarHoy(); } }
        anadir.Click += (_, _) => Anadir();
        nueva.KeyDown += (_, e) => { if (e.Key == Key.Enter) Anadir(); };
        var filaNueva = new DockPanel();
        DockPanel.SetDock(anadir, Dock.Right);
        filaNueva.Children.Add(anadir); filaNueva.Children.Add(nueva);
        lista.Children.Add(filaNueva);
        var limpiar = new Button { Content = "Quitar los hechos", Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        limpiar.Click += (_, _) => { A.Pendientes.RemoveAll(x => x.Hecho); A.Guardar(); PintarHoy(); };
        lista.Children.Add(limpiar);
        p.Children.Add(Tarjeta("MIS PENDIENTES", lista));
    }

    private Border TarjetaBoveda(string titulo, Boveda? b)
    {
        var s = new StackPanel();
        if (b is null) { s.Children.Add(Linea("Sin datos")); return Tarjeta(titulo, s); }
        s.Children.Add(new TextBlock { Text = $"{b.MetaActual} de {b.MetaTotal} tareas" + (b.MetaReclamada ? " · premio reclamado ✔" : ""), FontSize = 14, FontWeight = FontWeights.SemiBold });
        s.Children.Add(new ProgressBar { Maximum = b.MetaTotal, Value = b.MetaActual, Margin = new Thickness(0, 6, 0, 10) });
        foreach (var t in b.Tareas)
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            var der = new TextBlock { Text = t.Reclamada ? "✔" : $"{t.Actual}/{t.Total}", Foreground = (Brush)FindResource(t.Reclamada || t.Actual >= t.Total ? "Acento" : "Tenue"), Margin = new Thickness(8, 0, 0, 0) };
            DockPanel.SetDock(der, Dock.Right);
            f.Children.Add(der);
            var izq = new StackPanel();
            izq.Children.Add(new TextBlock { Text = t.Titulo, TextWrapping = TextWrapping.Wrap });
            izq.Children.Add(new TextBlock { Text = $"{t.Pista} · {t.Aclamacion} de aclamación astral", FontSize = 11, Foreground = (Brush)FindResource("Tenue") });
            izq.Children.Add(new ProgressBar { Maximum = Math.Max(1, t.Total), Value = t.Actual, Height = 3, Margin = new Thickness(0, 3, 0, 0) });
            f.Children.Add(izq);
            s.Children.Add(f);
        }
        return Tarjeta(titulo, s);
    }

    // ---------------- cuenta ----------------

    private TextBox? _buscarDonde;
    private StackPanel? _resultadosDonde;

    private void PintarCuenta()
    {
        var p = CuentaContenido;
        var textoDonde = _buscarDonde?.Text ?? "";
        p.Children.Clear();
        var c = Estado.Cuenta;
        if (c is null) { p.Children.Add(Aviso("Conecta tu API key en Ajustes para ver tu cuenta.")); return; }

        var cifras = new UniformGrid { Columns = 5 };
        cifras.Children.Add(Cifra("CUENTA", c.Cuenta, c.Creada == default ? "" : $"desde {c.Creada:dd/MM/yyyy}", "#8BE04E"));
        cifras.Children.Add(Cifra("HORAS DE JUEGO", c.HorasJugadas.ToString("N0"), $"{c.Personajes.Count} personajes", "#62A4DA"));
        cifras.Children.Add(Cifra("FRACTALES", c.NivelFractales.ToString(), "nivel de dominio", "#B57BFF"));
        cifras.Children.Add(Cifra("MUNDO CONTRA MUNDO", c.RangoWvw.ToString("N0"), "rango", "#E0674B"));
        cifras.Children.Add(Cifra("LEGENDARIAS", c.Legendarias.ToString(), "en la armería legendaria", "#E0B04B"));
        p.Children.Add(cifras);

        var exp = new WrapPanel();
        foreach (var x in c.Expansiones.Where(x => x != "PlayForFree")) exp.Children.Add(Chip.Crear(Textos.Expansiones.GetValueOrDefault(x, x), "#8BE04E"));
        p.Children.Add(Tarjeta("EXPANSIONES", exp));

        var cartera = new WrapPanel();
        p.Children.Add(Tarjeta("CARTERA", cartera));
        _ = PintarCartera(cartera, c);

        var pjs = new UniformGrid { Columns = 4 };
        foreach (var pj in c.Personajes.OrderByDescending(x => x.Horas))
        {
            var col = Textos.ColorProfesion(pj.Profesion);
            var s = new StackPanel();
            s.Children.Add(new TextBlock { Text = pj.Nombre, FontSize = 15, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            s.Children.Add(new TextBlock { Text = $"{Textos.Profesion(pj.Profesion)} · {Textos.Razas.GetValueOrDefault(pj.Raza, pj.Raza)} · nivel {pj.Nivel}", Foreground = Textos.Pincel(col), FontSize = 12, TextWrapping = TextWrapping.Wrap });
            s.Children.Add(new TextBlock { Text = $"{pj.Horas:N0} h jugadas", Foreground = (Brush)FindResource("Tenue"), FontSize = 11, Margin = new Thickness(0, 2, 0, 6) });
            foreach (var d in pj.Disciplinas.OrderByDescending(d => d.Nivel))
                s.Children.Add(new TextBlock { Text = $"{(d.Activa ? "⚒" : "·")} {Textos.Disciplinas.GetValueOrDefault(d.Nombre, d.Nombre)} {d.Nivel}", FontSize = 11, Foreground = (Brush)FindResource(d.Activa ? "Texto" : "Tenue") });
            pjs.Children.Add(new Border { Style = (Style)FindResource("TarjetaAlfa"), BorderBrush = Textos.Pincel(col), BorderThickness = new Thickness(0, 3, 0, 0), Child = s });
        }
        p.Children.Add(Titulo("PERSONAJES"));
        p.Children.Add(pjs);

        var dos = new UniformGrid { Columns = 2 };
        var mae = new StackPanel();
        foreach (var m in c.Maestrias)
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var der = new TextBlock { Text = $"{m.Gastados} / {m.Ganados}", Foreground = (Brush)FindResource("Tenue") };
            DockPanel.SetDock(der, Dock.Right);
            f.Children.Add(der);
            f.Children.Add(new TextBlock { Text = Textos.Regiones.GetValueOrDefault(m.Region, m.Region) + (m.Ganados > m.Gastados ? $"  · {m.Ganados - m.Gastados} sin gastar" : "") });
            mae.Children.Add(f);
        }
        dos.Children.Add(Tarjeta("PUNTOS DE MAESTRÍA (GASTADOS / GANADOS)", mae));

        var baz = new StackPanel();
        baz.Children.Add(Linea($"Oro por recoger: {GeneradorRuta.Moneda(c.BazarOroPorRecoger)}"));
        baz.Children.Add(Linea($"Objetos por recoger: {c.BazarObjetosPorRecoger}"));
        baz.Children.Add(Linea($"Órdenes de compra activas: {c.BazarCompras}"));
        baz.Children.Add(Linea($"Objetos a la venta: {c.BazarVentas}"));
        var valor = new TextBlock { Foreground = (Brush)FindResource("Oro"), Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap };
        var calc = new Button { Content = "◉ Calcular el valor de tus objetos", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
        calc.Click += async (_, _) =>
        {
            calc.IsEnabled = false; valor.Text = "Consultando precios…";
            var precios = await Catalogo.Precios(c.Objetos.Keys);
            long total = c.Objetos.Sum(o => precios.TryGetValue(o.Key, out var pr) ? (long)pr * o.Value : 0);
            valor.Text = $"Todo lo que tienes y se puede vender vale ~{GeneradorRuta.Moneda(total)} (al precio de venta más barato, sin comisión).";
            calc.IsEnabled = true;
        };
        baz.Children.Add(calc); baz.Children.Add(valor);
        dos.Children.Add(Tarjeta("BAZAR", baz));
        p.Children.Add(dos);

        var donde = new StackPanel();
        _buscarDonde = new TextBox { Text = textoDonde };
        _resultadosDonde = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        _buscarDonde.TextChanged += (_, _) => BuscarDonde();
        donde.Children.Add(new TextBlock { Text = "Escribe el nombre de un objeto y te digo en qué personaje, banco o almacén está.", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 6) });
        donde.Children.Add(_buscarDonde);
        donde.Children.Add(_resultadosDonde);
        p.Children.Add(Tarjeta("¿DÓNDE LO TENGO?", donde));
        BuscarDonde();
    }

    private async Task PintarCartera(WrapPanel w, DatosCuenta c)
    {
        Dictionary<int, Moneda> monedas;
        try { monedas = await ClienteGw2.Monedas(); } catch { monedas = new(); }
        foreach (var (id, valor) in c.Cartera.OrderBy(x => monedas.TryGetValue(x.id, out var m) ? m.Orden : 999))
        {
            if (valor == 0) continue;
            var m = monedas.GetValueOrDefault(id);
            var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 18, 8), ToolTip = m?.Nombre };
            s.Children.Add(new Image { Source = Imagen(m?.Icono ?? ""), Width = 20, Height = 20, Margin = new Thickness(0, 0, 6, 0) });
            s.Children.Add(new TextBlock { Text = id == 1 ? GeneradorRuta.Moneda(valor) : valor.ToString("N0"), VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold });
            s.Children.Add(new TextBlock { Text = " " + (m?.Nombre ?? $"moneda {id}"), VerticalAlignment = VerticalAlignment.Center, Foreground = (Brush)FindResource("Tenue"), FontSize = 11 });
            w.Children.Add(s);
        }
    }

    private void BuscarDonde()
    {
        if (_resultadosDonde is null || _buscarDonde is null) return;
        _resultadosDonde.Children.Clear();
        var c = Estado.Cuenta; var cat = Estado.Catalogo;
        var t = _buscarDonde.Text.Trim();
        if (c is null || cat is null || t.Length < 2) return;
        var cmp = CultureInfo.InvariantCulture.CompareInfo;
        var encontrados = c.Ubicaciones
            .Select(u => (id: u.Key, lugares: u.Value, o: cat.Buscar(u.Key)))
            .Where(x => x.o is not null && cmp.IndexOf(x.o.Nombre, t, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
            .Take(25);
        foreach (var (id, lugares, o) in encontrados)
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 6), Cursor = Cursors.Hand, Background = Brushes.Transparent };
            f.MouseLeftButtonUp += (_, _) => AbrirFicha(id);
            var img = new Image { Source = Imagen(o!.Icono), Width = 24, Height = 24, Margin = new Thickness(0, 0, 8, 0) };
            DockPanel.SetDock(img, Dock.Left);
            f.Children.Add(img);
            f.Children.Add(new TextBlock { Text = $"{o.Nombre}  —  " + string.Join(" · ", lugares.Select(l => $"{l.lugar} ×{l.n:N0}")), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
            _resultadosDonde.Children.Add(f);
        }
        if (_resultadosDonde.Children.Count == 0) _resultadosDonde.Children.Add(Linea("No tienes nada con ese nombre."));
    }

    // ---------------- piezas visuales ----------------

    private Border Cifra(string etiqueta, string valor, string sub, string color)
    {
        var s = new StackPanel();
        s.Children.Add(new TextBlock { Text = etiqueta, Style = (Style)FindResource("Etiqueta"), Foreground = Textos.Pincel(color) });
        s.Children.Add(new TextBlock { Text = valor, Style = (Style)FindResource("Cifra"), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 4, 0, 0) });
        s.Children.Add(new TextBlock { Text = sub, Style = (Style)FindResource("TextoTenue") });
        return new Border { Style = (Style)FindResource("TarjetaAlfa"), BorderBrush = Textos.Pincel(color), BorderThickness = new Thickness(0, 2, 0, 0), Child = s };
    }

    private Border Tarjeta(string titulo, UIElement contenido)
    {
        var s = new StackPanel();
        s.Children.Add(new TextBlock { Text = titulo, Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 10) });
        s.Children.Add(contenido);
        return new Border { Style = (Style)FindResource("TarjetaAlfa"), Child = s };
    }

    private TextBlock Titulo(string t) => new() { Text = t, Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 8, 0, 8) };
    private static TextBlock Linea(string t) => new() { Text = t, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 5) };
    private Border Aviso(string t) => new()
    {
        Style = (Style)FindResource("TarjetaAlfa"), BorderBrush = (Brush)FindResource("Oro"), BorderThickness = new Thickness(3, 0, 0, 0),
        Child = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap },
    };

    // ---------------- guías y ajustes ----------------

    private void UsarGuia_Click(object s, RoutedEventArgs e)
    {
        if (ListaGuias.SelectedItem is Guia g) { Estado.ElegirGuia(g); PieEstado.Text = $"Guía «{g.Titulo}» en el panel"; }
    }

    private void Opacidad_Cambio(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_iniciando) return;
        A.Opacidad = e.NewValue; A.Guardar(); Estado.Avisar();
    }

    private void OcultarMapa_Click(object s, RoutedEventArgs e) { A.OcultarConMapa = OcultarMapa.IsChecked == true; A.Guardar(); }
    private void Compacto_Click(object s, RoutedEventArgs e) { A.PanelCompacto = Compacto.IsChecked == true; A.Guardar(); Estado.Avisar(); }
    private void IniciarWindows_Click(object s, RoutedEventArgs e) => Arranque.Activo = ChkWindows.IsChecked == true;

    public static ImageSource? Imagen(string url)
    {
        if (string.IsNullOrEmpty(url)) return null;
        try { return new System.Windows.Media.Imaging.BitmapImage(new Uri(url)); } catch { return null; }
    }

    private static void Abrir(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}

/// <summary>Arranque con Windows (clave Run del usuario).</summary>
public static class Arranque
{
    private const string Clave = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool Activo
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(Clave); return k?.GetValue("AlfaWars") is not null; }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Clave);
            if (value) k.SetValue("AlfaWars", $"\"{Environment.ProcessPath}\"");
            else k.DeleteValue("AlfaWars", false);
        }
    }
}
