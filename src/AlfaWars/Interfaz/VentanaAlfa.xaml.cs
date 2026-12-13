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
using Calendario = AlfaWars.Eventos.Calendario;
using AlfaWars.Guias;
using AlfaWars.Objetivos;
using Microsoft.Win32;

namespace AlfaWars.Interfaz;

// ToString: es lo que lee el lector de pantalla en las listas (0.9.7; antes leía «FilaVM { Id = 19721, Nombre = … }»)
public sealed record FilaVM(int Id, string Nombre, string Rareza, string Tipo, int Nivel, string Icono, string Marca)
{
    public override string ToString() => $"{Nombre}, {Tipo}" + (Marca.Length > 0 ? $", {Marca}" : "");
}
public sealed record ObjetivoVM(int Id, string Nombre, string Icono, double Avance, string Resumen, string Activo, string Oro = "")
{
    public override string ToString() => $"{Nombre}, {Resumen}" + (Oro.Length > 0 ? $", {Oro}" : "");
}
public sealed record PasoVM(string Numero, string Icono, string Texto, string Nota, bool Hecho, Brush ColorNota, NodoRuta Nodo, string Cabecera = "")
{
    public Visibility VisCabecera => Cabecera.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    // 3.6: lo que se puede hacer con el paso: llevarte al vendedor, copiar el nombre para el Bazar o farmearlo
    public string Boton1 { get; init; } = "";
    public string Boton2 { get; init; } = "";
    public Visibility VisBoton1 => Boton1.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility VisBoton2 => Boton2.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public override string ToString() => $"Paso {Numero}: {Texto}" + (Nota.Length > 0 ? $", {Nota}" : "") + (Hecho ? ", hecho" : "");
}
public sealed record CompraVM(string Icono, string Texto, string Precio, string Unidad = "", NodoRuta? Nodo = null)
{
    public override string ToString() => $"{Texto}, {Precio}";
}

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
        AsisTitulo.Text = $"Bienvenido a Alfa Wars {Instalacion.Asistente.VersionCorta(typeof(App).Assembly.GetName().Version?.ToString(3) ?? "")}";   // 1.0
        _esperaBusqueda.Tick += (_, _) => { _esperaBusqueda.Stop(); Filtrar(); };
        A.TarjetasPlegadas = A.TarjetasPlegadas.Select(ClaveTarjeta).ToHashSet();   // 1.9: las claves guardadas por la 1.8, como las de ahora
        if (A.TarjetasPlegadas.Remove("PUNTOS DE MAESTRÍA")) A.TarjetasPlegadas.Add("MAESTRÍAS");   // 2.1: la tarjeta cambió de nombre
        TabEnciclopedia.Unchecked += (_, _) => { if (BuscarArriba.Text.Length == 0) return; _vaciandoArriba = true; BuscarArriba.Clear(); _vaciandoArriba = false; };   // 1.5
        _reloj.Tick += (_, _) => { PintarCabecera(); PintarPie(); if (PagInicio.Visibility == Visibility.Visible) PintarPlan(); if (PagHoy.Visibility == Visibility.Visible) { if (FirmaHoy() != _firmaHoy) PintarHoy(); else ActualizarCuentasAtrasHoy(); } if (PagEventos.Visibility == Visibility.Visible) _ = PintarEventos(); };
        _reloj.Start();
        _relojVivo.Tick += (_, _) => PintarVivo(); IsVisibleChanged += (_, e) => _relojVivo.IsEnabled = e.NewValue is true; Closed += (_, _) => _relojVivo.Stop();   // 3.3

        FiltroTipo.ItemsSource = new[] { "Todo tipo" }.Concat(Textos.Tipos.Values.Distinct().OrderBy(x => x)).ToList();
        FiltroRareza.ItemsSource = new[] { "Toda rareza" }.Concat(Textos.Rarezas.Select(r => r.Key == "Basic" ? r.Value.nombre + " (común)" : r.Value.nombre)).ToList();
        FiltroTipo.SelectedIndex = 0; FiltroRareza.SelectedIndex = 0;

        Opacidad.Value = A.Opacidad;
        OcultarMapa.IsChecked = A.OcultarConMapa;
        Compacto.IsChecked = A.PanelCompacto;
        PintarAjustesPanel();
        ChkWindows.IsChecked = AsisWindows.IsChecked = Arranque.Activo;
        ChkAtajosTodos.IsChecked = A.AtajosTodos;
        FiltrarAjustes();
        ChkCompartir.IsChecked = A.CompartirInventario;
        ChkSiguiente.IsChecked = A.PasarAlSiguiente;
        ModoDefecto.ItemsSource = new[] { "Lo más barato", "Fabricar todo", "Comprar todo" };
        ModoDefecto.SelectedIndex = (int)(Enum.TryParse<ModoRuta>(A.ModoPorDefecto, out var md) ? md : ModoRuta.Barato);
        ListaGuias.ItemsSource = CargadorGuias.CargarTodas(Guias.Rutas.GuiasIncluidas, Guias.Rutas.GuiasUsuario);

        // Recordar tamaño y posición
        Width = A.VentanaAncho; Height = A.VentanaAlto;
        if (!double.IsNaN(A.VentanaX) && A.VentanaX > SystemParameters.VirtualScreenLeft - 50 && A.VentanaX < SystemParameters.VirtualScreenWidth - 100)
        { WindowStartupLocation = WindowStartupLocation.Manual; Left = A.VentanaX; Top = A.VentanaY; }
        if (A.VentanaMaximizada) WindowState = WindowState.Maximized;
        StateChanged += (_, _) =>
        {
            bool max = WindowState == WindowState.Maximized;
            BorderThickness = max ? new Thickness(7) : new Thickness(0);
            // El botón dice lo que hará (antes decía «Maximizar» también con la ventana ya maximizada)
            BotonMaximizar.Content = max ? "❐" : "☐";
            BotonMaximizar.ToolTip = max ? "Restaurar" : "Maximizar";
        };
        Closing += (_, _) => { GuardarVentana(); if (_guardarLuego?.IsEnabled == true) { _guardarLuego.Stop(); A.Guardar(); } Panel.AlCerrarVentana(); };   // 0.9.14: el último deslizador también. 0.9.15: y se dice que sigue abierto

        // 0.9.14: si no se pueden guardar tus ajustes, se dice abajo (antes solo iba al registro)
        void MalGuardado(string m) => Dispatcher.BeginInvoke(() => PieEstado.Text = m);
        Progreso.AlGuardarMal += MalGuardado;
        Closed += (_, _) => Progreso.AlGuardarMal -= MalGuardado;   // 0.9.16: si no, cada ventana cerrada se quedaba en memoria
        Estado.Cambio += Refrescar;
        // La actualización semanal de la enciclopedia (que hace el panel en segundo plano) también se ve aquí, con su avance;
        // antes solo salía «Actualizando la enciclopedia…» un momento en el panel y luego nada
        void AvanceEnciclopedia(string fase, double avance) => Dispatcher.BeginInvoke(() =>
        {
            if (Estado.Catalogo is null) AvancePreparando(fase, avance);   // 3.4: con una enciclopedia puesta, se actualiza sin molestar
            CatBarra.Visibility = Visibility.Visible; CatBarra.Value = avance;
            if (Asistente.Visibility == Visibility.Visible) { AsisBarra.Visibility = Visibility.Visible; AsisBarra.Value = avance; }
            if (BotonDescargar.IsEnabled) { CatTitulo.Text = $"Actualizando la enciclopedia: {fase}… {avance:P0}"; PieEstado.Text = $"Enciclopedia: {fase} {avance:P0}"; }
        });
        void FinEnciclopedia() => Dispatcher.BeginInvoke(() => { FinPreparando(); if (BotonDescargar.IsEnabled) { CatBarra.Visibility = Visibility.Collapsed; PintarCatalogo(); } });
        Catalogo.Avance += AvanceEnciclopedia; Catalogo.Terminada += FinEnciclopedia;
        Closed += (_, _) => { Estado.Cambio -= Refrescar; _reloj.Stop(); Catalogo.Avance -= AvanceEnciclopedia; Catalogo.Terminada -= FinEnciclopedia; };
        // El índice del buscador (~20 MB) solo vive con la ventana a la vista: al ocultarla se suelta y el panel sigue ligero
        IsVisibleChanged += (_, e) => { if (e.NewValue is false) { _buscador = null; _buscadorDe = null; } };
        Escala.Value = A.EscalaTexto;
        PintarColores();
        AplicarEscala();
        PreviewKeyDown += Atajos;
        CrearGrupos();
        _iniciando = false;

        foreach (RadioButton r in Pestanas.Children) if ((string)r.Tag == A.UltimaPestana) r.IsChecked = true;
        PintarGrupos();
        ChkExplicaciones.IsChecked = Ayuda.Mostrar(A.Experiencia, A.Explicaciones);
        ChkOcultarCuenta.IsChecked = A.OcultarCuenta;
        // Las opciones de exploración de Ajustes solo se marcaban al abrir Guías: antes, en Ajustes salían las tres vacías
        ChkExplorarSolo.IsChecked = A.ExplorarAlEntrar;
        ChkOfrecer.IsChecked = !A.ExplorarAlEntrar && A.OfrecerExploracion;
        ExpNada.IsChecked = !A.ExplorarAlEntrar && !A.OfrecerExploracion;
        (A.Experiencia == Ayuda.Veterano ? AsisVeterano : AsisNovato).IsChecked = true;
        PintarAyuda();
        Asistente.Visibility = !A.AsistenteVisto && (Estado.Catalogo is null || Estado.Cuenta is null) ? Visibility.Visible : Visibility.Collapsed;
        if (Asistente.Visibility == Visibility.Visible) MostrarAsistente();
        Refrescar();
        // 3.1: sin la enciclopedia (o descargándose), primero los datos: no se deja usar nada más hasta tenerlos
        if (Estado.Catalogo is null) _ = PrepararDatos();
        // 3.2: ¿versión nueva? Un poco después de abrir, para no frenar el arranque (y como mucho cada 6 h)
        _ = Task.Delay(TimeSpan.FromSeconds(8)).ContinueWith(_ => Dispatcher.BeginInvoke(async () => await BuscarVersionNueva()));
        // 3.8: los datos corregidos, una vez al día (si no se puede, se queda con los que hay)
        _ = Task.Delay(TimeSpan.FromSeconds(20)).ContinueWith(_ => Dispatcher.BeginInvoke(async () => await MirarDatos()));
        // 0.9.7 · teclado: lo que antes solo se hacía con doble clic, también con Intro
        ListaGuias.KeyDown += (o, k) => { if (k.Key == Key.Enter) { UsarGuia_Click(o, k); k.Handled = true; } };
        Arbol.KeyDown += (o, k) => { if (k.Key == Key.Enter) { Arbol_DobleClic(o, null!); k.Handled = true; } };
        ListaPasos.KeyDown += (o, k) => { if (k.Key == Key.Enter) { Paso_DobleClic(o, null!); k.Handled = true; } };
        ListaPuntos.KeyDown += (o, k) => { if (k.Key == Key.Enter) { Punto_DobleClic(o, null!); k.Handled = true; } };
        PaletaLista.KeyDown += (o, k) => { if (k.Key == Key.Enter && PaletaLista.SelectedItem is Comando c) { Ejecutar(c); k.Handled = true; } };
        Anunciar.AlCambiar(PieEstado);
    }

    /// <summary>Ajustes del panel 2.0 (los mismos que su menú de clic derecho).</summary>
    private void PintarAjustesPanel()
    {
        PintarAjustesJuego();   // 3.1
        AjustesPanel2.Children.Clear();
        AjAvisos.Children.Clear();
        System.Windows.Controls.Panel? destino = null;   // 3.5: los avisos y sonidos valen sin el panel viejo: van a su sección
        void Opcion(string texto, Func<bool> leer, Action<bool> poner, string? ayuda = null)
        {
            var c = new CheckBox { Content = texto, IsChecked = leer(), Margin = new Thickness(0, 0, 0, 8), ToolTip = ayuda };
            c.Click += (_, _) => { poner(c.IsChecked == true); A.Guardar(); Estado.Avisar(); };
            (destino ?? AjustesPanel2).Children.Add(c);
        }
        Opcion("Ocultar el panel si Guild Wars 2 no está en primer plano", () => A.OcultarSinJuego, v => A.OcultarSinJuego = v, "Al cambiar a otra ventana (navegador, Discord…) el panel se esconde");
        Opcion("Ocultar el panel en combate", () => A.OcultarEnCombate, v => A.OcultarEnCombate = v);
        Opcion("Panel atravesable: los clics pasan al juego (Ctrl+Alt+T)", () => A.PanelAtravesable, v => A.PanelAtravesable = v);
        Opcion("Bloquear la posición del panel", () => A.PanelBloqueado, v => A.PanelBloqueado = v);
        Opcion("Mostrar personaje, API y oro", () => A.PanelVerEstado, v => A.PanelVerEstado = v);
        Opcion("Mostrar la meta activa", () => A.PanelVerObjetivo, v => A.PanelVerObjetivo = v);
        Opcion("Mostrar la guía y la flecha", () => A.PanelVerGuia, v => A.PanelVerGuia = v);
        Opcion("Mostrar los próximos eventos", () => A.PanelVerEventos, v => A.PanelVerEventos = v);
        Opcion("Mostrar la Bóveda del Brujo", () => A.PanelVerBoveda, v => A.PanelVerBoveda = v);
        Opcion("Mostrar «en este mapa» y los fractales del día", () => A.PanelVerMapa, v => A.PanelVerMapa = v);
        Opcion("Mostrar lo siguiente de tu plan de hoy", () => A.PanelVerPlan, v => A.PanelVerPlan = v);
        Opcion("Mostrar 3 de mis pendientes (se marcan desde el panel)", () => A.PanelVerPendientes, v => A.PanelVerPendientes = v);
        Opcion("Mostrar el tiempo de sesión y el oro ganado", () => A.PanelVerSesion, v => A.PanelVerSesion = v);
        destino = AjAvisos;
        Opcion("Escribir obs.txt para OBS o Discord (sesión, próximo evento y mapa)", () => A.ArchivoObs, v => { A.ArchivoObs = v; if (!v) Datos.Obs.Borrar(); },
            $"Se actualiza cada 5 s en {Datos.Obs.Ruta}. En OBS: fuente «Texto», «Leer desde archivo». Respeta el modo para retransmitir.");
        destino = null;
        Opcion("Eventos arriba del todo", () => A.EventosArriba, v => A.EventosArriba = v);
        Opcion("Más transparente si el ratón no está encima", () => A.PanelDesvanecer, v => A.PanelDesvanecer = v);
        destino = AjAvisos;
        Opcion("Sonidos de aviso", () => A.Sonidos, v => A.Sonidos = v);
        Opcion("Sonido en los avisos de eventos", () => A.SonidoEventos, v => A.SonidoEventos = v);
        Opcion("Notificación de Windows de tus eventos si el juego no está delante", () => A.NotificarWindows, v => A.NotificarWindows = v);
        Opcion("Icono en la bandeja del sistema (al volver a abrir Alfa Wars)", () => A.IconoBandeja, v => A.IconoBandeja = v,
            "Menú con abrir, eventos, oro y salir. Las notificaciones de Windows lo necesitan.");
        destino = null;
        void Deslizador(string texto, double min, double max, double paso, Func<double> leer, Action<double> poner, Func<double, string> formato)
        {
            var fila = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var valor = new TextBlock { Width = 60, TextAlignment = TextAlignment.Right, Text = formato(leer()) };
            DockPanel.SetDock(valor, Dock.Right);
            var s = new Slider { Minimum = min, Maximum = max, Value = leer(), TickFrequency = paso, IsSnapToTickEnabled = true, Margin = new Thickness(10, 0, 0, 0) };
            s.ValueChanged += (_, e) => { poner(e.NewValue); valor.Text = formato(e.NewValue); GuardarLuego(); Estado.AvisarPanel(); };
            fila.Children.Add(valor);
            var etiqueta = new TextBlock { Text = texto, Width = 130, Foreground = (Brush)FindResource("Tenue"), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(etiqueta, Dock.Left);
            fila.Children.Add(etiqueta);
            fila.Children.Add(s);
            AjustesPanel2.Children.Add(fila);
        }
        Deslizador("Tamaño del panel", 0.7, 1.6, 0.05, () => A.PanelEscala, v => A.PanelEscala = Math.Round(v, 2), v => $"{v:P0}");
        Deslizador("Ancho del panel", 260, 600, 10, () => A.PanelAncho, v => A.PanelAncho = Math.Round(v), v => $"{v:0} px");
        AjustesPanel2.Children.Add(new TextBlock { Text = "Perfiles, esquinas e historial de avisos: clic derecho en la cabecera del panel o en el icono de la bandeja.", Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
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
        if (TabMetas.IsChecked == true) PintarMetas();   // 3.1: con la cuenta o la enciclopedia recién llegadas
        PintarObjetivos();
        if (PagHoy.Visibility == Visibility.Visible && FirmaHoy() != _firmaHoy) PintarHoy();   // 1.9: solo si cambió (antes con cada aviso)
        // Cuenta se rehace solo si llegó otra lectura de la cuenta o cambió la enciclopedia (antes, en cada aviso: volvía a pedir
        // tu colección y a buscar en «¿dónde lo tengo?» varias veces por minuto)
        if (PagCuenta.Visibility == Visibility.Visible && !ReferenceEquals(_cuentaPintada, Estado.Cuenta) | !ReferenceEquals(_cuentaPintadaCat, Estado.Catalogo))
            PintarCuenta();
        // La ficha solo se rehace si cambió algo que sale en ella (tu cuenta, la enciclopedia, sus vendedores o los precios).
        // Antes se rehacía en cada aviso: con un legendario abierto, 400–500 ms cada vez, varias veces por minuto.
        if (_seleccion is not null && PagEnciclopedia.Visibility == Visibility.Visible)
        {
            if (FirmaFicha() != _firmaFicha) _ = MostrarFicha(_seleccion, false);
            else PintarBotonesFicha(_seleccion.Id);
        }
        _ = Estado.CompletarPrecios();
        _ = Estado.CompletarVendedores();
    }

    private void PintarCabecera()
    {
        // Al cambiar los textos puede dejar de caber (o volver a caber)
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () => { if (CabFila.IsLoaded) CabFila_Cambio(this, null!); });
        var c = Estado.Cuenta;
        CabCuenta.Text = c is null ? "Sin clave de API" : Textos.Cuenta(c.Cuenta);
        CabDetalle.Text = c is null ? "Ajustes → 🔑 Clave de API para ver tu progreso"
            : $"{Textos.N(c.Personajes.Count, "personaje", "personajes")} · {Textos.N(c.LogrosHechos.Count, "logro", "logros")} · {c.Cuando(DateTime.Now)}";
        CabOro.Text = c is null ? "" : c.SinCartera ? "◉ —" : "◉ " + GeneradorRuta.Moneda(c.Oro);
        CabReinicio.Text = $"Reinicio diario en {Estado.Duracion(Estado.Reinicios().diario)}";
    }

    private void PintarPie()
    {
        var verde = (Brush)FindResource("Acento"); var gris = (Brush)FindResource("Tenue");
        PieApi.Text = Estado.ErrorApi is string err ? $"● API: {err}" + (Estado.Cuenta is { } u ? $" · mostrando datos de las {u.Fecha:HH:mm}" : "")
            : Estado.Cuenta is null ? "● API sin conectar" : $"● API: {Textos.Cuenta(Estado.Cuenta.Cuenta)}" + (Estado.Cuenta.Guardada ? " · datos guardados, actualizando…" : "");
        PieApi.Foreground = Estado.ErrorApi is not null ? Textos.Pincel("#E0674B") : Estado.Cuenta is null ? gris : Estado.Cuenta.Guardada ? Textos.Pincel("#E0B04B") : verde;
        PieCatalogo.Text = Estado.Catalogo is null ? "● Sin enciclopedia" : $"● Enciclopedia: {Textos.N(Estado.Catalogo.Objetos.Count, "objeto", "objetos")}";
        PieCatalogo.Foreground = Estado.Catalogo is null ? gris : verde;
        var j = Estado.Jugador;
        PieJuego.Text = j is null ? "● Juego cerrado" : $"● En el juego: {Datos.Privacidad.Personaje(j.Personaje)}";
        PieJuego.Foreground = j is null ? gris : verde;
    }

    private void Tab_Cambio(object s, RoutedEventArgs e)
    {
        if (_iniciando || PagInicio is null) return;
        if (s is RadioButton { IsChecked: true, Tag: string pt }) Usos.Contar("pestaña: " + pt);   // 3.5: solo en tu PC
        PagInicio.Visibility = Vis(TabInicio);
        PagHoy.Visibility = Vis(TabHoy);
        PagMetas.Visibility = Vis(TabMetas);
        PagEventos.Visibility = Vis(TabEventos);
        PagCuenta.Visibility = Vis(TabCuenta);
        PagLogros.Visibility = Vis(TabLogros);
        PagPersonajes.Visibility = Vis(TabPersonajes);
        PagOro.Visibility = Vis(TabOro);
        PagEnciclopedia.Visibility = Vis(TabEnciclopedia);
        PagObjetivos.Visibility = Vis(TabObjetivos);
        PagGuias.Visibility = Vis(TabGuias);
        PagAjustes.Visibility = Vis(TabAjustes);
        if (s is RadioButton r) { A.UltimaPestana = (string)r.Tag; A.Guardar(); }
        if (TabEnciclopedia.IsChecked == true && Lista.ItemsSource is null) Filtrar();
        if (TabHoy.IsChecked == true) PintarHoy();
        if (TabMetas.IsChecked == true) PintarMetas();
        if (TabEventos.IsChecked == true) _ = PintarEventos();
        if (TabCuenta.IsChecked == true) PintarCuenta();
        if (TabObjetivos.IsChecked == true) _ = PintarSugerencias();
        if (TabGuias.IsChecked == true) _ = PintarMapas();
        if (TabLogros.IsChecked == true) PintarLogros();
        if (TabPersonajes.IsChecked == true) _ = PintarPersonajes();
        if (TabAjustes.IsChecked == true) PintarDiagnostico();
        if (TabOro.IsChecked == true) _ = PintarOro();
        PintarGrupos();
        PintarAyuda();
        static Visibility Vis(RadioButton r) => r.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void InicioElegir_Click(object s, RoutedEventArgs e) => IrA(Destino.Enciclopedia);   // sin enciclopedia, la descarga
    private void IrObjetivos_Click(object s, RoutedEventArgs e) => TabObjetivos.IsChecked = true;

    private void Clave_Click(object s, RoutedEventArgs e)
    {
        new VentanaClave { Owner = this }.ShowDialog();
        _ = Estado.Actualizar();
    }

    private async void Actualizar_Click(object s, RoutedEventArgs e)
    {
        if (s is Button b) b.IsEnabled = false;
        try { Comercio.Bazar.OlvidarCuenta(); await ActualizarConAviso(); }
        finally { if (s is Button b2) b2.IsEnabled = true; }
    }

    /// <summary>Relee tu cuenta y dice cómo fue (antes F5 dejaba «Actualizando…» para siempre y el botón no decía nada).</summary>
    private async Task ActualizarConAviso()
    {
        PieEstado.Text = "Actualizando tu cuenta…";
        try { await Estado.Actualizar(); }
        catch (Exception ex) { Registro.Escribir("Actualizar: " + ex.Message); }
        PieEstado.Text = Estado.ErrorApi is { } err ? "⚠ No se pudo actualizar: " + err : $"✔ Cuenta actualizada a las {DateTime.Now:HH:mm}";
    }

    /// <summary>El foco entra en el asistente y lo de detrás no se puede alcanzar con Tab (0.9.7).</summary>
    private List<string>? _juegasAlAbrir;

    private void MostrarAsistente()
    {
        // 2.0: «¿Qué juegas?»: una casilla por modo, con lo que marcaste la otra vez (todas, la primera)
        AsisJuegas.Children.Clear();
        // Quien viene de una versión anterior: lo que juega, según lo que tiene plegado (no se le despliega nada por abrir y cerrar)
        _juegasAlAbrir = A.Juegas ?? Datos.QueJuegas.Deducir(A.TarjetasPlegadas);
        foreach (var m in Datos.QueJuegas.Modos)
            AsisJuegas.Children.Add(new CheckBox { Content = m.Texto, Tag = m.Clave, IsChecked = _juegasAlAbrir.Contains(m.Clave), Foreground = (Brush)FindResource("Texto"), Margin = new Thickness(0, 4, 0, 0) });
        Contenido.IsEnabled = Pestanas.IsEnabled = Grupos.IsEnabled = false;
        Dispatcher.BeginInvoke(() => (Estado.Cuenta is null ? AsisClave : AsisEmpezar).Focus(), System.Windows.Threading.DispatcherPriority.Input);
        // 3.5: la enciclopedia ya no es una pregunta: se descarga sola mientras contestas
        if (Estado.Catalogo is null && !Catalogo.HayCache && AsisDescargar.IsEnabled) Descargar_Click(this, new RoutedEventArgs());
    }

    private void CerrarAsistente_Click(object s, RoutedEventArgs e)
    {
        A.AsistenteVisto = true;
        // Lo que elegiste en el paso 3 (al volver a abrir el asistente desde Ctrl+K también se puede cambiar)
        var antes = Ayuda.Mostrar(A.Experiencia, A.Explicaciones);
        var elegida = AsisVeterano.IsChecked == true ? Ayuda.Veterano : Ayuda.Novato;
        // Solo si cambias de experiencia: si no, lo que elegiste en Ajustes (explicaciones sí o no) se respeta
        if (elegida != A.Experiencia)
        {
            A.Experiencia = elegida;
            A.Explicaciones = null;
            if (!antes && Ayuda.Mostrar(A.Experiencia, null)) A.AyudaVista.Clear();
        }
        // 2.0: lo que no juegas, plegado en Hoy
        var juegas = AsisJuegas.Children.OfType<CheckBox>().Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList();
        if (AsisJuegas.Children.Count > 0)
        {
            Datos.QueJuegas.Aplicar(A.TarjetasPlegadas, _juegasAlAbrir ?? juegas, juegas);   // solo los modos que cambiaste
            A.Juegas = juegas;
            if (PagHoy.Visibility == Visibility.Visible) PintarHoy();
        }
        A.Guardar();
        Asistente.Visibility = Visibility.Collapsed;
        Contenido.IsEnabled = Pestanas.IsEnabled = Grupos.IsEnabled = true;
        PintarAyuda();
        ChkExplicaciones.IsChecked = Ayuda.Mostrar(A.Experiencia, A.Explicaciones);
        // 3.5: y de primeras, lo útil: «¿Qué hago ahora?» abierto
        if (s is Button) { Pestana("Inicio").IsChecked = true; if (!_ahoraAbierto) AbrirAhora(); }
    }

    // ---------------- explicaciones de cada pestaña (para quien empieza) ----------------

    private string PestanaActual => Pestanas.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true)?.Tag as string ?? "Inicio";

    private string ClaveAyuda => Ayuda.Clave(PestanaActual, _seccionOro, A.AyudaVista);

    private void PintarAyuda()
    {
        if (BarraAyuda is null) return;
        var texto = Ayuda.De(ClaveAyuda, A.Experiencia, A.Explicaciones, A.AyudaVista);
        AyudaTexto.Text = texto ?? "";
        BarraAyuda.Visibility = texto is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void AyudaEntendido_Click(object s, RoutedEventArgs e)
    {
        A.AyudaVista.Add(ClaveAyuda); A.Guardar();
        PintarAyuda();
    }

    private void AyudaGlosario_Click(object s, RoutedEventArgs e) => AbrirPaleta("qué es ");

    private void AyudaOtraVez_Click(object s, RoutedEventArgs e)
    {
        A.AyudaVista.Clear(); A.Explicaciones = true; A.Guardar();
        ChkExplicaciones.IsChecked = true;
        PintarAyuda();
        PieEstado.Text = "✔ Las explicaciones vuelven a salir en cada pestaña.";
    }

    private void OcultarCuenta_Click(object s, RoutedEventArgs e)
    {
        A.OcultarCuenta = ChkOcultarCuenta.IsChecked == true; A.Guardar();
        PintarCabecera(); PintarPie(); PintarCatalogo();
        Estado.Avisar();   // y el resto (Cuenta, Personajes, el panel del juego) se vuelve a pintar ya, no en la próxima lectura
        PieEstado.Text = A.OcultarCuenta ? "✔ El nombre de tu cuenta ya no se enseña (tampoco en el panel del juego)." : "El nombre de tu cuenta vuelve a verse.";
    }

    private void Explicaciones_Click(object s, RoutedEventArgs e)
    {
        A.Explicaciones = ChkExplicaciones.IsChecked == true; A.Guardar();
        PintarAyuda();
    }

    // ---------------- catálogo ----------------

    private string? _errorDescarga;

    private void PintarCatalogo()
    {
        var cat = Estado.Catalogo;
        bool hay = cat is not null;
        CatTitulo.Text = hay ? $"Enciclopedia lista: {Textos.N(cat!.Objetos.Count, "objeto", "objetos")}"
            // Antes, al repintar (cada minuto sin clave) se borraba el error y no te enterabas de que había fallado
            : _errorDescarga is { } err ? $"No se pudo descargar la enciclopedia: {err}. Pulsa «Descargar» otra vez."
            : "La enciclopedia todavía no está en este equipo";
        CatSub.Text = hay ? $"{Textos.N(cat!.Recetas.Count, "receta", "recetas")} y {Textos.N(cat.Logros.Count, "logro", "logros")} y colecciones · descargada el {cat.Fecha:dd/MM/yyyy}"
                          : "Se descarga una vez de la API oficial: todos los objetos, recetas, logros y colecciones del juego (unos 3 minutos).";
        BotonDescargar.Content = hay ? "⟳  Actualizar" : "⬇  Descargar enciclopedia";
        AjCatalogo.Text = CatSub.Text + (hay ? " · se actualiza sola cada 7 días" : "");
        AjWiki.Text = hay ? $"Datos de la wiki de GW2 ({cat!.FechaWiki}): {cat.RecetasForja:N0} recetas de la Forja Mística y {Textos.N(cat.Vendedores.Count, "objeto", "objetos")} con vendedor. Tiendas de las monedas de la cartera: {Textos.N(Comercio.TiendasMonedas.Ofertas().Count, "oferta", "ofertas")} (incluidas). "
            + $"Los vendedores se consultan a demanda (solo los de tus rutas) y se guardan 30 días: {Textos.N(VendedoresWiki.EnCache, "consultado", "consultados")}. Licencia GNU FDL 1.2." : "";
        AsisPaso1.Text = Estado.Cuenta is null ? "1 · Conecta tu cuenta" : $"1 · Cuenta conectada: {Textos.Cuenta(Estado.Cuenta.Cuenta)} ✓";
        AsisPaso2.Text = hay ? "Enciclopedia descargada ✓" : "Descarga la enciclopedia";
        AsisEnciclopedia.Text = hay ? "✓ La enciclopedia está lista." : _errorDescarga is { } e2 ? $"⚠ La enciclopedia no se pudo descargar ({e2}): se intentará de nuevo en Ajustes." : "⬇ La enciclopedia se está descargando sola (unos 3 minutos); puedes empezar ya.";
        // Lo ya hecho se ve en los botones; y sin clave, qué se puede usar igualmente
        AsisClave.Content = Estado.Cuenta is null ? "🔑  Conectar" : "Cambiar clave";
        AsisDescargar.Visibility = hay ? Visibility.Collapsed : Visibility.Visible;
        AsisSinClave.Visibility = Estado.Cuenta is null ? Visibility.Visible : Visibility.Collapsed;
        AsisEmpezar.Content = hay && Estado.Cuenta is not null ? "Empezar" : hay ? "Empezar sin clave" : "Empezar";
    }

    /// <summary>Descargar o actualizar a mano. 3.4: si ya hay una enciclopedia, en segundo plano (el avance sale abajo) y sigues usando la app.</summary>
    private async void Descargar_Click(object s, RoutedEventArgs e)
    {
        if (Estado.Catalogo is null) { await PrepararDatos(forzar: true); return; }
        try
        {
            PieEstado.Text = "Actualizando la enciclopedia: puedes seguir usando Alfa Wars…";
            Estado.Catalogo = await Task.Run(() => Catalogo.Descargar(new Progress<(string, double)>(_ => { })));
            _errorDescarga = null;
            Lista.ItemsSource = null;
            Estado.Avisar();
            PieEstado.Text = "✔ Enciclopedia actualizada";
        }
        catch (Exception ex)
        {
            Registro.Escribir("Actualizar enciclopedia: " + ex.Message);
            _errorDescarga = Textos.Error(ex);
            PieEstado.Text = "⚠ No se pudo actualizar la enciclopedia: sigues con la que tenías.";
            PintarCatalogo();
        }
    }

    private void Registro_Click(object s, RoutedEventArgs e)
    {
        if (!File.Exists(Registro.Ruta)) File.WriteAllText(Registro.Ruta, "");
        Abrir(Registro.Ruta);
    }

    // ---------------- inicio ----------------

    private bool _novedadesPedidas;

    private void VerNovedades_Click(object s, RoutedEventArgs e) { _novedadesPedidas = true; TabInicio.IsChecked = true; PintarNovedades(); }

    /// <summary>Tras actualizar, lo nuevo de esta versión (y de las que no viste), una sola vez; con «Entendido» desaparece.</summary>
    private void PintarNovedades()
    {
        InicioNovedades.Children.Clear();
        var actual = App.VersionCorta;
        // Quien instala por primera vez no necesita «novedades»: empieza ya en esta versión
        if (!A.AsistenteVisto && A.NovedadesVistas is null) { A.NovedadesVistas = actual; A.Guardar(); return; }
        var lista = _novedadesPedidas ? Novedades.Todas.Take(3).ToList() : Novedades.Pendientes(Novedades.Todas, A.NovedadesVistas, actual);
        if (lista.Count == 0) return;
        var s = new StackPanel();
        foreach (var n in lista)
        {
            s.Children.Add(new TextBlock { Text = $"{n.Version} · {n.Titulo}", FontWeight = FontWeights.SemiBold, FontSize = 14, Margin = new Thickness(0, s.Children.Count == 0 ? 0 : 10, 0, 4) });
            foreach (var p in n.Puntos)
                s.Children.Add(new TextBlock { Text = "•  " + p, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 0, 0, 3) });
        }
        var ok = new Button { Content = "Entendido", Style = (Style)FindResource("BotonPrincipal"), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        ok.Click += (_, _) => { A.NovedadesVistas = actual; A.Guardar(); _novedadesPedidas = false; InicioNovedades.Children.Clear(); };
        s.Children.Add(ok);
        InicioNovedades.Children.Add(new Border
        {
            Style = (Style)FindResource("TarjetaAlfa"), BorderBrush = (Brush)FindResource("Acento"), BorderThickness = new Thickness(3, 0, 0, 0), Margin = new Thickness(0, 0, 0, 12),
            Child = new StackPanel { Children = { new TextBlock { Text = lista.Count == 1 ? "NOVEDADES DE ESTA VERSIÓN" : "NOVEDADES DESDE TU ÚLTIMA VERSIÓN", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 8) }, s } },
        });
    }

    private void PintarInicio()
    {
        PintarNovedades();
        if (InicioTodo.IsExpanded != A.InicioTodo) { _abriendoTodo = true; InicioTodo.IsExpanded = A.InicioTodo; _abriendoTodo = false; }
        PintarMosaicos();   // 3.3
        // Si el activo no está entre tus metas (o no hay), se muestra el primero que sigues:
        // antes decía «Aún no sigues ningún objeto» al lado de «Objetivos: 2»
        var id = A.ObjetivoMostrado;
        var ruta = id is int i ? Estado.Ruta(i) : null;
        bool hay = ruta is not null;
        InicioMarco.Visibility = hay ? Visibility.Visible : Visibility.Collapsed;
        InicioBarra.Visibility = hay ? Visibility.Visible : Visibility.Collapsed;
        InicioVerRuta.Visibility = hay ? Visibility.Visible : Visibility.Collapsed;
        // Sin enciclopedia, «Buscar un objeto» llevaba a una página que decía «primero descárgala» sin botón: ahora descarga
        InicioElegir.Content = Estado.Catalogo is null ? "⬇  Descargar enciclopedia" : hay ? "Elegir otro objeto" : "🔍  Buscar un objeto";
        if (ruta is null)
        {
            InicioTitulo.Text = Estado.Catalogo is null ? "Descarga la enciclopedia para empezar" : "Aún no sigues ningún objeto";
            InicioSub.Text = "Busca en la Enciclopedia el objeto que quieres y Alfa Wars arma la ruta completa para conseguirlo.";
            InicioBarra.Value = 0; InicioSiguiente.Text = ""; InicioIcono.Source = null;
        }
        else
        {
            var pasos = GeneradorRuta.Pasos(ruta);
            InicioTitulo.Text = ruta.Nombre + (ruta.Necesitas > 1 ? $" ×{ruta.Necesitas}" : "");
            InicioIcono.Source = Imagen(ruta.Icono);
            InicioBarra.Value = Estado.Avance(ruta);
            InicioSub.Text = ruta.Hecho ? "¡Conseguido! Elige tu siguiente meta." : $"Llevas {InicioBarra.Value:P0}. Quedan {Textos.N(pasos.Count, "paso", "pasos")}; el panel del juego te dice el siguiente.";
            InicioSiguiente.Text = pasos.Count > 0 ? $"Siguiente: {pasos[0].Texto}" : "";
        }

        PintarPlan();

        // Cifras rápidas
        InicioCifras.Children.Clear();
        var c = Estado.Cuenta;
        var (diario, semanal) = Estado.Reinicios();
        var valor = Comercio.Historial.D.ValorCuenta.LastOrDefault();
        InicioCifras.Children.Add(Cifra("ORO", c is null || c.SinCartera ? "—" : GeneradorRuta.Moneda(c.Oro), c is null ? "Conecta tu clave de API" : c.SinCartera ? "tu clave no tiene el permiso «wallet»"
            : valor.Key is null ? "en la cartera" : $"tu cuenta vale ≈ {GeneradorRuta.Moneda(valor.Value)}" + TextoCambio(Comercio.Historial.Cambio(Comercio.Historial.D.ValorCuenta, Comercio.Historial.Metodos, DateTime.Now)), "#E0B04B"));
        InicioCifras.Children.Add(Cifra("BÓVEDA DIARIA", c?.BovedaDiaria is { } b ? $"{b.MetaActual} / {b.MetaTotal}" : "—", c?.BovedaDiaria is { } b2 ? (b2.MetaReclamada ? "premio reclamado" : b2.MetaActual >= b2.MetaTotal ? "¡reclama el cofre en el juego!" : "tareas hechas") : c is null ? "Conecta tu clave de API" : c.PermisosClave.Contains("progression") ? "se actualiza tras el reinicio" : "sin datos (¿falta el permiso «progression»?)", "#8BE04E"));
        InicioCifras.Children.Add(Cifra("REINICIO DIARIO", Estado.Duracion(diario), $"semanal en {Estado.Duracion(semanal)}", "#62A4DA"));
        // 1.8: los que te faltan (antes contaba también los ya conseguidos y los logros, y decía «objetos»)
        int activos = A.Objetivos.Count(o => !A.Conseguidos.Contains(o));
        InicioCifras.Children.Add(Cifra("METAS", activos.ToString(), (activos == 1 ? "meta en marcha" : "metas en marcha") + (A.Objetivos.Count > activos ? $" · {A.Objetivos.Count - activos} conseguidas" : ""), "#B57BFF"));
        PintarVistazo();   // 3.0
        PintarParaTi();    // 3.1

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

    /// <summary>0.9.4: « · +12 o desde ayer» junto al valor de tu cuenta (o «desde hace 3 días» si no abriste Alfa Wars ayer).</summary>
    internal static string TextoCambio((long cambio, int dias)? c) => c is not { } x || x.dias <= 0 ? ""
        : $" · {(x.cambio >= 0 ? "+" : "−")}{GeneradorRuta.Moneda(Math.Abs(x.cambio))} {(x.dias == 1 ? "desde ayer" : $"en {x.dias} días")}";

    /// <summary>«Tu plan de hoy»: lo más útil que puedes hacer ahora (Datos/PlanDeHoy), cada cosa con su botón «Ir».</summary>
    /// <summary>Cuánto tiempo tienes (los botones encima del plan): 0 = sin límite.</summary>
    private static readonly (int minutos, string texto)[] TiemposPlan = { (0, "Sin límite"), (30, "30 min"), (60, "1 h"), (120, "2 h") };

    private void PintarPlan(bool forzar = false)
    {
        long? vender = _valoracion is { } v ? Comercio.Analisis.QueVender(v).Sum(x => x.Valor.Rapido) : null;
        var tareas = Planificador.Tareas(vender, 7, out var faltanNombres, out var quitadas);
        // Antes salía sin mapa hasta abrir Eventos (los nombres de los puntos de ruta solo se cargaban allí)
        if (faltanNombres && !_nombresPedidos) { _nombresPedidos = true; _ = PedirNombresParaPlan(); }

        InicioPlanHora.Text = $"actualizado a las {DateTime.Now:HH:mm}";
        // Cada 20 s: solo si algo cambió, y nunca con el teclado en uno de sus botones si siguen siendo las mismas cosas
        var firma = string.Join("\n", tareas.Select(t => t.Titulo + "|" + t.Detalle)) + $"|{A.PlanMinutos}|{quitadas}";
        var destinos = string.Join(",", tareas.Select(t => t.Accion ?? t.Ir.ToString()));
        if (!forzar && (firma == _firmaPlan || (InicioPlanLista.IsKeyboardFocusWithin && destinos == _destinosPlan))) return;
        _firmaPlan = firma; _destinosPlan = destinos;
        InicioPlanLista.Children.Clear();

        // 1.6: cuánto tiempo tienes: el plan elige lo que cabe
        var tiempo = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        tiempo.Children.Add(new TextBlock { Text = "Tengo:", Style = (Style)FindResource("TextoTenue"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        foreach (var (min, texto) in TiemposPlan)
        {
            var b = new RadioButton { Content = texto, IsChecked = A.PlanMinutos == min, GroupName = "PlanTiempo", Style = (Style)FindResource("Pestana"), Margin = new Thickness(0, 0, 6, 0),   // como las secciones de Oro
                ToolTip = min == 0 ? "Todo lo que puedes hacer hoy, por orden" : $"Lo más útil que cabe en {texto} (tiempos aproximados)" };
            b.Click += (_, _) => { A.PlanMinutos = min; A.Guardar(); PintarPlan(true); };
            tiempo.Children.Add(b);
        }
        if (A.PlanMinutos > 0 && tareas.Count > 0)
            tiempo.Children.Add(new TextBlock { Text = $"≈ {PlanDeHoy.Duracion(TimeSpan.FromMinutes(tareas.Sum(t => t.Minutos)))}", Style = (Style)FindResource("TextoTenue"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) });
        InicioPlanLista.Children.Add(tiempo);

        if (tareas.Count == 0)
            InicioPlanLista.Children.Add(new TextBlock { Text = "✔ Todo al día: no hay nada urgente. Busca algo nuevo que conseguir en la Enciclopedia.", Foreground = (Brush)FindResource("Acento") });
        foreach (var t in tareas)
        {
            var fila = new DockPanel { Margin = new Thickness(0, 4, 0, 4), Background = Brushes.Transparent, ToolTip = "Ir: " + t.Titulo };
            var ir = new Button { Content = "Ir →", Padding = new Thickness(10, 3, 10, 3), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            System.Windows.Automation.AutomationProperties.SetName(ir, "Ir: " + t.Titulo);
            var destino = t.Ir; var accion = t.Accion;
            ir.Click += (_, _) => { if (accion is not null) IrAComando(accion); else IrA(destino); };   // 1.6: justo a esa cosa
            DockPanel.SetDock(ir, Dock.Right);
            fila.Children.Add(ir);
            if (t.Clave is { } clave)
            {
                // 1.6: «Hoy no»: fuera del plan hasta el reinicio diario
                var no = new Button { Content = "✕", Padding = new Thickness(6, 1, 6, 1), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0),
                    Background = Brushes.Transparent, BorderThickness = new Thickness(0), ToolTip = "Hoy no: quitarlo del plan hasta el reinicio diario" };
                System.Windows.Automation.AutomationProperties.SetName(no, "Hoy no: " + t.Titulo);
                var titulo = t.Titulo;
                no.Click += (_, _) =>
                {
                    A.PlanHoyNo[clave] = Planificador.Dia(DateTime.UtcNow); A.Guardar(); PintarPlan(true);
                    OfrecerDeshacer($"Quitado del plan hasta el reinicio diario: «{Datos.Privacidad.Texto(titulo)}»", () => { A.PlanHoyNo.Remove(clave); A.Guardar(); PintarPlan(true); });   // 1.8
                };
                DockPanel.SetDock(no, Dock.Right);
                fila.Children.Add(no);
            }
            if (t.Minutos > 0)
            {
                var min = new TextBlock { Text = "≈ " + PlanDeHoy.Duracion(TimeSpan.FromMinutes(t.Minutos)), Style = (Style)FindResource("TextoTenue"), FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
                DockPanel.SetDock(min, Dock.Right);
                fila.Children.Add(min);
            }
            var icono = new TextBlock { Text = t.Icono, FontSize = 18, Width = 34, VerticalAlignment = VerticalAlignment.Center, Foreground = (Brush)FindResource("Acento") };
            DockPanel.SetDock(icono, Dock.Left);
            fila.Children.Add(icono);
            var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textos.Children.Add(new TextBlock { Text = Datos.Privacidad.Texto(t.Titulo), FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            textos.Children.Add(new TextBlock { Text = Datos.Privacidad.Texto(t.Detalle), Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap });
            fila.Children.Add(textos);
            InicioPlanLista.Children.Add(fila);
        }
        if (quitadas > 0)
        {
            var volver = new Button { Content = $"Devolver al plan lo que quitaste hoy ({quitadas})", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0), Padding = new Thickness(8, 2, 8, 2) };
            volver.Click += (_, _) => { A.PlanHoyNo.Clear(); A.Guardar(); PintarPlan(true); };
            InicioPlanLista.Children.Add(volver);
        }
    }

    // Se vuelven a pedir pasados 5 minutos si no llegaron (antes, una vez sin conexión y ya no se pedían hasta reiniciar)
    private DateTime _nombresPedidosEn = DateTime.MinValue;
    private bool _nombresPedidos { get => DateTime.Now - _nombresPedidosEn < TimeSpan.FromMinutes(5); set => _nombresPedidosEn = value ? DateTime.Now : DateTime.MinValue; }
    private async Task PedirNombresParaPlan()
    {
        try { await Calendario.CargarNombres(); if (PagInicio.Visibility == Visibility.Visible) PintarPlan(); }
        catch (Exception ex) { Registro.Escribir("Plan, nombres: " + ex.Message); }
    }

    private string? _firmaPlan, _destinosPlan;

    /// <summary>Lleva a la parte de Alfa Wars donde se hace una cosa del plan (o de la paleta Ctrl+K).</summary>
    internal void IrA(Destino d)
    {
        switch (d)
        {
            case Destino.Clave: Clave_Click(this, new RoutedEventArgs()); break;
            case Destino.Enciclopedia:
                if (Estado.Catalogo is null) { TabInicio.IsChecked = true; Descargar_Click(this, new RoutedEventArgs()); }
                else { TabEnciclopedia.IsChecked = true; Buscar.Focus(); }
                break;
            case Destino.Objetivos: TabObjetivos.IsChecked = true; break;
            case Destino.Hoy: TabHoy.IsChecked = true; break;
            case Destino.Eventos: TabEventos.IsChecked = true; break;
            case Destino.Oro: TabOro.IsChecked = true; SecOroVender.IsChecked = true; break;
            case Destino.Logros: TabLogros.IsChecked = true; break;
        }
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

    private bool _vaciandoArriba;

    /// <summary>
    /// 1.5: en la Enciclopedia, la caja de arriba busca objetos (como siempre); en cualquier otra pestaña abre la búsqueda en todo
    /// (objetos, logros, mapas, eventos, tus personajes y tu cartera) sin sacarte de donde estás. Antes te llevaba siempre a la
    /// Enciclopedia con la primera letra.
    /// </summary>
    private void BuscarArriba_Cambio(object s, TextChangedEventArgs e)
    {
        PistaBuscar.Visibility = BuscarArriba.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        if (_vaciandoArriba) return;
        if (BuscarArriba.Text.Length == 0) { if (TabEnciclopedia.IsChecked == true && Buscar.Text.Length > 0) Buscar.Text = ""; return; }   // Esc también vacía la de la Enciclopedia
        if (TabEnciclopedia.IsChecked == true) { Buscar.Text = BuscarArriba.Text; return; }
        var t = BuscarArriba.Text;
        _vaciandoArriba = true; BuscarArriba.Clear(); _vaciandoArriba = false;
        AbrirPaleta(t);
    }

    /// <summary>1.5: Intro abre el primer resultado (y lo guarda en «recientes»), ↓ baja a la lista y Esc vacía la búsqueda.</summary>
    private void Buscar_Tecla(object s, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && Buscar.Text.Length > 0) { Buscar.Clear(); _vaciandoArriba = true; BuscarArriba.Clear(); _vaciandoArriba = false; e.Handled = true; }
        else if (e.Key == Key.Down && Lista.Items.Count > 0)
        {
            Lista.SelectedIndex = Math.Max(0, Lista.SelectedIndex);
            Lista.ScrollIntoView(Lista.SelectedItem);   // virtualizada: si no está a la vista, no hay elemento al que pasar el foco
            Lista.UpdateLayout();
            e.Handled = (Lista.ItemContainerGenerator.ContainerFromIndex(Lista.SelectedIndex) as ListBoxItem)?.Focus() == true;
        }
        else if (e.Key == Key.Enter)
        {
            _esperaBusqueda.Stop(); Filtrar();
            GuardarReciente(FiltrosBusqueda.Separar(Buscar.Text).Texto);
            if (Lista.Items.Count > 0) Lista.SelectedIndex = 0;
            e.Handled = true;
        }
    }

    /// <summary>Lo que buscaste (sin los filtros), para volver a buscarlo con un clic.</summary>
    private void GuardarReciente(string texto)
    {
        texto = texto.Trim();
        if (texto.Length < 3) return;
        A.Recientes.RemoveAll(r => string.Equals(r, texto, StringComparison.OrdinalIgnoreCase));
        A.Recientes.Insert(0, texto);
        if (A.Recientes.Count > 8) A.Recientes.RemoveRange(8, A.Recientes.Count - 8);
        A.Guardar();
    }

    /// <summary>1.5: con la búsqueda vacía, tus búsquedas recientes (un clic las repite) y un botón para borrarlas.</summary>
    private void PintarRecientes()
    {
        RecientesBuscar.Children.Clear();
        if (Buscar.Text.Trim().Length > 0 || A.Recientes.Count == 0) { RecientesBuscar.Visibility = Visibility.Collapsed; return; }
        RecientesBuscar.Visibility = Visibility.Visible;
        RecientesBuscar.Children.Add(new TextBlock { Text = "Recientes:", Style = (Style)FindResource("TextoTenue"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 4) });
        foreach (var r in A.Recientes.ToList())
        {
            var b = new Button { Content = r, Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(0, 0, 6, 4), ToolTip = $"Buscar «{r}»" };
            b.Click += (_, _) => { Buscar.Text = r; Buscar.Focus(); Buscar.CaretIndex = r.Length; };
            RecientesBuscar.Children.Add(b);
        }
        var borrar = new Button { Content = "✕ Borrar", Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(0, 0, 0, 4), ToolTip = "Borrar tus búsquedas recientes" };
        borrar.Click += (_, _) => { A.Recientes.Clear(); A.Guardar(); PintarRecientes(); };
        RecientesBuscar.Children.Add(borrar);
    }

    /// <summary>1.5: sin resultados, qué probar: la wiki, quitar los filtros o buscar en todo.</summary>
    private void PintarSinResultados(string texto, bool conFiltros)
    {
        SinResultados.Children.Clear();
        SinResultados.Visibility = Visibility.Visible;
        Button B(string t, Action a) { var b = new Button { Content = t, Margin = new Thickness(0, 0, 6, 4), Padding = new Thickness(8, 2, 8, 2) }; b.Click += (_, _) => a(); SinResultados.Children.Add(b); return b; }
        if (conFiltros)
            B("Quitar los filtros", () =>
            {
                _iniciando = true;   // que los desplegables no vuelvan a buscar cada uno
                FiltroTipo.SelectedIndex = 0; FiltroRareza.SelectedIndex = 0;
                FiltroFabricar.IsChecked = FiltroTengo.IsChecked = FiltroFavoritos.IsChecked = false;
                Buscar.Text = FiltrosBusqueda.Separar(Buscar.Text).Texto;
                _iniciando = false;
                _esperaBusqueda.Stop(); Filtrar();
            });
        if (texto.Length > 0)
        {
            B("🔍 Buscar en todo (Ctrl+K)", () => AbrirPaleta(texto));
            B("🌐 Buscar en la wiki", () => Abrir($"https://wiki.guildwars2.com/index.php?search={Uri.EscapeDataString(texto)}"));
        }
    }

    private void Buscar_Cambio(object s, TextChangedEventArgs e)
    {
        PistaBuscar2.Visibility = Buscar.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        PintarRecientes();
        _esperaBusqueda.Stop(); _esperaBusqueda.Start();
    }
    private void Filtro_Cambio(object s, SelectionChangedEventArgs e) { if (!_iniciando) Filtrar(); }
    private void Filtro_Click(object s, RoutedEventArgs e) => Filtrar();

    private Buscador? _buscador;
    private Catalogo? _buscadorDe;
    private DateTime _buscadorIngles;
    private Task? _preparando;

    /// <summary>El buscador (índice sin tildes, en español e inglés). Se prepara en segundo plano y vive solo mientras la ventana está abierta.</summary>
    private Buscador? BuscadorListo()
    {
        var cat = Estado.Catalogo;
        if (cat is null) return null;
        if (_buscador is not null && _buscadorDe == cat && _buscadorIngles == NombresIngles.Fecha) return _buscador;
        if (_preparando is null)
        {
            var fecha = NombresIngles.Fecha;
            _preparando = Task.Run(() => new Buscador(cat, NombresIngles.Cargar())).ContinueWith(t => Dispatcher.Invoke(() =>
            {
                _preparando = null;
                if (t.IsCompletedSuccessfully) { _buscador = t.Result; _buscadorDe = cat; _buscadorIngles = fecha; Filtrar(); BuscarDonde(); if (Paleta.Visibility == Visibility.Visible) PintarPaleta(); }
            }));
        }
        return _buscador is not null && _buscadorDe == cat ? _buscador : null;   // mientras se rehace con los nombres nuevos, se usa el anterior
    }

    private void Filtrar()
    {
        var cat = Estado.Catalogo;
        if (cat is null) { Resultados.Text = "Primero descarga la enciclopedia: botón «⬇ Descargar enciclopedia» en Inicio, o Ctrl+K → «descargar»."; Lista.ItemsSource = Array.Empty<FilaVM>(); return; }

        PintarRecientes();
        // 1.5: filtros escritos en la propia búsqueda (r:exótico, t:arma, n:80, #tengo…), además de los desplegables
        var escritos = FiltrosBusqueda.Separar(Buscar.Text);
        var texto = escritos.Texto.Trim();
        string? tipo = escritos.Tipo ?? (FiltroTipo.SelectedIndex > 0 ? (string)FiltroTipo.SelectedItem : null);
        string? rareza = escritos.Rareza ?? (FiltroRareza.SelectedIndex > 0 ? Textos.Rarezas.ElementAt(FiltroRareza.SelectedIndex - 1).Key : null);
        var cuenta = Estado.Cuenta;
        bool fabricar = FiltroFabricar.IsChecked == true || escritos.Fabricar, tengo = FiltroTengo.IsChecked == true || escritos.Tengo, favs = FiltroFavoritos.IsChecked == true || escritos.Favoritos;
        bool conFiltros = tipo is not null || rareza is not null || fabricar || tengo || favs || escritos.Alguno;
        var favoritos = A.Favoritos.ToHashSet();
        // Lo tuyo primero a igualdad de coincidencia: favoritos, lo que sigues y lo que tienes
        var seguidos = A.Objetivos.Where(x => x > 0).ToHashSet();
        bool Preferido(Objeto o) => favoritos.Contains(o.Id) || seguidos.Contains(o.Id) || cuenta?.Cantidad(o.Id) > 0;

        bool PuedoFabricar(int id) => cuenta is not null && cat.RecetasDe.TryGetValue(id, out var rs)
            && rs.Any(r => !r.Forja && r.Disciplinas.Any(d => cuenta.MejorNivel(d) >= r.Nivel));

        bool Pasa(Objeto o) => (tipo is null || Textos.Tipo(o.Tipo) == tipo)
            && (rareza is null || o.Rareza == rareza)
            && (!favs || favoritos.Contains(o.Id))
            && (!tengo || cuenta?.Cantidad(o.Id) > 0)
            && (!fabricar || PuedoFabricar(o.Id))
            && (escritos.NivelMin is not int nmin || o.Nivel >= nmin) && (escritos.NivelMax is not int nmax || o.Nivel <= nmax)
            && (!escritos.Bazar || !o.Ligado);

        List<Hallazgo> hallados;
        string? corregida = null;
        if (texto.Length == 0)
            hallados = Ordenados(cat).Where(Pasa).Take(400).Select(o => new Hallazgo(o, null, 0)).ToList();
        else
        {
            var b = BuscadorListo();
            if (b is null)
            {
                // 3.6: mientras se prepara el buscador, los filtros ya mandan (antes la lista vieja se quedaba sin filtrar unos segundos
                // y parecía que «Arma» o «Básico» no hacían nada)
                var n = Buscador.Normalizar(texto);
                hallados = Ordenados(cat).Where(o => Pasa(o) && Buscador.Normalizar(o.Nombre).Contains(n, StringComparison.Ordinal)).Take(400).Select(o => new Hallazgo(o, null, 0)).ToList();
            }
            else (hallados, corregida) = b.Buscar(texto, Pasa, preferido: Preferido);
        }

        var lista = hallados.Select(h => new FilaVM(h.Objeto.Id, h.Ingles is null ? h.Objeto.Nombre : $"{h.Objeto.Nombre}  ·  {h.Ingles}", h.Objeto.Rareza, Textos.Tipo(h.Objeto.Tipo), h.Objeto.Nivel, h.Objeto.Icono,
            (favoritos.Contains(h.Objeto.Id) ? "★" : "") + (cuenta?.Cantidad(h.Objeto.Id) is > 0 and var n ? $" ×{n}" : ""))).ToList();
        Lista.ItemsSource = lista;
        if (lista.Count == 0 && (texto.Length > 0 || conFiltros)) PintarSinResultados(texto, conFiltros); else { SinResultados.Visibility = Visibility.Collapsed; SinResultados.Children.Clear(); }
        Resultados.Text = (corregida is not null ? $"Nada con «{texto}»: mostrando «{corregida}». " : "")
            + (lista.Count >= 400 ? "400 resultados o más: escribe más para afinar" : Textos.N(lista.Count, "resultado", "resultados"))
            + (tipo is not null || rareza is not null ? $" · solo {string.Join(", ", new[] { tipo, rareza is null ? null : Textos.Rarezas[rareza].nombre }.Where(x => x is not null))}" : "")   // 3.6: que se vea que el filtro está puesto
            + (escritos.Alguno ? $" · filtro: {escritos.Resumen()}" : "")
            + (escritos.NoEntendidos.Count > 0 ? $" · no entiendo {string.Join(", ", escritos.NoEntendidos.Select(x => $"«{x}»"))} ({FiltrosBusqueda.Ayuda})" : "")
            + (Buscar.Text.Length == 0 ? $" · {FiltrosBusqueda.Ayuda}" : "")
            + (cuenta is null && (tengo || fabricar) ? " · «Lo que tengo» y «Lo que puedo fabricar» necesitan tu clave de API (Ajustes → 🔑)" : "")
            + (texto.Length > 0 && !(_buscador?.ConIngles ?? false) && NombresIngles.Descargando ? " · los nombres en inglés se están descargando" : "");
    }

    private void Lista_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (Lista.SelectedItem is not FilaVM f) return;
        // 0.9.13: la ficha, al pararte (150 ms): bajar con la flecha por los legendarios congelaba ~0,5 s en cada uno
        Luego("ficha", () => { if (Lista.SelectedItem is FilaVM g) _ = MostrarFicha(g, true); }, 150);
    }

    /// <summary>1.5: al elegir un resultado con el ratón, lo que buscaste (sin los filtros) va a «recientes».</summary>
    private void Lista_Clic(object s, MouseButtonEventArgs e)
    {
        // 1.9: solo con un clic en un resultado (no en la barra de desplazamiento)
        if (Lista.SelectedItem is FilaVM && e.OriginalSource is DependencyObject o && ItemsControl.ContainerFromElement(Lista, o) is ListBoxItem)
            GuardarReciente(FiltrosBusqueda.Separar(Buscar.Text).Texto);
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
        FichaNombre.Text = Estado.Catalogo?.Buscar(f.Id)?.Nombre ?? f.Nombre;
        if (_buscador?.Ingles(f.Id) is { } en && en != FichaNombre.Text) FichaNombre.Text += $"  ({en})";
        FichaNombre.Foreground = (Brush)new ColorRareza().Convert(f.Rareza, null!, null!, null!);
        FichaMarco.BorderBrush = FichaNombre.Foreground;
        FichaTipo.Text = $"{f.Tipo.ToUpperInvariant()} · {Textos.Rarezas.GetValueOrDefault(f.Rareza).nombre?.ToUpperInvariant()}" + (f.Nivel > 0 ? $" · NIVEL {f.Nivel}" : "");
        FichaIcono.Source = Imagen(f.Icono);

        _rutaFicha = Estado.Catalogo is null ? null : new GeneradorRuta(Estado.Catalogo, Estado.Cuenta, null, Estado.Precios).Generar(f.Id);
        Arbol.ItemsSource = _rutaFicha is null ? null : new[] { _rutaFicha };

        var cat = Estado.Catalogo!;
        var cuenta = Estado.Cuenta;
        FichaChips.Children.Clear();
        if (cat.RecetasDe.TryGetValue(f.Id, out var rs)) FichaChips.Children.Add(rs.Any(r => r.Forja) ? Chip.Crear("Forja Mística", "#B57BFF") : Chip.Crear("Se fabrica", "#62A4DA"));
        if (cat.LogrosQueDan.TryGetValue(f.Id, out var dan))
        {
            var l = dan.OrderByDescending(x => x.Pedidos.Length).First();
            var chip = Chip.Crear($"Premio de «{l.Nombre}» ›", "#E0B04B");
            chip.Cursor = Cursors.Hand; chip.ToolTip = "Abrir el logro";
            FichaChips.Children.Add(Clic.Boton(chip, () => AbrirLogro(l.Id), $"Premio de «{l.Nombre}»: abrir el logro"));
        }
        // 2.6: sin los «cofres de elección» de la wiki, que no son vendedores (es abrir el cofre diario de un metaevento)
        var ventas = cat.Vendedores.GetValueOrDefault(f.Id)?.Where(v => !GeneradorRuta.EsCofreDeEleccion(v)).ToList();
        if (ventas is { Count: > 0 }) FichaChips.Children.Add(Chip.Crear("Lo vende un vendedor", "#4BC0C0"));
        FichaVendedores.Text = ventas is { Count: > 0 }
            ? "Vendedores: " + string.Join(" · ", ventas.Take(3).Select(v => $"{v.Vendedor}: " + (v.Cantidad > 1 ? $"{v.Cantidad} por {TextoPrecio(v)}" : TextoPrecio(v)))) : "";
        FichaUsos.Children.Clear();
        foreach (var u in cat.SeUsaPara.GetValueOrDefault(f.Id, new()).Select(cat.Buscar).OfType<Objeto>()
                     .OrderByDescending(o => o.Rareza == "Legendary").ThenBy(o => o.Nombre).Take(8))
        {
            var b = new Button { Content = u.Nombre, Padding = new Thickness(6, 1, 6, 1), Margin = new Thickness(0, 2, 4, 2), FontSize = 11,
                                 Foreground = (Brush)new ColorRareza().Convert(u.Rareza, null!, null!, null!) };
            b.Click += (_, _) => AbrirFicha(u.Id);
            FichaUsos.Children.Add(b);
        }
        if (FichaUsos.Children.Count == 0) FichaUsos.Children.Add(new TextBlock { Text = "No es ingrediente de nada.", FontSize = 12, Foreground = (Brush)FindResource("Tenue") });
        FichaChips.Children.Add(cat.Buscar(f.Id) is { Ligado: true } ? Chip.Crear("Ligado a la cuenta", "#8F998F") : Chip.Crear("Comerciable", "#FFA405"));
        if (_rutaFicha?.SinDisciplina == true) FichaChips.Children.Add(Chip.Crear("Te falta nivel de disciplina", "#E0674B"));
        if (cuenta is null) FichaChips.Children.Add(Chip.Crear("Sin clave de API: no sé qué tienes", "#8F998F"));
        else if (_rutaFicha is not null) FichaChips.Children.Add(Chip.Crear(_rutaFicha.Hecho ? "Ya lo tienes" : $"Llevas {Estado.Avance(_rutaFicha):P0}", "#8BE04E"));

        FichaDonde.Text = cuenta is null ? "Conecta tu clave de API para verlo."
            : cuenta.Ubicaciones.TryGetValue(f.Id, out var donde) ? Datos.Privacidad.Texto(string.Join("\n", donde.Select(d => $"{d.lugar}: {d.n:N0}"))) : "No lo tienes.";
        PintarBotonesFicha(f.Id);
        _firmaFicha = FirmaFicha();
        if (!nueva) return;
        FichaMercado.Text = "";

        FichaDescripcion.Text = ""; FichaPrecio.Text = "Consultando…"; FichaCoste.Text = "";
        var id = f.Id;
        var ruta = _rutaFicha;
        int pedido = ++_fichaPedida;
        var desc = Catalogo.Descripcion(id);
        var precio = Catalogo.Precio(id);
        long coste = ruta is null ? 0 : await GeneradorRuta.PonerPrecios(ruta);
        var d = await desc;
        (int compra, int venta)? p = null; bool sinPrecio = false;
        try { p = await precio; } catch (Exception ex) { sinPrecio = true; Registro.Escribir("Precio de la ficha: " + ex.Message); }
        if (_seleccion?.Id != id) return;
        FichaDescripcion.Text = d;
        FichaPrecio.Text = p is { } pr ? $"Venta más barata: {(pr.venta > 0 ? GeneradorRuta.Moneda(pr.venta) : "nadie lo vende ahora")}\nMejor oferta de compra: {(pr.compra > 0 ? GeneradorRuta.Moneda(pr.compra) : "nadie lo pide ahora")}"
            : sinPrecio ? "No se pudo consultar el Bazar ahora mismo (sin conexión o la API no responde)." : "No se vende en el Bazar.";
        if (p is not null && (await Comercio.Bazar.Precios(new[] { id })).GetValueOrDefault(id) is { } bz && _seleccion?.Id == id)
        {
            var (ordenesCompra, ordenesVenta) = await Comercio.Bazar.Profundidad(id);
            if (_seleccion?.Id != id) return;   // 0.9.13: elegiste otro mientras tanto (antes salía su mercado en la ficha del nuevo)
            FichaMercado.Text = $"Piden {bz.Demanda:N0} · ofrecen {bz.Oferta:N0}" + (bz.PocaDemanda ? " · ⚠ poca demanda" : "")
                // 0.9.11: la misma cuenta que «Reventa» en Oro (subir 1 c la orden, vender 1 c por debajo). Antes podía decir «+1 c» aquí
                // y no salir allí, o «perderías 0 c»
                + (Comercio.Reventas.Evaluar(bz) is { } rv
                    ? $"\nReventa: orden de compra a {GeneradorRuta.Moneda(rv.Pagar)} → véndelo a {GeneradorRuta.Moneda(rv.Poner)}: +{GeneradorRuta.Moneda(rv.Beneficio)} por unidad (ya sin el 15 %)"
                    : bz.Compra > 0 && bz.Venta > 0 ? "\nReventa: no compensa (tras el 15 % no queda beneficio)" : "")
                + $"\nSi lo vendes ya te llevas {GeneradorRuta.Moneda(bz.NetoRapido(1))}; a la venta, ~{GeneradorRuta.Moneda((long)Math.Floor(Comercio.Analisis.PrecioPoner(bz) * 0.85))} poniéndolo a {GeneradorRuta.Moneda(Comercio.Analisis.PrecioPoner(bz))} (ya sin el 15 %)"
                + (bz.HorquillaAncha ? $"\n⚠ Hay quien pide {GeneradorRuta.Moneda(bz.Venta)}, pero casi nadie paga más de un 25 % sobre la mejor compra: se cuenta {GeneradorRuta.Moneda(bz.VentaRealista)}" : "")
                + (ordenesCompra.Count > 0 ? "\nÓrdenes de compra: " + string.Join(" · ", ordenesCompra.Take(3).Select(x => $"{x.cantidad:N0} a {GeneradorRuta.Moneda(x.precio)}")) : "")
                + (ordenesVenta.Count > 0 ? "\nA la venta: " + string.Join(" · ", ordenesVenta.Take(3).Select(x => $"{x.cantidad:N0} a {GeneradorRuta.Moneda(x.precio)}")) : "");
        }
        if (_seleccion?.Id != id || pedido != _fichaPedida) return;   // 0.9.16: solo si es otro objeto. 0.9.17: o si se volvió a pedir después
        FichaCoste.Text = coste > 0 ? $"Lo que te falta, por la ruta más barata: ~{GeneradorRuta.Moneda(coste)}" : "";
        if (ruta is null) return;
        await Estado.PedirPrecios(GeneradorRuta.Recorrer(ruta).Select(n => n.Id));
        // 0.9.13: también el propio objeto aunque ya lo tengas (antes sus vendedores no se buscaban nunca)
        await Estado.CompletarVendedores(GeneradorRuta.Recorrer(ruta).Where(n => n.Faltan > 0 || n == ruta).Select(n => n.Id));
        // 0.9.13: solo si sigue siendo esta ficha y este árbol (antes, al cambiar rápido de objeto, volvía el árbol y el coste del anterior)
        if (_seleccion?.Id != id || !ReferenceEquals(_rutaFicha, ruta)) return;
        Arbol.ItemsSource = null; Arbol.ItemsSource = new[] { ruta };
    }

    private (object?, object?, int, int, bool) _firmaFicha;
    private int _fichaPedida;

    /// <summary>Lo que hace cambiar la ficha de un objeto: tu cuenta, la enciclopedia, cuántos vendedores se conocen y cuántos precios.</summary>
    private static (object?, object?, int, int, bool) FirmaFicha() =>   // 0.9.13: y el modo para retransmitir (antes los nombres se quedaban)
        (Estado.Cuenta, Estado.Catalogo, Estado.Catalogo?.Vendedores.Count ?? 0, Estado.Precios.Count, Estado.Ajustes.OcultarCuenta);

    private void PintarBotonesFicha(int id)
    {
        BotonSeguir.Content = A.Objetivos.Contains(id) ? "✔  Ya lo sigues" : "🎯  Seguir como meta";
        BotonFavorito.Content = A.Favoritos.Contains(id) ? "★  Favorito" : "☆  Favorito";
        BotonVigilar.Content = A.Vigilados.Any(v => v.Id == id) ? "👁  Vigilando" : "👁  Vigilar precio";
        BotonVigilar.IsEnabled = Estado.Catalogo?.Buscar(id) is { Ligado: false };
    }

    private void Arbol_DobleClic(object s, MouseButtonEventArgs e)
    {
        if (Arbol.SelectedItem is NodoRuta n && n.Id != 0 && n.Id != _seleccion?.Id) AbrirFicha(n.Id);
    }

    private void Seguir_Click(object s, RoutedEventArgs e)
    {
        if (_seleccion is null) return;
        Estado.Seguir(_seleccion.Id);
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
        Textos.Copiar(CodigoChat(_seleccion.Id));
        PieEstado.Text = $"Código de chat copiado: {CodigoChat(_seleccion.Id)}";
    }

    // ---------------- objetivos ----------------

    private void PintarObjetivos()
    {
        var cat = Estado.Catalogo;
        var activo = A.ObjetivoActivo;
        var lista = new List<ObjetivoVM>();
        long total = 0;
        foreach (var nombre in Estado.RevisarConseguidos()) PieEstado.Text = $"🏆 ¡Conseguiste {nombre}!";
        if (cat is not null)
            foreach (var id in A.Objetivos)
            {
                if (Estado.Ruta(id) is not { } ruta) continue;   // 1.8: un logro que ya no está en la enciclopedia nueva
                var pasos = GeneradorRuta.Pasos(ruta);
                long oro = GeneradorRuta.OroRestante(ruta);
                total += oro;
                var modo = Estado.Modo(id) switch { ModoRuta.Fabricar => "fabricar todo", ModoRuta.Comprar => "comprar todo", _ => "lo más barato" };
                lista.Add(new ObjetivoVM(id, ruta.Nombre + (ruta.Necesitas > 1 ? $" ×{ruta.Necesitas}" : ""), ruta.Icono, Estado.Avance(ruta),
                    ruta.Hecho ? "¡Conseguido! 🏆" : $"{Textos.N(pasos.Count, "paso", "pasos")} · {modo}", id == activo ? "📌 " : "",
                    oro > 0 ? $"faltan ~{GeneradorRuta.Moneda(oro)}" : ""));
            }
        ObjTotal.Text = lista.Count > 1 ? $"Todas tus metas: ~{GeneradorRuta.Moneda(total)} en oro" : "";
        var antes = (ListaObjetivos.SelectedItem as ObjetivoVM)?.Id;
        ListaObjetivos.ItemsSource = lista;
        ObjVacio.Visibility = lista.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        BotonSubir.IsEnabled = BotonBajar.IsEnabled = lista.Count > 1;
        ObjEligeTexto.Text = lista.Count == 0
            ? "Aquí verás la ruta completa de lo que sigas: qué comprar, qué fabricar, qué hacer y cuánto oro falta.\n"
              + (Estado.Catalogo is null ? "Primero descarga la enciclopedia (botón «⬇ Descargar enciclopedia» en Inicio): sin ella no se pueden armar rutas."
                 : Estado.Cuenta is null ? "Busca en la Enciclopedia lo que quieras conseguir y pulsa «Seguir como meta»." : "Empieza por una de las legendarias más cercanas (abajo a la izquierda) o búscala en la Enciclopedia.")
            : "Elige una meta de la lista.";
        ListaObjetivos.SelectedItem = lista.FirstOrDefault(o => o.Id == antes) ?? lista.FirstOrDefault(o => o.Id == activo) ?? lista.FirstOrDefault();
    }

    /// <summary>
    /// Mis metas en una ventana estrecha (o con el texto grande): columna izquierda más estrecha, botones encima del título
    /// y pasos y lista de compras uno debajo del otro. Antes, a 1000 px al 130 %, el nombre y las rutas se cortaban y los pasos no se veían.
    /// </summary>
    private void Objetivos_TamanoCambio(object s, SizeChangedEventArgs e)
    {
        double ancho = e.NewSize.Width;
        ObjColIzq.Width = new GridLength(ancho < 1100 ? 250 : 320);
        double detalle = ancho - ObjColIzq.Width.Value - 16 - 42;   // menos el margen y el borde del panel derecho
        bool estrecho = detalle < 700;
        DockPanel.SetDock(ObjBotones, estrecho ? Dock.Top : Dock.Right);
        ObjBotones.HorizontalAlignment = estrecho ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
        ObjBotones.Margin = new Thickness(0, 0, 0, estrecho ? 10 : 0);
        // Pasos y lista de compras: en columnas si hay sitio, si no en filas
        ObjCuerpo.ColumnDefinitions[1].Width = new GridLength(estrecho ? 0 : 16);
        ObjCuerpo.ColumnDefinitions[2].Width = estrecho ? new GridLength(0) : new GridLength(2, GridUnitType.Star);
        ObjCuerpo.RowDefinitions[1].Height = estrecho ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Grid.SetColumn(ObjLista, estrecho ? 0 : 2);
        Grid.SetRow(ObjLista, estrecho ? 1 : 0);
        ObjLista.Margin = new Thickness(0, estrecho ? 12 : 0, 0, 0);
        // Con poca altura: fuera las sugerencias (si no, tapaban la lista de lo que sigues) y las patitas (decorativas)
        bool bajo = e.NewSize.Height < 520;
        ObjSugerenciasCaja.Visibility = bajo && A.Objetivos.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
        ObjPatitas.Visibility = bajo ? Visibility.Collapsed : Visibility.Visible;
        // Y la ruta se desplaza entera; pasos y lista de compras con una altura fija (cada uno con su propia barra)
        ObjScroll.VerticalScrollBarVisibility = bajo ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        ObjCuerpo.Height = bajo ? (estrecho ? 560 : 340) : double.NaN;
    }

    /// <summary>
    /// La Enciclopedia en una ventana estrecha o con el texto grande: la lista se estrecha, «Bazar» y «Dónde lo tienes» van uno
    /// debajo del otro y, si falta altura, la ficha se desplaza entera (antes solo se veía la cabecera del objeto).
    /// </summary>
    private void Enciclopedia_TamanoCambio(object s, SizeChangedEventArgs e)
    {
        EncColIzq.Width = new GridLength(e.NewSize.Width < 1100 ? 320 : 420);
        double ficha = e.NewSize.Width - EncColIzq.Width.Value - 16 - 42;
        bool estrecha = ficha < 560;
        Grid.SetColumn(FichaDondeCaja, estrecha ? 0 : 1);
        Grid.SetRow(FichaDondeCaja, estrecha ? 1 : 0);
        FichaDondeCaja.Margin = new Thickness(0, estrecha ? 10 : 0, 0, 0);
        FichaInfo.ColumnDefinitions[1].Width = estrecha ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        bool baja = e.NewSize.Height < 520;
        FichaScroll.VerticalScrollBarVisibility = baja ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        Arbol.Height = baja ? 360 : double.NaN;
    }

    /// <summary>
    /// Logros en una ventana estrecha o con el texto grande: categorías y lista más estrechas (antes el detalle se quedaba en
    /// una franja de ~80 px) y, si falta altura, sin las cuatro cifras de arriba (que ocupaban casi todo).
    /// </summary>
    private void Logros_TamanoCambio(object s, SizeChangedEventArgs e)
    {
        bool estrecho = e.NewSize.Width < 1150;
        LogColCat.Width = new GridLength(estrecho ? 210 : 270);
        LogColLista.Width = new GridLength(estrecho ? 290 : 360);
        LogrosCifras.Visibility = e.NewSize.Height < 560 ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// Guías en una ventana estrecha o con el texto grande: la lista de mapas se estrecha y los botones van encima del nombre del mapa
    /// (antes se cortaba: «Estepas Cr…»).
    /// </summary>
    private void Guias_TamanoCambio(object s, SizeChangedEventArgs e)
    {
        GuiaColIzq.Width = new GridLength(e.NewSize.Width < 1100 ? 300 : 380);
        bool estrecho = e.NewSize.Width - GuiaColIzq.Width.Value - 16 - 42 < 620;
        DockPanel.SetDock(MapaBotones, estrecho ? Dock.Top : Dock.Right);
        MapaBotones.HorizontalAlignment = estrecho ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
        MapaBotones.Margin = new Thickness(0, 0, 0, estrecho ? 10 : 0);
        // Con poca altura, la ficha del mapa se desplaza entera y la lista de puntos tiene altura fija (con su barra)
        bool baja = e.NewSize.Height < 520;
        MapaScroll.VerticalScrollBarVisibility = baja ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        Dibujo.Height = baja ? 300 : double.NaN;   // 3.3: lo que crece ahora es el mapa dibujado
    }

    private bool _pintandoObjetivo;

    private async void ListaObjetivos_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o) { DetalleObjetivo.Visibility = Visibility.Hidden; ObjEligeTexto.Visibility = Visibility.Visible; return; }
        DetalleObjetivo.Visibility = Visibility.Visible; ObjEligeTexto.Visibility = Visibility.Collapsed;
        if (Estado.Ruta(o.Id) is not { } rutaElegida) { DetalleObjetivo.Visibility = Visibility.Hidden; ObjEligeTexto.Visibility = Visibility.Visible; return; }   // 1.8
        var ruta = _rutaObjetivo = rutaElegida;
        _pintandoObjetivo = true;
        ObjTitulo.Text = ruta.Nombre;
        ObjCantidad.Text = A.Cantidad(o.Id).ToString();
        ObjCantidad.IsEnabled = o.Id > 0;   // un logro se completa una vez
        var modo = Estado.Modo(o.Id);
        ModoBarato.IsChecked = modo == ModoRuta.Barato;
        ModoFabricar.IsChecked = modo == ModoRuta.Fabricar;
        ModoComprar.IsChecked = modo == ModoRuta.Comprar;
        ObjNotas.Text = A.Notas.GetValueOrDefault(o.Id, "");
        _pintandoObjetivo = false;

        double av = Estado.Avance(ruta);
        int llenas = (int)Math.Round(av * 10);
        ObjPatitas.Text = string.Concat(Enumerable.Range(0, 10).Select(i => i < llenas ? "🐾 " : "·  "));
        ObjHistorial.Text = TextoHistorial(o.Id, av);
        // 1.7: su avance día a día
        if (A.Historial.TryGetValue(o.Id, out var hist) && hist.Count >= 2)
        {
            ObjGrafica.Puntos = hist.Where(x => Datos.Fechas.TryDia(x.Key, out _)).Select(x => (Datos.Fechas.Dia(x.Key), x.Value)).ToList();
            ObjGrafica.Minimo = 0; ObjGrafica.Maximo = 1; ObjGrafica.Formato = v => v.ToString("P0");
            ObjGrafica.Visibility = Visibility.Visible; ObjGrafica.InvalidateVisual();
        }
        else ObjGrafica.Visibility = Visibility.Collapsed;
        PintarPasos();
        PintarMonedas(ruta);
        var cmp = Estado.CompararModos(o.Id);
        ObjModos.Text = cmp.Count == 3 && cmp.Values.Any(v => v > 0)
            ? $"Oro según cómo lo consigas · lo más barato: {GeneradorRuta.Moneda(cmp[ModoRuta.Barato])} · fabricar todo: {GeneradorRuta.Moneda(cmp[ModoRuta.Fabricar])} · comprar todo: {GeneradorRuta.Moneda(cmp[ModoRuta.Comprar])}"
            : "";

        ObjCoste.Text = "Consultando el Bazar…";
        try { await CostesObjetivo(o, ruta); }
        catch (Exception ex)
        {
            // Antes, un fallo de red dejaba «Consultando el Bazar…» para siempre
            if (_rutaObjetivo == ruta) ObjCoste.Text = "No se pudo consultar el Bazar: " + Textos.Error(ex) + ". Se reintenta al volver a elegir la meta.";
            Registro.Escribir("Coste de la meta: " + ex.Message);
        }
    }

    private async Task CostesObjetivo(ObjetivoVM o, NodoRuta ruta)
    {
        long total = await GeneradorRuta.PonerPrecios(ruta);
        if (_rutaObjetivo != ruta) return;
        var compra = GeneradorRuta.ListaCompra(ruta);
        ListaCompra.ItemsSource = compra.Select(c => new CompraVM(c.nodo.Icono, $"{c.faltan:N0} × {c.nodo.Nombre}",
            c.precio is int p ? GeneradorRuta.Moneda((long)p * c.faltan) : "—",
            c.precio is int u ? $"{GeneradorRuta.Moneda(u)} cada uno" : "Sin precio en el Bazar", c.nodo)).ToList();
        long vendOro = GeneradorRuta.CosteVendedores(ruta).GetValueOrDefault(1);
        var bz = await Comercio.Bazar.Precios(compra.Select(c => c.nodo.Id));
        if (_rutaObjetivo != ruta) return;
        long conOrdenes = compra.Sum(c => bz.TryGetValue(c.nodo.Id, out var x) && x.Compra > 0 ? (long)x.Compra * c.faltan : (long)(c.precio ?? 0) * c.faltan);
        // 0.9.15: lo que se compra en el Bazar pero ahora nadie vende no suma: se dice cuántos son, y sin ellos no hay «✔ te alcanza»
        int sinPrecio = compra.Count(c => c.precio is null);
        string faltaPrecio = sinPrecio > 0 ? $"\n+ {Textos.N(sinPrecio, "objeto", "objetos")} sin nadie que lo venda ahora en el Bazar (no se cuentan)" : "";
        ObjCoste.Text = total + vendOro > 0
            ? $"Bazar: ~{GeneradorRuta.Moneda(total)}" + (vendOro > 0 ? $" · vendedores: {GeneradorRuta.Moneda(vendOro)}" : "")
              + $"\nTotal en oro: ~{GeneradorRuta.Moneda(total + vendOro)}" + (Estado.Cuenta is { SinCartera: false } cu ? $" · tienes {GeneradorRuta.Moneda(cu.Oro)}" + (cu.Oro >= total + vendOro ? (sinPrecio == 0 ? " ✔" : "") : $" (faltan {GeneradorRuta.Moneda(total + vendOro - cu.Oro)})") : "")
              + faltaPrecio
            : sinPrecio > 0 ? faltaPrecio.TrimStart('\n') : "Nada que pagar en oro.";
        if (_valoracion is { } val && total + vendOro > 0)
        {
            long sobra = Comercio.Analisis.QueVender(val).Sum(x => x.Valor.Rapido);
            ObjCoste.Text += $"\nVendiendo lo que te sobra (Oro → Qué vender) sacarías ~{GeneradorRuta.Moneda(sobra)}: " +
                (sobra + (Estado.Cuenta?.Oro ?? 0) >= total + vendOro ? "con eso y tu oro te alcanza ✔" : "aún no te alcanzaría");
        }
        if (total > conOrdenes && conOrdenes > 0)
            ObjCoste.Text += $"\nCon órdenes de compra: ~{GeneradorRuta.Moneda(conOrdenes)} (ahorras ~{GeneradorRuta.Moneda(total - conOrdenes)}, pero hay que esperar)";
        // Lo que puedes sacar de la tienda de la Bóveda con tu aclamación en vez de comprarlo en el Bazar
        _pistasBoveda = new();
        if (Estado.Cuenta is { } cb)
        {
            var bov = await PistasBoveda(cb, o.Id, compra.Where(c => c.precio is > 0).Select(c => (c.nodo.Id, c.faltan, c.precio!.Value)).ToList());
            if (_rutaObjetivo != ruta) return;
            foreach (var x in bov) _pistasBoveda[x.Id] = x;
            foreach (var x in bov)
                ObjCoste.Text += $"\n💡 Tienda de la Bóveda: {x.Unidades:N0} × {Estado.Catalogo?.Buscar(x.Id)?.Nombre} por {x.Aclamacion:N0} de aclamación astral (ahorras ~{GeneradorRuta.Moneda(x.Ahorro)} del Bazar)";
        }
        // 1.2: lo que el oro no acelera: días mínimos y pasos que hay que jugar
        var (dias, porQue, bloqueos) = GeneradorRuta.Plazos(ruta);
        if (dias > 1) ObjCoste.Text += $"\n⏳ Como mínimo {Textos.N(dias, "día", "días")}: {porQue} solo se fabrica 1 vez al día por cuenta";
        if (bloqueos.Count > 0)
            ObjCoste.Text += "\n🔒 No se compra con oro: " + string.Join(" · ", bloqueos.Take(4).Select(b => $"{b.nombre} ({b.como})"))
                + (bloqueos.Count > 4 ? $" · y {bloqueos.Count - 4} más (en los pasos)" : "");
        PintarPasos();
    }

    /// <summary>Cuánto has avanzado desde que lo sigues y en la última semana.</summary>
    private static string TextoHistorial(int id, double hoy)
    {
        var partes = new List<string>();
        if (A.Añadidos.TryGetValue(id, out var desde)) partes.Add($"Lo sigues desde el {desde:dd/MM/yyyy}");
        if (A.Historial.TryGetValue(id, out var h) && h.Count > 1)
        {
            // 1.7: frente a hace una semana (o al primer día guardado); antes comparaba hoy con hoy si solo había un día de esta semana
            var (cambio, dias, fin) = Datos.Seguimiento.Ritmo(h, DateTime.Now, hoy);
            if (dias > 0) partes.Add((cambio > 0.0005 ? $"+{cambio:P0}" : "sin avance") + (dias == 7 ? " esta semana" : dias == 1 ? " desde ayer" : $" en {dias} días"));
            if (fin is int f) partes.Add($"a este ritmo, lo tendrías en ~{Datos.Seguimiento.Plazo(f)}");
        }
        return string.Join(" · ", partes);
    }

    /// <summary>Monedas que piden los vendedores de la ruta, comparadas con tu cartera.</summary>
    private void PintarMonedas(NodoRuta ruta)
    {
        ObjMonedas.Children.Clear();
        var monedas = ClienteGw2.MonedasCache;
        var cartera = Estado.Cuenta?.Cartera.ToDictionary(c => c.id, c => c.valor) ?? new();
        foreach (var (id, total) in GeneradorRuta.CosteVendedores(ruta).Where(x => x.Key != 1).OrderByDescending(x => x.Value))
        {
            var m = monedas?.GetValueOrDefault(id);
            long tengo = cartera.GetValueOrDefault(id);
            var f = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            f.Children.Add(new Image { Source = Imagen(m?.Icono ?? ""), Width = 18, Height = 18, Margin = new Thickness(0, 0, 6, 0) });
            f.Children.Add(new TextBlock
            {
                // Sin API key no se sabe lo que tienes: solo lo que cuesta
                Text = Estado.Cuenta is null ? $"{total:N0} {m?.Nombre ?? "moneda " + id}"
                    : $"{total:N0} {m?.Nombre ?? "moneda " + id} · tienes {tengo:N0}" + (tengo >= total ? " ✔" : $" (faltan {total - tengo:N0})"),
                Foreground = (Brush)FindResource(Estado.Cuenta is not null && tengo >= total ? "Acento" : "Oro"), FontSize = 12,
            });
            ObjMonedas.Children.Add(f);
        }
    }

    private Dictionary<int, Comercio.TiendaBoveda.Pista> _pistasBoveda = new();

    /// <summary>
    /// Lo que esta meta puede sacar de la tienda de la Bóveda después de lo que ya se llevan los de más prioridad
    /// (los de arriba en «Lo que sigues»), para no contar dos veces la misma aclamación.
    /// </summary>
    private async Task<List<Comercio.TiendaBoveda.Pista>> PistasBoveda(DatosCuenta c, int actual, List<(int id, int faltan, int precio)> comprasActual)
    {
        int aclamacion = Comercio.TiendaBoveda.Aclamacion(c);
        var usadas = new Dictionary<OfertaBoveda, int>();
        foreach (var id in A.Objetivos.ToList())
        {
            if (id == actual) return Comercio.TiendaBoveda.Ahorro(c, comprasActual, ref aclamacion, usadas);
            if (Estado.Ruta(id) is not { Hecho: false } otra) continue;
            await GeneradorRuta.PonerPrecios(otra);
            var compras = GeneradorRuta.ListaCompra(otra).Where(x => x.precio is > 0).Select(x => (x.nodo.Id, x.faltan, x.precio!.Value)).ToList();
            Comercio.TiendaBoveda.Ahorro(c, compras, ref aclamacion, usadas);
        }
        return Comercio.TiendaBoveda.Ahorro(c, comprasActual, ref aclamacion, usadas);
    }

    private void PintarPasos()
    {
        if (_rutaObjetivo is null) return;
        var ruta = _rutaObjetivo;
        var pendientes = GeneradorRuta.Pasos(ruta);
        // Los pasos marcados a mano también se listan (al final), para poder desmarcarlos.
        var manuales = GeneradorRuta.Recorrer(ruta).Where(n => n.Manual)
            .Select(n => new PasoRuta(n, n.Nombre, "Marcado a mano como hecho", (Fase)99));
        _pasosObjetivo = pendientes.Concat(manuales).ToList();
        int desconocidos = pendientes.Count(p => p.Nodo.Fuente == Fuente.Desconocida);
        ObjResumen.Text = ruta.Hecho ? "¡Ya lo tienes!" : $"{Textos.N(pendientes.Count, "paso pendiente", "pasos pendientes")} · llevas {Estado.Avance(ruta):P0}"
            + (desconocidos > 0 ? $" · {Textos.N(desconocidos, "paso", "pasos")} sin saber de dónde sale (mira la wiki)" : "")
            + (Estado.Cuenta is null ? " · conecta la clave de API para descontar lo que ya tienes" : "");

        IEnumerable<PasoRuta> filtro = _pasosObjetivo;
        if (PasosComprar.IsChecked == true) filtro = filtro.Where(p => p.Nodo.Fuente == Fuente.Bazar);
        else if (PasosVendedores.IsChecked == true) filtro = filtro.Where(p => p.Nodo.Fuente == Fuente.Vendedor);
        else if (PasosFabricar.IsChecked == true) filtro = filtro.Where(p => p.Nodo.Fuente is Fuente.Receta or Fuente.Forja);
        else if (PasosColecciones.IsChecked == true) filtro = filtro.Where(p => p.Nodo.Fuente is Fuente.Coleccion or Fuente.Nota || p.Nodo.Objeto is null);
        var rojo = Textos.Pincel("#E0674B"); var tenue = (Brush)FindResource("Tenue");
        Fase? anterior = null;
        var lista = new List<PasoVM>();
        var filtrados = filtro.ToList();
        var porFase = filtrados.GroupBy(p => p.Fase).ToDictionary(g => g.Key, g => g.Count());
        int i = 0;
        foreach (var p in filtrados)
        {
            string cab = p.Fase != anterior
                ? ((int)p.Fase == 99 ? "HECHOS A MANO" : GeneradorRuta.NombreFase(p.Fase).ToUpperInvariant()) + $"  ({porFase[p.Fase]})" : "";
            anterior = p.Fase;
            bool ultimo = p.Nodo == ruta && !ruta.Hecho;
            // El paso de comprarlo en el Bazar dice también que lo puedes sacar de la tienda de la Bóveda (antes solo al final de la lista de compras)
            var nota = Datos.Privacidad.Texto(p.Nota) + (p.Nodo.Fuente == Fuente.Bazar && p.Nodo.Objeto is not null && _pistasBoveda.TryGetValue(p.Nodo.Id, out var pista)
                ? $" · 💡 {pista.Unidades:N0} en la tienda de la Bóveda por {pista.Aclamacion:N0} de aclamación (ahorras ~{GeneradorRuta.Moneda(pista.Ahorro)})" : "");
            var (b1, b2) = BotonesPaso(p);
            lista.Add(new PasoVM($"{++i}.", p.Nodo.Icono, (ultimo ? "🏁 " : "") + p.Texto, nota, p.Nodo.Manual,
                p.Nodo.SinDisciplina || p.Nodo.Fuente == Fuente.Desconocida ? rojo : tenue, p.Nodo, cab) { Boton1 = b1, Boton2 = b2 });
        }
        ListaPasos.ItemsSource = lista;
        PintarFarmeo();
        // Antes, con el objetivo conseguido o un filtro sin pasos, el hueco quedaba en blanco
        PasosVacio.Text = TextoSinPasos(ruta.Hecho, PasosComprar.IsChecked == true ? "Comprar" : PasosVendedores.IsChecked == true ? "Vendedores" : PasosFabricar.IsChecked == true ? "Fabricar" : PasosColecciones.IsChecked == true ? "Colecciones" : null);
        PasosVacio.Visibility = lista.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>3.6: los botones de un paso: al vendedor, al Bazar o a farmearlo.</summary>
    private static (string, string) BotonesPaso(PasoRuta p)
    {
        if ((int)p.Fase == 99 || p.Nodo.Faltan <= 0) return ("", "");
        string b1 = p.Nodo.Fuente switch
        {
            Fuente.Vendedor when p.Nodo.Venta is { } v && SitiosVendedores.Donde(v.Vendedor) is not null => "➤ Llévame al vendedor",
            Fuente.Bazar when p.Nodo.Objeto is not null => "⧉ Copiar para el Bazar",
            _ => "",
        };
        string b2 = p.Nodo.Objeto is not null && Farmeo.Opciones(p.Nodo.Id).Count > 0 ? "🌾 Farmearlo" : "";
        return (b1, b2);
    }

    private void PasoAccion_Click(object s, RoutedEventArgs e)
    {
        if (s is not Button { Tag: PasoVM p } b) return;
        var texto = (string)b.Content;
        if (texto.StartsWith("➤") && p.Nodo.Venta is { } v)
        {
            var sitio = SitiosVendedores.Donde(v.Vendedor);
            PieEstado.Text = SitiosVendedores.Llevar(v.Vendedor)
                ? $"Te llevo a {v.Vendedor}, en {sitio!.Zona}: sigue la flecha del juego. Al llegar, búscalo por la zona."
                : $"No sé llegar a {v.Vendedor}: búscalo en la wiki.";
        }
        else if (texto.StartsWith("⧉"))
        {
            Textos.Copiar(p.Nodo.Nombre);
            PieEstado.Text = $"«{p.Nodo.Nombre}» copiado: en el juego abre el Bazar (tecla O), pega el nombre en el buscador y compra {p.Nodo.Faltan:N0}.";
        }
        else if (texto.StartsWith("🌾"))
        {
            var opciones = Farmeo.Opciones(p.Nodo.Id);
            var menu = new ContextMenu { PlacementTarget = b, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
            menu.Items.Add(new MenuItem { Header = $"¿Dónde farmear {p.Nodo.Faltan:N0} × {p.Nodo.Nombre}?", IsEnabled = false });
            foreach (var o in opciones)
            {
                int vueltas = Farmeo.Vueltas(p.Nodo.Faltan, o.PorVuelta);
                var item = new MenuItem
                {
                    Header = $"{o.Ruta.Nombre} · ~{o.PorVuelta} por vuelta · ~{vueltas} {(vueltas == 1 ? "vuelta" : "vueltas")} de {o.Ruta.Minutos} min",
                    ToolTip = o.Ruta.Que,
                };
                item.Click += (_, _) =>
                {
                    bool llevo = Farmeo.Empezar(p.Nodo.Id, o, p.Nodo.Faltan, Estado.Cuenta);
                    PintarFarmeo();
                    PieEstado.Text = llevo ? $"Te llevo a {o.Ruta.Nombre}: {o.Ruta.Que}" : $"Farmeo apuntado. Viaja a {o.Ruta.Nombre}.";
                };
                menu.Items.Add(item);
            }
            menu.IsOpen = true;
        }
    }

    /// <summary>3.6: el farmeo que sigues, encima de los pasos: cuánto llevas y cuántas vueltas faltan.</summary>
    private void PintarFarmeo()
    {
        var t = Farmeo.Resumen(Estado.Cuenta);
        ObjFarmeo.Visibility = t.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        ObjFarmeoTexto.Text = t;
        if (t.Length == 0) return;
        // 3.8: la media, ¿tuya o la típica?
        var o = Farmeo.Cuenta(Estado.Cuenta) is { Medido: true } ? Origen.Medido : Origen.Wiki;
        ObjFarmeoTexto.Inlines.Add(new System.Windows.Documents.Run("   " + MarcaOrigen.De(o).signo + " " + MarcaOrigen.De(o).nombre) { FontSize = 10.5, Foreground = Textos.Pincel(MarcaOrigen.De(o).color), ToolTip = MarcaOrigen.Ayuda(o, o == Origen.Medido ? Estado.Cuenta?.Fecha : null) });
    }

    private void FarmeoLlevar_Click(object s, RoutedEventArgs e)
        => PieEstado.Text = Farmeo.Llevar() ? "Te llevo al principio de la vuelta: sigue la flecha del juego." : "No sé llegar a ese mapa.";

    private void FarmeoVuelta_Click(object s, RoutedEventArgs e)
    {
        Farmeo.OtraVuelta();
        PintarFarmeo();
        PieEstado.Text = "Vuelta apuntada. Lo que llevas se lee de tu cuenta (la API tarda unos minutos en verlo).";
    }

    private void FarmeoParar_Click(object s, RoutedEventArgs e) { Farmeo.Parar(); PintarFarmeo(); PieEstado.Text = "Farmeo parado."; }

    /// <summary>Qué decir cuando no hay pasos que enseñar: objetivo conseguido o un filtro que no deja ninguno.</summary>
    internal static string TextoSinPasos(bool conseguido, string? filtro) =>
        conseguido ? "🏆 ¡Ya lo tienes! No queda nada por hacer.\nSube la cantidad si quieres más, o deja de seguirlo."
        : filtro switch
        {
            "Comprar" => "Nada que comprar en el Bazar para esta meta.",
            "Vendedores" => "Nada que comprar a vendedores para esta meta.",
            "Fabricar" => "Nada que fabricar para esta meta.",
            "Colecciones" => "Ningún paso de colección para esta meta.",
            _ => "No quedan pasos con este filtro.",
        };

    private void Modo_Cambio(object s, RoutedEventArgs e)
    {
        if (_iniciando || _pintandoObjetivo || ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        var modo = ModoFabricar.IsChecked == true ? ModoRuta.Fabricar : ModoComprar.IsChecked == true ? ModoRuta.Comprar : ModoRuta.Barato;
        A.Modos[o.Id] = modo.ToString();
        A.Guardar();
        Estado.Avisar();
    }

    private void Notas_Escribe(object s, TextChangedEventArgs e)
    {
        PistaNotas.Visibility = ObjNotas.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        // 0.9.14: se guardan al escribir (antes solo al salir de la caja: cerrando con Alt+F4 o desde la bandeja se perdían)
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        var t = ObjNotas.Text.Trim();
        if ((A.Notas.GetValueOrDefault(o.Id) ?? "") == t) return;
        if (t.Length == 0) A.Notas.Remove(o.Id); else A.Notas[o.Id] = t;
        A.Guardar();
    }

    private void Notas_Cambio(object s, RoutedEventArgs e)
    {
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        if (ObjNotas.Text.Trim().Length == 0) A.Notas.Remove(o.Id); else A.Notas[o.Id] = ObjNotas.Text.Trim();
        A.Guardar();
    }

    private void CopiarRuta_Click(object s, RoutedEventArgs e)
    {
        if (_rutaObjetivo is null) return;
        var sb = new System.Text.StringBuilder($"Alfa Wars · ruta para {_rutaObjetivo.Nombre}\n");
        Fase? f = null; int n = 0;
        foreach (var p in GeneradorRuta.Pasos(_rutaObjetivo))
        {
            if (p.Fase != f) { sb.Append($"\n{GeneradorRuta.NombreFase(p.Fase)}\n"); f = p.Fase; }
            sb.Append($"{++n}. {p.Texto}" + (p.Nota.Length > 0 ? $"  ({Datos.Privacidad.Texto(p.Nota)})" : "") + "\n");
        }
        Textos.Copiar(sb.ToString());
        PieEstado.Text = "Ruta copiada al portapapeles";
    }

    private void Paso_DobleClic(object s, MouseButtonEventArgs e)
    {
        if (ListaPasos.SelectedItem is PasoVM { Nodo.Id: > 0 } p) AbrirFicha(p.Nodo.Id);
    }

    private static string TextoPrecio(Venta v)
    {
        var m = ClienteGw2.MonedasCache;
        return string.Join(" + ", v.Coste.Select(c => c.Moneda switch
        {
            1 => GeneradorRuta.Moneda(c.Valor),
            > 0 => $"{c.Valor:N0} {m?.GetValueOrDefault(c.Moneda)?.Nombre ?? "moneda " + c.Moneda}",
            < 0 => $"{c.Valor:N0} × {Estado.Catalogo?.Buscar(-c.Moneda)?.Nombre ?? "objeto"}",
            _ => $"{c.Valor:N0} {c.MonedaTexto}",
        }));
    }

    private void CantidadRapida_Click(object s, RoutedEventArgs e)
    {
        if (s is Button { Tag: string t }) { ObjCantidad.Text = t; Cantidad_Cambio(s, e); }
    }

    private void Comprado_Click(object s, RoutedEventArgs e)
    {
        if (s is CheckBox { Tag: CompraVM { Nodo: { } n } } c && ListaObjetivos.SelectedItem is ObjetivoVM o)
            Estado.MarcarManual(o.Id, n, c.IsChecked == true);
    }

    private PasoVM? PasoElegido => ListaPasos.SelectedItem as PasoVM;
    private void MenuFicha_Click(object s, RoutedEventArgs e) { if (PasoElegido is { Nodo.Id: > 0 } p) AbrirFicha(p.Nodo.Id); }
    private void MenuHecho_Click(object s, RoutedEventArgs e)
    {
        if (PasoElegido is { } p && ListaObjetivos.SelectedItem is ObjetivoVM o) Estado.MarcarManual(o.Id, p.Nodo, !p.Nodo.Manual);
    }
    private void MenuNombre_Click(object s, RoutedEventArgs e) { if (PasoElegido is { } p) { Textos.Copiar(p.Nodo.Nombre); PieEstado.Text = $"Copiado: {p.Nodo.Nombre}"; } }
    private void MenuChat_Click(object s, RoutedEventArgs e) { if (PasoElegido is { Nodo.Id: > 0 } p) { Textos.Copiar(CodigoChat(p.Nodo.Id)); PieEstado.Text = $"Copiado: {CodigoChat(p.Nodo.Id)}"; } }
    private void MenuWiki_Click(object s, RoutedEventArgs e)
    {
        if (PasoElegido is not { } p) return;
        var q = p.Nodo.Id > 0 ? CodigoChat(p.Nodo.Id) : p.Nodo.Fuente == Fuente.Vendedor && p.Nodo.Venta is { } v ? v.Vendedor : p.Nodo.Nombre;
        Abrir($"https://wiki.guildwars2.com/index.php?search={Uri.EscapeDataString(q)}");
    }

    private void AjRutas_Click(object s, RoutedEventArgs e)
    {
        A.CompartirInventario = ChkCompartir.IsChecked == true;
        A.PasarAlSiguiente = ChkSiguiente.IsChecked == true;
        A.Guardar();
        Estado.Avisar();
    }

    private void ModoDefecto_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (_iniciando) return;
        A.ModoPorDefecto = ((ModoRuta)ModoDefecto.SelectedIndex).ToString();
        A.Guardar();
        Estado.Avisar();
    }

    private void Subir_Click(object s, RoutedEventArgs e) => Mover(-1);
    private void Bajar_Click(object s, RoutedEventArgs e) => Mover(1);

    private void Mover(int paso)
    {
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        int i = A.Objetivos.IndexOf(o.Id), j = i + paso;
        if (i < 0 || j < 0 || j >= A.Objetivos.Count) return;
        (A.Objetivos[i], A.Objetivos[j]) = (A.Objetivos[j], A.Objetivos[i]);
        A.Guardar();
        Estado.Avisar();
    }

    /// <summary>Las legendarias que menos te faltan, según tu inventario (se calcula aparte para no frenar la ventana).</summary>
    private async Task PintarSugerencias()
    {
        var cat = Estado.Catalogo; var cuenta = Estado.Cuenta;
        if (cat is null) { SugerenciasEstado.Text = "Descarga la enciclopedia primero: botón «⬇ Descargar enciclopedia» en Inicio."; return; }
        if (cuenta is null) { SugerenciasEstado.Text = "Conecta tu clave de API para saber qué tienes."; return; }
        // Se recalculan solo si cambió tu cuenta, la enciclopedia o tus metas: son las rutas de ~100 legendarios y antes se
        // rehacían en cada visita a «Mis metas» (segundos de procesador cada vez)
        var firma = (cuenta, cat, string.Join(",", A.Objetivos));
        List<(Objeto o, double av)> top;
        if (_sugerencias is { } ya && ya.firma.Equals(firma)) top = ya.top;
        else
        {
            SugerenciasEstado.Text = "Calculando…";
            var precios = new Dictionary<int, int>(Estado.Precios);
            var candidatas = cat.Objetos.Where(o => o.Rareza == "Legendary" && o.Tipo is "Weapon" or "Armor" or "Back" or "Trinket"
                                                    && cat.RecetasDe.ContainsKey(o.Id) && !A.Objetivos.Contains(o.Id)).ToList();
            top = await Task.Run(() => candidatas
                .Select(o => (o, r: new GeneradorRuta(cat, cuenta, null, precios).Generar(o.Id)))
                .Where(x => !x.r.Hecho)
                .Select(x => (x.o, av: Estado.Avance(x.r)))
                .OrderByDescending(x => x.av).Take(6).ToList());
            _sugerencias = (firma, top);
        }
        Sugerencias.Children.Clear();
        SugerenciasEstado.Text = top.Count == 0 ? "No hay sugerencias." : "Según lo que ya tienes:";
        foreach (var (o, av) in top)
        {
            var f = new DockPanel { Margin = new Thickness(0, 6, 0, 0), Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = "Abrir su ficha" };
            var img = new Image { Source = Imagen(o.Icono), Width = 26, Height = 26, Margin = new Thickness(0, 0, 8, 0) };
            DockPanel.SetDock(img, Dock.Left);
            var pct = new TextBlock { Text = $"{av:P0}", Foreground = (Brush)FindResource("Acento"), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(pct, Dock.Right);
            f.Children.Add(img); f.Children.Add(pct);
            f.Children.Add(new TextBlock { Text = o.Nombre, Foreground = Textos.Pincel("#B57BFF"), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            Sugerencias.Children.Add(Clic.Boton(f, () => AbrirFicha(o.Id), $"{o.Nombre}, {av:P0}: abrir su ficha"));
        }
    }

    private ((DatosCuenta?, Catalogo?, string) firma, List<(Objeto o, double av)> top)? _sugerencias;

    private void FiltroPasos_Cambio(object s, RoutedEventArgs e) { if (!_iniciando) PintarPasos(); }

    private void PasoManual_Click(object s, RoutedEventArgs e)
    {
        if (s is not CheckBox { Tag: PasoVM p } c || ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        Estado.MarcarManual(o.Id, p.Nodo, c.IsChecked == true);
    }

    private void Cantidad_Tecla(object s, KeyEventArgs e) { if (e.Key == Key.Enter) Cantidad_Cambio(s, e); }

    private void Cantidad_Cambio(object s, RoutedEventArgs e)
    {
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        if (!int.TryParse(ObjCantidad.Text.Trim(), out var n))
        {
            // Letras en la cantidad: se vuelve a la de antes y se dice (antes se quedaban escritas sin hacer nada)
            ObjCantidad.Text = A.Cantidad(o.Id).ToString();
            PieEstado.Text = "⚠ La cantidad tiene que ser un número (de 1 a 100.000).";
            return;
        }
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
        Textos.Copiar($"Alfa Wars · lista de compras para {_rutaObjetivo.Nombre}\n" + string.Join("\n", lineas));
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
        if (MessageBox.Show(this, $"¿Dejar de seguir «{o.Nombre}»? Se pierden sus notas y pasos marcados a mano.", "Alfa Wars",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        A.Notas.Remove(o.Id);
        A.PasosManuales.RemoveWhere(k => k.StartsWith(o.Id + ":"));
        // 0.9.14: y su cantidad, modo e historial (antes, al volver a seguirlo, pedía la cantidad y el modo de la otra vez)
        A.Cantidades.Remove(o.Id); A.Modos.Remove(o.Id); A.Historial.Remove(o.Id); A.Añadidos.Remove(o.Id); A.Conseguidos.Remove(o.Id);
        A.Objetivos.Remove(o.Id);
        if (A.ObjetivoActivo == o.Id) A.ObjetivoActivo = A.Objetivos.Count > 0 ? A.Objetivos[0] : null;
        A.Guardar();
        Estado.Avisar();
    }

    // ---------------- hoy ----------------

    private static (string id, string nombre)[] ArtesaniaDiaria => Planificador.ArtesaniaDiaria;

    /// <summary>0.9.17: lo que cambia Hoy (la cuenta, la enciclopedia, tus pendientes y los minutos de los reinicios).</summary>
    private (object?, object?, int, string) FirmaHoy() => (Estado.Cuenta, Estado.Catalogo, A.Pendientes.Count, $"{Estado.ProximosReinicios().diario:yyyyMMdd}|{Estado.ProximosReinicios().semanal:yyyyMMdd}|{Datos.Psna.Dia(DateTime.UtcNow)}");   // el día, la semana y los agentes del Pacto (cambian a las 08:00 UTC)

    private TextBlock? _hoyCuentaDiaria, _hoyCuentaSemanal;

    /// <summary>1.9: las cuentas atrás de Hoy, sin rehacer la pestaña (antes se rehacía entera cada minuto: perdías el foco y se cerraban los desplegables).</summary>
    private void ActualizarCuentasAtrasHoy()
    {
        var (d, s) = Estado.Reinicios();
        if (_hoyCuentaDiaria is not null) _hoyCuentaDiaria.Text = Estado.Duracion(d);
        if (_hoyCuentaSemanal is not null) _hoyCuentaSemanal.Text = Estado.Duracion(s);
    }

    private TextBlock? ValorDe(Border cifra) => (cifra.Child as StackPanel)?.Children.OfType<TextBlock>().ElementAtOrDefault(1);
    private (object?, object?, int, string) _firmaHoy;

    private string? _tarjetaHoyPedida;

    /// <summary>1.6: hasta la tarjeta de Hoy pedida (por su título), cuando ya esté pintada; si aún no está, se intenta al repintar Hoy.</summary>
    private void IrATarjetaHoy()
    {
        if (_tarjetaHoyPedida is not { } valor) return;
        Dispatcher.BeginInvoke(() =>
        {
            if (Todos<TextBlock>(PagHoy).FirstOrDefault(t => t.IsVisible && t.Text.StartsWith(valor, StringComparison.OrdinalIgnoreCase)) is { } titulo)
            {
                // 1.8: si la plegaste, se despliega (y se vuelve a buscar al repintar Hoy)
                if (A.TarjetasPlegadas.Remove(ClaveTarjeta(titulo.Text))) { A.Guardar(); PintarHoy(); return; }
                titulo.BringIntoView(new Rect(0, 0, 1, 260));
                _tarjetaHoyPedida = null;
            }
        }, DispatcherPriority.Loaded);
    }

    private void PintarHoy()
    {
        _firmaHoy = FirmaHoy();
        IrATarjetaHoy();   // 1.6: si el plan pidió una tarjeta que aún no estaba (se busca cuando termine de pintarse)
        var p = HoyContenido;
        p.Children.Clear();
        var c = Estado.Cuenta;
        var (diario, semanal) = Estado.Reinicios();

        // 1.8: con tarjetas de Hoy plegadas, cómo desplegarlas todas de una vez (el botón se rellena al terminar: hasta entonces no se sabe cuáles son de Hoy)
        var desplegar = new Button { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8), Padding = new Thickness(8, 2, 8, 2),
            ToolTip = "Pliega o despliega cada tarjeta con un clic en su título", Visibility = Visibility.Collapsed };
        p.Children.Add(desplegar);
        _clavesPintadas = new HashSet<string>();
        var reinicios = new RejillaAdaptable { Columnas = 5 };   // 1.8: son 5 cifras (antes 4 y luego se cambiaba)
        var cifraDia = Cifra("REINICIO DIARIO", Estado.Duracion(diario), $"a las {Estado.ProximosReinicios().diario:HH:mm} (tu hora)", "#8BE04E");
        var cifraSemana = Cifra("REINICIO SEMANAL", Estado.Duracion(semanal), $"el {Estado.ProximosReinicios().semanal.ToString("dddd 'a las' HH:mm", Textos.Es)} (tu hora)", "#62A4DA");
        _hoyCuentaDiaria = ValorDe(cifraDia); _hoyCuentaSemanal = ValorDe(cifraSemana);
        reinicios.Children.Add(cifraDia);
        reinicios.Children.Add(cifraSemana);
        // Sin el permiso «progression» no se sabe qué hiciste: «—» y por qué (antes «0 / 15», como si no hubieras hecho nada)
        bool progreso = c is not null && c.PermisosClave.Contains("progression");
        string sinProgreso = "tu clave no tiene el permiso «progression»";
        reinicios.Children.Add(Cifra("JEFES DEL MUNDO", !progreso ? "—" : $"{Diarios.Jefes.Count(j => Diarios.Hecho(c!.JefesHoy, j.id))} / {Diarios.Jefes.Length}", c is null ? "conecta tu clave de API" : !progreso ? sinProgreso : "hechos hoy", "#E0B04B"));
        reinicios.Children.Add(Cifra("COFRES DE MAPA", !progreso ? "—" : $"{Diarios.Cofres.Count(j => Diarios.Hecho(c!.CofresMapaHoy, j.id))} / {Diarios.Cofres.Length}", c is null ? "conecta tu clave de API" : !progreso ? sinProgreso : "hechos hoy", "#B57BFF"));
        reinicios.Columnas = 5;
        reinicios.Children.Add(Cifra("ORO DE LA SESIÓN", Comercio.Avisos.OroSesion is long os ? (os >= 0 ? "+" : "−") + GeneradorRuta.Moneda(Math.Abs(os)) : "—", "desde que abriste Alfa Wars", "#E0B04B"));
        p.Children.Add(reinicios);

        if (c is null || !progreso)
        {
            // 0.9.17: sin el permiso «progression», igual que sin clave (antes salía «0 de 15 hoy» con ○, como si no hubieras hecho nada)
            p.Children.Add(AvisoClave(c is null ? "Conecta tu clave de API para ver la Bóveda del Brujo y lo que ya hiciste hoy."
                : "Tu clave no tiene el permiso «progression»: no se puede ver lo que ya hiciste. Crea otra clave con ese permiso (🔑)."));
            // Sin clave no se sabe qué hiciste, pero sí qué se puede hacer cada día (antes la pestaña quedaba vacía)
            var cada = new RejillaAdaptable { Columnas = 2 };
            cada.Children.Add(TarjetaLista($"JEFES DEL MUNDO · {Diarios.Jefes.Length} al día", Diarios.Jefes, Array.Empty<string>(), "En la pestaña Eventos ves a qué hora sale cada uno."));
            cada.Children.Add(TarjetaLista($"COFRES DE MAPA · {Diarios.Cofres.Length} al día", Diarios.Cofres, Array.Empty<string>(), "El cofre «A elección del héroe» de cada mapa, una vez al día."));
            p.Children.Add(cada);
            if (TarjetaFractales(c) is { } fractales) p.Children.Add(fractales);   // 1.1: también sin clave
            p.Children.Add(TarjetaRutina(c));   // 1.3
        }
        else
        {
            var dos = new RejillaAdaptable { Columnas = 2 };
            dos.Children.Add(TarjetaBoveda("BÓVEDA DEL BRUJO · DIARIA", c.BovedaDiaria));
            dos.Children.Add(TarjetaBoveda("BÓVEDA DEL BRUJO · SEMANAL", c.BovedaSemanal));
            p.Children.Add(dos);
            if (TarjetaFractales(c) is { } fractales) p.Children.Add(fractales);   // 1.1: los fractales del día, a la vista
            p.Children.Add(TarjetaRutina(c));   // 1.3
            p.Children.Add(TarjetaMcM(c));
            if (c.BovedaEspecial is { Tareas.Count: > 0 } esp) p.Children.Add(TarjetaEspecial(esp));
            if (c.TiendaBoveda.Count > 0) p.Children.Add(TarjetaTienda(c));
            if (c.TiendaBoveda.Count > 0) p.Children.Add(TarjetaTemporada(c));   // 1.2
            p.Children.Add(TarjetaSemana(c));   // 1.6

            var hecho = new RejillaAdaptable { Columnas = 2 };
            var art = new StackPanel();
            foreach (var (id, nombre) in ArtesaniaDiaria)
                art.Children.Add(Linea((c.ArtesaniaHoy.Any(x => x.Equals(id.Replace('_', ' '), StringComparison.OrdinalIgnoreCase)) ? "✔ " : "○ ") + nombre));
            art.Children.Add(new TextBlock { Text = "Materiales ascendidos que solo puedes fabricar una vez al día. Hace falta una disciplina a nivel 400 o más.", Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
            hecho.Children.Add(Tarjeta("ARTESANÍA DIARIA", art));
            hecho.Children.Add(TarjetaLista($"JEFES DEL MUNDO · {Diarios.Jefes.Count(j => Diarios.Hecho(c.JefesHoy, j.id))} de {Diarios.Jefes.Length} hoy",
                Diarios.Jefes, c.JefesHoy, "En la pestaña Eventos ves a qué hora sale cada uno."));
            p.Children.Add(hecho);
            var mas = new RejillaAdaptable { Columnas = 2 };
            mas.Children.Add(TarjetaLista($"COFRES DE MAPA · {Diarios.Cofres.Count(j => Diarios.Hecho(c.CofresMapaHoy, j.id))} de {Diarios.Cofres.Length} hoy",
                Diarios.Cofres, c.CofresMapaHoy, "El cofre «A elección del héroe» de cada mapa, una vez al día."));
            var maz = new StackPanel();
            int rutas = Diarios.Mazmorras.Sum(m => m.rutas.Count(r => Diarios.Hecho(c.MazmorrasHoy, r.id)));
            foreach (var (nombre, rs) in Diarios.Mazmorras)
                maz.Children.Add(Linea($"{(rs.All(r => Diarios.Hecho(c.MazmorrasHoy, r.id)) ? "✔" : "○")} {nombre}: " +
                    string.Join(" · ", rs.Select(r => (Diarios.Hecho(c.MazmorrasHoy, r.id) ? "✔ " : "") + r.nombre))));
            foreach (var x in Diarios.Desconocidos(c.MazmorrasHoy, Diarios.Mazmorras.SelectMany(m => m.rutas.Select(r => r.id)))) maz.Children.Add(Linea("✔ " + x));
            var inc = new StackPanel();
            int encuentros = Diarios.Incursiones.Sum(i => i.encuentros.Count(e => Diarios.Hecho(c.IncursionesSemana, e.id)));
            foreach (var (nombre, es) in Diarios.Incursiones)
                inc.Children.Add(Linea($"{(es.All(e => Diarios.Hecho(c.IncursionesSemana, e.id)) ? "✔" : "○")} {nombre} ({es.Count(e => Diarios.Hecho(c.IncursionesSemana, e.id))}/{es.Length}): " +
                    string.Join(" · ", es.Select(e => (Diarios.Hecho(c.IncursionesSemana, e.id) ? "✔ " : "") + e.nombre))));
            foreach (var x in Diarios.Desconocidos(c.IncursionesSemana, Diarios.Incursiones.SelectMany(i => i.encuentros.Select(e => e.id)))) inc.Children.Add(Linea("✔ " + x));
            // 1.2: lo que llevas para incursiones (monedas y kill proofs que piden los grupos)
            var botin = Diarios.RecompensasIncursion
                .Select(r => (r.nombre, n: r.moneda ? c.Cartera.FirstOrDefault(x => x.id == r.id).valor : c.Cantidad(r.id), r.moneda))
                .Where(r => r.n > 0 || r.nombre == "Esquirla de magnetita").ToList();
            if (!c.SinCartera || botin.Any(b => !b.moneda))
                inc.Children.Add(new TextBlock { Text = "Llevas: " + string.Join(" · ", botin.Where(b => !(b.moneda && c.SinCartera)).Select(b => $"{b.n:N0} {b.nombre}")) +
                    $". La magnetita tiene un límite de {Diarios.LimiteMagnetitaSemana:N0} por semana (la API no dice cuánta llevas esta semana). Conocimiento y adivinación son las pruebas (kill proof) que piden los grupos de incursión; las esencias, los de fractales con desafío.",
                    Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
            var dosMas = new StackPanel();
            dosMas.Children.Add(Tarjeta($"MAZMORRAS · {rutas} de {Textos.N(Diarios.TotalRutas, "ruta", "rutas")} hoy", maz));
            dosMas.Children.Add(Tarjeta($"INCURSIONES · {encuentros} de {Textos.N(Diarios.TotalEncuentros, "encuentro", "encuentros")} esta semana", inc));
            mas.Children.Add(dosMas);
            p.Children.Add(mas);

        }

        // Pendientes propios
        var lista = new StackPanel();
        foreach (var t in A.Pendientes.ToList())
        {
            var fila = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var borrar = new Button { Content = "✕", Padding = new Thickness(6, 0, 6, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), ToolTip = "Borrar este pendiente" };
            System.Windows.Automation.AutomationProperties.SetName(borrar, "Borrar pendiente: " + t.Texto);   // 0.9.17
            borrar.Click += (_, _) =>
            {
                int i = A.Pendientes.IndexOf(t);
                A.Pendientes.Remove(t); A.Guardar(); PintarHoy();
                OfrecerDeshacer($"Pendiente borrado: «{Datos.Privacidad.Texto(t.Texto)}»", () => { A.Pendientes.Insert(Math.Clamp(i, 0, A.Pendientes.Count), t); A.Guardar(); PintarHoy(); });   // 1.8
            };
            DockPanel.SetDock(borrar, Dock.Right);
            var chk = new CheckBox { Content = Datos.Privacidad.Texto(t.Texto), IsChecked = t.Hecho };   // 1.9: en directo, sin nombres de personaje
            chk.Click += (_, _) => { t.Hecho = chk.IsChecked == true; A.Guardar(); };
            fila.Children.Add(borrar); fila.Children.Add(chk);
            lista.Children.Add(fila);
        }
        // Lo que estás escribiendo sobrevive a que Hoy se repinte (cada 20 s y al leer la cuenta): antes se borraba a medias
        var nueva = new TextBox { Margin = new Thickness(0, 4, 8, 0), Text = _pendienteEscrito, ToolTip = "Escribe un pendiente y pulsa Intro" };
        System.Windows.Automation.AutomationProperties.SetName(nueva, "Nuevo pendiente");
        nueva.TextChanged += (_, _) => _pendienteEscrito = nueva.Text;
        nueva.GotKeyboardFocus += (_, _) => _pendienteConFoco = true;
        nueva.LostKeyboardFocus += (_, e) => { if (e.NewFocus is not null) _pendienteConFoco = false; };
        if (_pendienteConFoco) Dispatcher.BeginInvoke(() => { nueva.Focus(); nueva.CaretIndex = nueva.Text.Length; }, DispatcherPriority.Input);
        var anadir = new Button { Content = "Añadir", Margin = new Thickness(0, 4, 0, 0) };
        void Anadir() { if (nueva.Text.Trim().Length > 0) { A.Pendientes.Add(new Progreso.Pendiente { Texto = nueva.Text.Trim() }); _pendienteEscrito = ""; A.Guardar(); PintarHoy(); } }
        anadir.Click += (_, _) => Anadir();
        nueva.KeyDown += (_, e) => { if (e.Key == Key.Enter) Anadir(); };
        var filaNueva = new DockPanel();
        DockPanel.SetDock(anadir, Dock.Right);
        filaNueva.Children.Add(anadir); filaNueva.Children.Add(nueva);
        lista.Children.Add(filaNueva);
        var limpiar = new Button { Content = "Quitar los hechos", Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        limpiar.Click += (_, _) =>
        {
            int hechos = A.Pendientes.Count(x => x.Hecho);
            if (hechos == 0) { PieEstado.Text = "No hay pendientes marcados como hechos."; return; }
            if (MessageBox.Show(this, $"¿Quitar {Textos.N(hechos, "pendiente hecho", "pendientes hechos")} de la lista?", "Alfa Wars", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            var quitados = A.Pendientes.Select((x, i) => (x, i)).Where(t => t.x.Hecho).ToList();
            A.Pendientes.RemoveAll(x => x.Hecho); A.Guardar(); PintarHoy();
            if (quitados.Count > 0)
                OfrecerDeshacer(quitados.Count == 1 ? "Quitado 1 pendiente hecho" : $"Quitados {quitados.Count} pendientes hechos", () =>
                {
                    // Solo los quitados, en su sitio (sin pisar lo que añadiste o borraste después)
                    foreach (var (x, i) in quitados) if (!A.Pendientes.Contains(x)) A.Pendientes.Insert(Math.Clamp(i, 0, A.Pendientes.Count), x);
                    A.Guardar(); PintarHoy();
                });   // 1.8
        };
        lista.Children.Add(limpiar);
        p.Children.Add(Tarjeta("MIS PENDIENTES", lista));
        // 1.8: el botón de desplegar, con las plegadas de Hoy
        var deHoy = (_clavesPintadas ?? new()).Where(A.TarjetasPlegadas.Contains).ToList();
        _clavesPintadas = null;
        if (deHoy.Count > 0)
        {
            desplegar.Content = $"▾ Desplegar {Textos.N(deHoy.Count, "tarjeta plegada", "tarjetas plegadas")}";
            desplegar.Visibility = Visibility.Visible;
            desplegar.Click += (_, _) => { foreach (var k in deHoy) A.TarjetasPlegadas.Remove(k); A.Guardar(); PintarHoy(); };
        }
    }

    /// <summary>Lista con lo hecho (✔) y lo que falta (○); lo hecho que no está en la lista se añade con el nombre de la API.</summary>
    private Border TarjetaLista(string titulo, (string id, string nombre)[] todos, string[] hechos, string pie)
    {
        var s = new StackPanel();
        var rejilla = new RejillaAdaptable { Columnas = 2 };
        foreach (var (id, nombre) in todos.OrderBy(t => Diarios.Hecho(hechos, t.id) ? 1 : 0))
        {
            bool h = Diarios.Hecho(hechos, id);
            rejilla.Children.Add(new TextBlock { Text = (h ? "✔ " : "○ ") + nombre, Foreground = (Brush)FindResource(h ? "Acento" : "Texto"), Margin = new Thickness(0, 0, 8, 4), TextTrimming = TextTrimming.CharacterEllipsis });
        }
        foreach (var x in Diarios.Desconocidos(hechos, todos.Select(t => t.id)))
            rejilla.Children.Add(new TextBlock { Text = "✔ " + x, Foreground = (Brush)FindResource("Acento"), Margin = new Thickness(0, 0, 8, 4) });
        s.Children.Add(rejilla);
        s.Children.Add(new TextBlock { Text = pie, Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap });
        return Tarjeta(titulo, s);
    }

    /// <summary>Tienda de la Bóveda: tu aclamación, lo que da más oro por aclamación y las destacadas que te quedan.</summary>
    private Border TarjetaTienda(DatosCuenta c)
    {
        var s = new StackPanel();
        int aclamacion = c.Cartera.FirstOrDefault(x => x.id == 63).valor;
        var cat = Estado.Catalogo;
        var abiertas = c.TiendaBoveda.Where(o => o.Limite is int && o.Quedan > 0).ToList();   // antes contaba las sin límite y nunca llegaba a 0
        s.Children.Add(new TextBlock { Text = (c.SinCartera ? "Tu clave no tiene el permiso «wallet»: no se ve tu aclamación" : $"Tienes {aclamacion:N0} de aclamación astral") + $" · te quedan {Textos.N(abiertas.Count(o => o.Tipo != "Legacy"), "oferta", "ofertas")} de esta temporada por comprar (y {abiertas.Count(o => o.Tipo == "Legacy")} de temporadas anteriores)",
            FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        var dos = new RejillaAdaptable { Columnas = 2 };
        var oro = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        oro.Children.Add(new TextBlock { Text = "PARA SACAR ORO (POR CADA PUNTO DE ACLAMACIÓN)", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 6) });
        var calculando = Linea("Consultando precios…");
        oro.Children.Add(calculando);
        if (cat is not null)
            _ = Comercio.TiendaBoveda.ParaOro(cat, c.TiendaBoveda).ContinueWith(t => Dispatcher.Invoke(() =>
            {
                oro.Children.Remove(calculando);
                if (!t.IsCompletedSuccessfully || t.Result.Count == 0) { oro.Children.Add(Linea("Ahora mismo nada de la tienda se puede convertir en oro.")); return; }
                foreach (var x in t.Result.Take(5))
                    oro.Children.Add(FilaDoble($"{x.Objeto?.Nombre ?? "Objeto " + x.Oferta.Objeto}{(x.Oferta.Cantidad > 1 ? $" ×{x.Oferta.Cantidad}" : "")} · {x.Oferta.Coste} de aclamación · {x.Como}"
                        + (x.Oferta.Limite is int ? $" · quedan {x.Oferta.Quedan}" : ""), $"{GeneradorRuta.Moneda((long)Math.Round(x.OroPorAclamacion))}"));
                var mejor = t.Result[0];
                int veces = Math.Min(mejor.Oferta.Quedan, aclamacion / Math.Max(1, mejor.Oferta.Coste));
                if (veces > 0) oro.Children.Add(new TextBlock { Text = $"Con tu aclamación podrías comprar {veces} × {mejor.Objeto?.Nombre}: ~{GeneradorRuta.Moneda(mejor.OroPorCompra * veces)}.",
                    Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
            }));
        dos.Children.Add(oro);
        var dest = new StackPanel();
        dest.Children.Add(new TextBlock { Text = "DESTACADAS DE ESTA TEMPORADA", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 6) });
        foreach (var o in c.TiendaBoveda.Where(o => o.Tipo == "Featured"))
            dest.Children.Add(Linea($"{(o.Quedan > 0 ? "○" : "✔")} {cat?.Buscar(o.Objeto)?.Nombre ?? "Objeto " + o.Objeto} · {o.Coste} de aclamación" + (o.Limite is int l ? $" · {o.Compradas}/{l}" : "")));
        dos.Children.Add(dest);
        s.Children.Add(dos);
        return Tarjeta("TIENDA DE LA BÓVEDA DEL BRUJO", s);
    }

    /// <summary>
    /// 1.2: la temporada de la Bóveda: cuándo acaba, la aclamación que aún puedes ganar y si te alcanza para lo que te queda por comprar.
    /// La fecha se pide a la API (pública) y la tarjeta se rellena al llegar.
    /// </summary>
    private Border TarjetaTemporada(DatosCuenta c)
    {
        var s = new StackPanel();
        var esperando = Linea("Consultando cuándo acaba la temporada…");
        s.Children.Add(esperando);
        _ = Api.ClienteGw2.Temporada().ContinueWith(t => Dispatcher.Invoke(() =>
        {
          try
          {
            s.Children.Remove(esperando);
            if (!t.IsCompletedSuccessfully || t.Result is not { } temp || TemporadaBoveda.Calcular(DateTime.UtcNow, temp.fin, c) is not { } plan)
            { s.Children.Add(Linea("No se pudo leer la temporada de la API ahora mismo (o acaba de terminar: vuelve a mirar en un rato).")); return; }
            var fin = temp.fin.ToLocalTime();
            s.Children.Add(new TextBlock { Text = $"Acaba el {fin.ToString("dddd d 'de' MMMM, HH:mm", Textos.Es)} (faltan {Textos.N(plan.Dias, "día", "días")})" + (temp.titulo != "" ? $" · «{temp.titulo}»" : ""),
                FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
            if (c.SinCartera) s.Children.Add(Linea("Tu clave no tiene el permiso «wallet»: se cuenta como si no tuvieras aclamación."));
            s.Children.Add(FilaDoble("Tienes", $"{plan.Tienes:N0}"));
            s.Children.Add(FilaDoble($"Aún puedes ganar (lo de hoy y esta semana sin reclamar, {Textos.N(plan.Diarias, "diaria", "diarias")} y {Textos.N(plan.Semanales, "semanal", "semanales")} más y las especiales)", $"≈ {plan.PorGanar:N0}",
                "Con lo que dan las tareas de hoy y de esta semana; las de otros días pueden dar algo distinto."));
            s.Children.Add(FilaDoble($"Lo que te queda por comprar de esta temporada ({Textos.N(plan.PorComprar.Count, "oferta", "ofertas")})", $"{plan.CosteQueda:N0}"));
            s.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 6), FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource(plan.Faltan == 0 ? "Acento" : "Oro"),
                Text = plan.CosteQueda == 0 ? "✔ Ya compraste todo lo de esta temporada con límite."
                    : plan.Faltan == 0 ? "✔ Te alcanza para comprarlo todo si haces las tareas que quedan."
                    : $"No te alcanza para todo: te faltarían ≈ {plan.Faltan:N0}. Compra primero lo que más quieras de la lista." });
            if (plan.Tienes >= TemporadaBoveda.Tope * 9 / 10)
                s.Children.Add(new TextBlock { Text = $"⚠ Estás cerca del tope de {TemporadaBoveda.Tope:N0} de aclamación: por encima no se acumula. Gasta antes de reclamar más.",
                    Foreground = Textos.Pincel("#E0B04B"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
            if (plan.PorComprar.Count > 0)
            {
                s.Children.Add(new TextBlock { Text = "ANTES DE QUE CAMBIE LA TIENDA", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 4, 0, 6) });
                foreach (var o in plan.PorComprar.Take(8))
                    s.Children.Add(FilaDoble($"{(o.Tipo == "Featured" ? "★ " : "")}{Estado.Catalogo?.Buscar(o.Objeto)?.Nombre ?? "Objeto " + o.Objeto}{(o.Cantidad > 1 ? $" ×{o.Cantidad}" : "")} · quedan {o.Quedan}",
                        $"{o.Coste * o.Quedan:N0}"));
                if (plan.PorComprar.Count > 8) s.Children.Add(Linea($"…y {plan.PorComprar.Count - 8} más."));
            }
            s.Children.Add(new TextBlock { Text = "★ destacada. Al cambiar de temporada la tienda se renueva: las destacadas se van (algunas vuelven luego en «Legado») y los límites de compra vuelven a empezar.",
                Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
          }
          catch (Exception ex) { Registro.Escribir("Temporada de la Bóveda: " + ex.Message); s.Children.Clear(); s.Children.Add(Linea("No se pudo calcular el plan de la temporada.")); }
        }));
        return Tarjeta("TEMPORADA DE LA BÓVEDA", s);
    }

    /// <summary>0.9.17: el modo como lo llama el juego en español (la API da «PvE», «PvP», «WvW»).</summary>
    internal static string Modo(string pista) => pista switch { "PvE" => "JcE", "PvP" => "JcJ", "WvW" => "McM", _ => pista };

    private Border TarjetaBoveda(string titulo, Boveda? b)
    {
        var s = new StackPanel();
        // 0.9.12: con el permiso, es que aún no se ha leído desde el reinicio (antes siempre culpaba al permiso)
        if (b is null) { s.Children.Add(Linea(Estado.Cuenta?.PermisosClave.Contains("progression") == true
            ? "Aún no hay datos de la Bóveda desde el último reinicio: se actualiza con la próxima lectura de tu cuenta (o pulsa F5)."
            : "La API no devolvió la Bóveda del Brujo. Comprueba que tu clave tenga el permiso «progression» (Ajustes → Diagnóstico → Probar la conexión).")); return Tarjeta(titulo, s); }
        s.Children.Add(new TextBlock { Text = $"{b.MetaActual} de {Textos.N(b.MetaTotal, "tarea", "tareas")}" + (b.MetaReclamada ? " · premio reclamado ✔" : ""), FontSize = 14, FontWeight = FontWeights.SemiBold });
        s.Children.Add(new ProgressBar { Maximum = b.MetaTotal, Value = b.MetaActual, Margin = new Thickness(0, 6, 0, 10) });
        foreach (var t in b.Tareas)
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            // 0.9.17: hecha pero sin reclamar no es lo mismo que reclamada (en el juego hay que reclamarla para cobrar la aclamación)
            var der = new TextBlock { Text = t.Reclamada ? "✔" : t.Actual >= t.Total ? "¡Reclámala!" : $"{t.Actual}/{t.Total}", Foreground = (Brush)FindResource(t.Reclamada || t.Actual >= t.Total ? "Acento" : "Tenue"), FontWeight = !t.Reclamada && t.Actual >= t.Total ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(8, 0, 0, 0) };
            DockPanel.SetDock(der, Dock.Right);
            f.Children.Add(der);
            var izq = new StackPanel();
            izq.Children.Add(new TextBlock { Text = t.Titulo, TextWrapping = TextWrapping.Wrap });
            izq.Children.Add(new TextBlock { Text = $"{Modo(t.Pista)} · {t.Aclamacion} de aclamación astral", FontSize = 11, Foreground = (Brush)FindResource("Tenue") });
            izq.Children.Add(new ProgressBar { Maximum = Math.Max(1, t.Total), Value = t.Actual, Height = 3, Margin = new Thickness(0, 3, 0, 0) });
            f.Children.Add(izq);
            s.Children.Add(f);
        }
        s.Children.Add(new TextBlock { Text = "Haz las tareas, reclama la aclamación astral en la Bóveda del Brujo del juego y cámbiala en su tienda.", Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        return Tarjeta(titulo, s);
    }

    /// <summary>
    /// 0.9.4: las tareas especiales de la temporada (antes no salían en ningún sitio). Son muchas: las que te faltan, las más avanzadas
    /// primero, y las hechas solo se cuentan.
    /// </summary>
    private Border TarjetaEspecial(Boveda b)
    {
        var s = new StackPanel();
        var quedan = b.Tareas.Where(t => !t.Reclamada && t.Actual < t.Total).OrderByDescending(t => t.Actual / (double)Math.Max(1, t.Total)).ThenByDescending(t => t.Aclamacion).ToList();
        var porReclamar = b.Tareas.Count(t => !t.Reclamada && t.Actual >= t.Total);
        s.Children.Add(new TextBlock { Text = $"{b.MetaActual} de {Textos.N(b.MetaTotal, "tarea", "tareas")} · te quedan {quedan.Sum(t => t.Aclamacion):N0} de aclamación por ganar", FontSize = 14, FontWeight = FontWeights.SemiBold });
        s.Children.Add(new ProgressBar { Maximum = Math.Max(1, b.MetaTotal), Value = b.MetaActual, Margin = new Thickness(0, 6, 0, 6) });
        s.Children.Add(Linea("No se reinician cada semana: duran toda la temporada." + (porReclamar > 0 ? $" Tienes {Textos.N(porReclamar, "tarea hecha", "tareas hechas")} sin reclamar en el juego." : "")));
        var rejilla = new RejillaAdaptable { Columnas = 2, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var t in quedan.Take(12))
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 12, 7) };
            var der = new TextBlock { Text = $"{t.Actual}/{t.Total}", Foreground = (Brush)FindResource("Tenue"), Margin = new Thickness(8, 0, 0, 0) };
            DockPanel.SetDock(der, Dock.Right);
            f.Children.Add(der);
            var izq = new StackPanel();
            izq.Children.Add(new TextBlock { Text = t.Titulo, TextWrapping = TextWrapping.Wrap });
            izq.Children.Add(new TextBlock { Text = $"{Modo(t.Pista)} · {t.Aclamacion} de aclamación astral", FontSize = 11, Foreground = (Brush)FindResource("Tenue") });
            izq.Children.Add(new ProgressBar { Maximum = Math.Max(1, t.Total), Value = t.Actual, Height = 3, Margin = new Thickness(0, 3, 0, 0) });
            f.Children.Add(izq);
            rejilla.Children.Add(f);
        }
        s.Children.Add(rejilla);
        if (quedan.Count > 12) s.Children.Add(Linea($"y {Textos.N(quedan.Count - 12, "tarea más", "tareas más")} (en el panel de la Bóveda del juego)."));
        return Tarjeta("BÓVEDA DEL BRUJO · ESPECIAL DE LA TEMPORADA", s);
    }

    // ---------------- cuenta ----------------

    private TextBox? _buscarDonde;
    private bool _dondeConFoco;
    private StackPanel? _resultadosDonde;

    private void PintarCuenta()
    {
        _cuentaPintada = Estado.Cuenta; _cuentaPintadaCat = Estado.Catalogo;
        var p = CuentaContenido;
        var textoDonde = _buscarDonde?.Text ?? "";
        p.Children.Clear();
        var c = Estado.Cuenta;
        if (c is null) { p.Children.Add(AvisoClave("Conecta tu clave de API para ver tu cuenta: cartera, colección, personajes, maestrías y Bazar.")); return; }

        // A la clave le faltan permisos: qué partes no funcionan
        if (c.PermisosClave.Length > 0 && Permisos.Faltan(c.PermisosClave) is { Count: > 0 } faltan)
            p.Children.Add(Aviso("A tu clave de API le faltan permisos, y sin ellos no verás: " + string.Join("; ", faltan.Select(f => $"{f.permiso} ({f.para})")) +
                ". Crea otra clave con todos en account.arena.net/applications y pégala con 🔑."));
        var cifras = new RejillaAdaptable { Columnas = 5 };
        cifras.Children.Add(Cifra("CUENTA", Textos.Cuenta(c.Cuenta), c.Creada == default ? "" : $"desde {c.Creada:dd/MM/yyyy}", "#8BE04E"));
        cifras.Children.Add(Cifra("HORAS DE JUEGO", c.HorasJugadas.ToString("N0"), $"{Textos.N(c.Personajes.Count, "personaje", "personajes")}", "#62A4DA"));
        cifras.Children.Add(Cifra("FRACTALES", c.NivelFractales.ToString(), "nivel de dominio", "#B57BFF"));
        cifras.Children.Add(Cifra("MUNDO CONTRA MUNDO", c.RangoWvw.ToString("N0"), "rango", "#E0674B"));
        bool verArmeria = c.PermisosClave.Contains("inventories") && c.PermisosClave.Contains("unlocks");
        cifras.Children.Add(Cifra("LEGENDARIAS", verArmeria ? Datos.Armeria.Cuantas(c).ToString() : "—", verArmeria ? "en la armería legendaria" : "tu clave no tiene los permisos «inventories» y «unlocks»", "#E0B04B"));
        p.Children.Add(cifras);

        var exp = new WrapPanel();
        foreach (var x in c.Expansiones.Where(x => x != "PlayForFree")) exp.Children.Add(Chip.Crear(Textos.Expansiones.GetValueOrDefault(x, x), "#8BE04E"));
        p.Children.Add(Tarjeta("EXPANSIONES", exp));

        var cartera = new WrapPanel();
        p.Children.Add(Tarjeta("CARTERA", cartera));

        var coleccion = new StackPanel();
        coleccion.Children.Add(Linea("Leyendo lo que tienes desbloqueado…"));
        p.Children.Add(Tarjeta("TU COLECCIÓN", coleccion));
        _ = PintarColeccion(coleccion, c);
        _ = PintarCartera(cartera, c);

        var pjs = new RejillaAdaptable { Columnas = 4 };
        foreach (var pj in c.Personajes.OrderByDescending(x => x.Horas))
        {
            var col = Textos.ColorProfesion(pj.Profesion);
            var s = new StackPanel();
            s.Children.Add(new TextBlock { Text = Datos.Privacidad.Texto(pj.Nombre), FontSize = 15, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            s.Children.Add(new TextBlock { Text = $"{Textos.Profesion(pj.Profesion)} · {Textos.Razas.GetValueOrDefault(pj.Raza, pj.Raza)} · nivel {pj.Nivel}", Foreground = Textos.Pincel(col), FontSize = 12, TextWrapping = TextWrapping.Wrap });
            s.Children.Add(new TextBlock { Text = $"{pj.Horas:N0} h jugadas" + (_valoracion?.PorLugar.TryGetValue(pj.Nombre, out var vp) == true ? $" · lleva ≈ {GeneradorRuta.Moneda(vp)}" : ""),
                Foreground = (Brush)FindResource("Tenue"), FontSize = 11, Margin = new Thickness(0, 2, 0, 6) });
            // Primero las dos activas; las inactivas se dicen tal cual (antes llevaban un «·» suelto que parecía un fallo)
            foreach (var d in pj.Disciplinas.OrderByDescending(d => d.Activa).ThenByDescending(d => d.Nivel))
                s.Children.Add(new TextBlock { Text = (d.Activa ? "⚒ " : "    ") + Textos.Disciplinas.GetValueOrDefault(d.Nombre, d.Nombre) + (d.Nivel > 0 ? $" {d.Nivel}" : " (sin subir)") + (d.Activa ? "" : " (inactiva)"),
                    FontSize = 11, Foreground = (Brush)FindResource(d.Activa ? "Texto" : "Tenue") });
            var tarjetaPj = new Border { Style = (Style)FindResource("TarjetaAlfa"), BorderBrush = Textos.Pincel(col), BorderThickness = new Thickness(0, 3, 0, 0), Child = s,
                Cursor = Cursors.Hand, ToolTip = "Ver su equipo y su build" };
            var nombrePj = pj.Nombre;
            pjs.Children.Add(Clic.Boton(tarjetaPj, () => AbrirPersonaje(nombrePj), Datos.Privacidad.Texto(pj.Nombre) + ": ver su equipo y su build"));
        }
        p.Children.Add(Titulo("PERSONAJES"));
        p.Children.Add(pjs);

        p.Children.Add(TarjetaMaestrias(c));   // 2.1: lo que llevas de cada expansión y para qué te llegan los puntos
        p.Children.Add(TarjetaArmeria(c));     // 2.2: los huecos de tu armería legendaria y la legendaria que tienes más cerca

        var baz = new StackPanel();
        baz.Children.Add(Linea(c.BazarOroPorRecoger > 0 ? $"Oro por recoger: {GeneradorRuta.Moneda(c.BazarOroPorRecoger)}" : "Oro por recoger: nada"));
        baz.Children.Add(Linea($"Objetos por recoger: {c.BazarObjetosPorRecoger}"));
        // La lectura rápida de la cuenta pide una sola página (200): con 200 justas puede haber más (antes decía «200» a secas)
        static string Hasta200(int n) => n >= 200 ? "200 o más (el detalle completo, en Oro → Tus órdenes)" : n.ToString();
        baz.Children.Add(Linea($"Órdenes de compra activas: {Hasta200(c.BazarCompras)}"));
        baz.Children.Add(Linea($"Objetos a la venta: {Hasta200(c.BazarVentas)}"));
        var valor = new TextBlock { Foreground = (Brush)FindResource("Oro"), Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap };
        var calc = new Button { Content = "◉ Calcular el valor de tus objetos", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
        calc.Click += async (_, _) =>
        {
            calc.IsEnabled = false; valor.Text = "Consultando precios…";
            // El mismo cálculo que la pestaña Oro: precio que de verdad se paga, con la comisión y sin lo que llevas puesto
            // (antes, un saco de cuero que alguien pide a 1.473 o contaba a ese precio por cada bolsa puesta)
            _valoracion = await Comercio.Analisis.Valorar();
            valor.Text = _valoracion is { } v
                ? $"Lo que tienes y se puede vender: ~{GeneradorRuta.Moneda(v.Rapido)} si lo vendes ya, o ~{GeneradorRuta.Moneda(v.Venta)} poniéndolo a la venta (ya sin el 15 %). No cuenta lo que llevas puesto. Más detalle en la pestaña Oro."
                : Estado.Catalogo is null ? "Para valorar tus objetos hace falta la enciclopedia: descárgala en Inicio."
                : "No se pudieron consultar los precios del Bazar (¿sin conexión?). Prueba otra vez en un rato.";
            calc.IsEnabled = true;
        };
        baz.Children.Add(calc); baz.Children.Add(valor);
        p.Children.Add(Tarjeta("BAZAR", baz));

        var donde = new StackPanel();
        _buscarDonde = new TextBox { Text = textoDonde };
        // 0.9.13: si estabas escribiendo, sigues (antes, al llegar una lectura de la cuenta, las teclas siguientes se perdían)
        var cajaDonde = _buscarDonde;
        cajaDonde.GotKeyboardFocus += (_, _) => _dondeConFoco = true;
        cajaDonde.LostKeyboardFocus += (_, e) => { if (e.NewFocus is not null) _dondeConFoco = false; };
        if (_dondeConFoco) Dispatcher.BeginInvoke(() => { cajaDonde.Focus(); cajaDonde.CaretIndex = cajaDonde.Text.Length; }, DispatcherPriority.Input);
        _resultadosDonde = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        _buscarDonde.TextChanged += (_, _) => Luego("donde", BuscarDonde);   // 74.000 objetos: se busca al dejar de escribir
        donde.Children.Add(new TextBlock { Text = "Escribe el nombre de un objeto (en español o inglés, con erratas o pegando su código de chat) y te digo en qué personaje, banco o almacén está.", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 6) });
        donde.Children.Add(_buscarDonde);
        donde.Children.Add(_resultadosDonde);
        p.Children.Add(Tarjeta("¿DÓNDE LO TENGO?", donde));
        p.Children.Add(TarjetaProgreso());   // 1.7
        if (TarjetaLogrados() is { } logrados) p.Children.Add(logrados);
        if (TarjetaPilas(c) is { } pilas) p.Children.Add(pilas);   // 1.3
        p.Children.Add(TarjetaJcJ(c));
        BuscarDonde();
        IrATarjetaCuenta();   // 2.1: si el plan o Ctrl+K pidieron una tarjeta de Cuenta
    }

    /// <summary>Lo que tienes desbloqueado (aspectos, minis, tintes…) y lo que puedes desbloquear ya con objetos que tienes.</summary>
    private async Task PintarColeccion(StackPanel s, DatosCuenta c)
    {
        if (AlmacenClave.Cargar() is not { } clave) return;
        List<CategoriaDesbloqueo> cats;
        try { cats = await Desbloqueos.Leer(clave); }
        catch (Exception ex) { s.Children.Clear(); s.Children.Add(Linea("No se pudo leer: " + Textos.Error(ex))); Api.Registro.Escribir("Colección: " + ex.Message); return; }
        s.Children.Clear();
        // Con el permiso, que no haya nada es que la API no respondió (antes siempre culpaba a la clave)
        if (cats.Count == 0)
        {
            s.Children.Add(Linea(c.PermisosClave.Contains("unlocks") ? "No se pudo leer tu colección ahora (la API no responde). Se reintenta al volver a esta pestaña."
                : "Tu clave de API necesita el permiso «unlocks» para ver lo que tienes desbloqueado."));
            return;
        }
        var rejilla = new RejillaAdaptable { Columnas = 3 };
        foreach (var k in cats)
        {
            var f = new StackPanel { Margin = new Thickness(0, 0, 12, 10) };
            var cab = new DockPanel();
            var cifra = new TextBlock { Text = $"{k.Tienes:N0} / {k.Total:N0}", Foreground = (Brush)FindResource(k.Tienes >= k.Total && k.Total > 0 ? "Acento" : "Tenue") };
            DockPanel.SetDock(cifra, Dock.Right);
            cab.Children.Add(cifra);
            cab.Children.Add(new TextBlock { Text = k.Nombre + (k.Tienes >= k.Total && k.Total > 0 ? " ✔" : "") });
            f.Children.Add(cab);
            f.Children.Add(new ProgressBar { Maximum = Math.Max(1, k.Total), Value = k.Tienes, Height = 4, Margin = new Thickness(0, 3, 0, 0) });
            rejilla.Children.Add(f);
        }
        s.Children.Add(rejilla);
        s.Children.Add(new TextBlock { Text = (Desbloqueos.DeLaCopia is DateTime dc ? $"⚠ La API no responde: es lo que se leyó el {dc:dd/MM HH:mm}. " : "")
            + "Totales de la API: incluyen algunos que ya no se pueden conseguir.", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap });

        // Lo que puedes desbloquear ya con objetos que tienes
        var detalles = await Personajes.Fichas.Detalles("items", c.Objetos.Keys);
        var ya = Desbloqueos.QueDesbloquear(c, detalles, Desbloqueos.Tuyos("account/skins"), Desbloqueos.Tuyos("account/minis"), Desbloqueos.Tuyos("account/dyes"));
        s.Children.Add(new TextBlock { Text = ya.Count == 0 ? "No tienes objetos que desbloqueen algo nuevo." : $"PUEDES DESBLOQUEAR YA ({ya.Count}) CON LO QUE TIENES",
            Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 8, 0, 6) });
        foreach (var x in ya.Take(40))
            s.Children.Add(FilaObjeto(x.Objeto, x.Nombre, $"{x.Que} · {x.Donde}", ""));

        // Lo que te falta y se compra barato en el Bazar (miles de precios: solo si lo pides)
        var baratos = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        var boton = new Button { Content = "◉ ¿Qué me falta que pueda comprar barato?", HorizontalAlignment = HorizontalAlignment.Left };
        boton.Click += async (_, _) =>
        {
            boton.IsEnabled = false;
            baratos.Children.Clear();
            var estado = Linea("Consultando precios del Bazar…");
            baratos.Children.Add(estado);
            var tablas = new Dictionary<string, Dictionary<int, int[]>>(Desbloqueos.Comerciables());
            // Novedades y carteros: la API dice qué objeto da cada uno
            try { tablas["novedades"] = await Desbloqueos.TablaDeLaApi("novelties", "unlock_item"); tablas["carteros"] = await Desbloqueos.TablaDeLaApi("mailcarriers", "unlock_items"); }
            catch (Exception ex) { Registro.Escribir("Novedades y carteros: " + ex.Message); }
            var grupos = new[] { ("aspectos", "ASPECTOS", "account/skins"), ("minis", "MINIS", "account/minis"), ("tintes", "TINTES", "account/dyes"),
                                 ("novedades", "NOVEDADES", "account/novelties"), ("carteros", "CARTEROS", "account/mailcarriers") };
            // Solo las categorías que se pudieron leer: sin saber qué tienes, «te falta» sería falso
            var sinLeer = grupos.Where(g => !Desbloqueos.SeSabe(g.Item3)).Select(g => g.Item2.ToLowerInvariant()).ToList();
            grupos = grupos.Where(g => Desbloqueos.SeSabe(g.Item3)).ToArray();
            var ids = grupos.SelectMany(g => tablas.GetValueOrDefault(g.Item1)?.Where(kv => !Desbloqueos.Tuyos(g.Item3).Contains(kv.Key)).SelectMany(kv => kv.Value) ?? Enumerable.Empty<int>()).Distinct().ToList();
            var precios = (await Comercio.Bazar.Precios(ids, new Progress<double>(x => estado.Text = $"Consultando precios del Bazar… {x:P0}")))
                .Where(kv => kv.Value.Venta > 0).ToDictionary(kv => kv.Key, kv => kv.Value.Venta);
            baratos.Children.Clear();
            var dos = new RejillaAdaptable { Columnas = 3 };
            foreach (var (clave, titulo, ruta) in grupos.Where(g => tablas.ContainsKey(g.Item1)))
            {
                var lista = Desbloqueos.MasBaratos(clave, tablas.GetValueOrDefault(clave) ?? new(), Desbloqueos.Tuyos(ruta), precios);
                var col = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
                var diez = lista.Take(10).ToList();
                col.Children.Add(new TextBlock { Text = $"{titulo} QUE TE FALTAN ({lista.Count:N0} en el Bazar)", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 6) });
                foreach (var b in diez)
                    col.Children.Add(FilaObjeto(b.Objeto, Estado.Catalogo?.Buscar(b.Objeto)?.Nombre ?? $"Objeto {b.Objeto}", "cómpralo en el Bazar", GeneradorRuta.Moneda(b.Precio)));
                if (diez.Count > 0)
                    col.Children.Add(new TextBlock { Text = $"Los {diez.Count} más baratos: {GeneradorRuta.Moneda(diez.Sum(b => (long)b.Precio))} en total" + (lista.Count >= 50 ? $" · los 50 más baratos: {GeneradorRuta.Moneda(lista.Take(50).Sum(b => (long)b.Precio))}" : ""),
                        Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
                dos.Children.Add(col);
            }
            baratos.Children.Add(dos);
            if (sinLeer.Count > 0) baratos.Children.Add(Linea($"⚠ No se pudo leer lo que tienes de: {string.Join(", ", sinLeer)}. Vuelve a probar en un rato."));
            boton.IsEnabled = true;
        };
        s.Children.Add(boton);
        s.Children.Add(baratos);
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
            s.Children.Add(new TextBlock { Text = id == 1 ? "" : " " + (m?.Nombre ?? $"moneda {id}"), VerticalAlignment = VerticalAlignment.Center, Foreground = (Brush)FindResource("Tenue"), FontSize = 11 });
            w.Children.Add(s);
        }
    }

    private Catalogo? _ordenadosDe;
    private Objeto[] _ordenados = Array.Empty<Objeto>();

    /// <summary>
    /// Los objetos ya ordenados (legendarios primero, luego por nombre), una vez por enciclopedia. Antes, con el buscador vacío,
    /// cada cambio de filtro volvía a ordenar los 74.000 objetos (~100–200 ms); ahora se filtra la lista ya ordenada y se para en 400.
    /// </summary>
    private Objeto[] Ordenados(Catalogo cat)
    {
        if (!ReferenceEquals(_ordenadosDe, cat))
        {
            _ordenados = cat.Objetos.Where(o => o.Nombre.Length > 0).OrderByDescending(o => o.Rareza == "Legendary").ThenBy(o => o.Nombre).ToArray();
            _ordenadosDe = cat;
        }
        return _ordenados;
    }

    private DatosCuenta? _cuentaPintada;
    private Catalogo? _cuentaPintadaCat;

    private string _pendienteEscrito = "";
    private bool _pendienteConFoco;

    private void BuscarDonde()
    {
        if (_resultadosDonde is null || _buscarDonde is null) return;
        _resultadosDonde.Children.Clear();
        var c = Estado.Cuenta; var cat = Estado.Catalogo;
        var t = _buscarDonde.Text.Trim();
        if (cat is null && t.Length >= 2) { _resultadosDonde.Children.Add(Linea("Descarga la enciclopedia (Inicio) para buscar entre tus objetos.")); return; }
        if (c is null || cat is null || t.Length < 2) return;
        // El mismo buscador que la Enciclopedia (erratas, palabras en cualquier orden, inglés, códigos de chat y números),
        // solo entre lo que tienes. Mientras se prepara, se busca el trozo de nombre como antes.
        var cmp = CultureInfo.InvariantCulture.CompareInfo;
        var ids = BuscadorListo() is { } b
            ? b.Buscar(t, o => c.Ubicaciones.ContainsKey(o.Id), 25).resultados.Select(h => h.Objeto.Id)
            : c.Ubicaciones.Keys.Where(id => cat.Buscar(id) is { } o && cmp.IndexOf(o.Nombre, t, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).Take(25);
        var encontrados = ids.Select(id => (id, lugares: c.Ubicaciones[id], o: cat.Buscar(id))).Where(x => x.o is not null);
        foreach (var (id, lugares, o) in encontrados)
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 6), Cursor = Cursors.Hand, Background = Brushes.Transparent };
            var img = new Image { Source = Imagen(o!.Icono), Width = 24, Height = 24, Margin = new Thickness(0, 0, 8, 0) };
            DockPanel.SetDock(img, Dock.Left);
            f.Children.Add(img);
            f.Children.Add(new TextBlock { Text = $"{o.Nombre}  —  " + Datos.Privacidad.Texto(string.Join(" · ", lugares.Select(l => $"{l.lugar} ×{l.n:N0}"))), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
            _resultadosDonde.Children.Add(Clic.Boton(f, () => AbrirFicha(id), Datos.Privacidad.Texto($"{o.Nombre}: " + string.Join(", ", lugares.Select(l => $"{l.lugar} {l.n:N0}"))) + ". Abrir su ficha"));
        }
        if (_resultadosDonde.Children.Count == 0) _resultadosDonde.Children.Add(Linea(Estado.Cuenta is { SinInventario: true }
            ? "Tu clave no tiene el permiso «inventories»: no se puede saber dónde tienes las cosas (Ajustes → 🔑 Clave de API)."
            : "No tienes nada con ese nombre."));
    }

    // ---------------- piezas visuales ----------------

    private Border Cifra(string etiqueta, string valor, string sub, string color, Origen? origen = null, DateTime? fecha = null)
    {
        var s = new StackPanel();
        s.Children.Add(new TextBlock { Text = etiqueta, Style = (Style)FindResource("Etiqueta"), Foreground = Textos.Pincel(color) });
        s.Children.Add(new TextBlock { Text = valor, Style = (Style)FindResource("Cifra"), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 4, 0, 0) });
        s.Children.Add(new TextBlock { Text = sub, Style = (Style)FindResource("TextoTenue") });
        if (origen is { } de) s.Children.Add(MarcaOrigen.Crear(de, fecha));   // 3.8
        return new Border { Style = (Style)FindResource("TarjetaAlfa"), BorderBrush = Textos.Pincel(color), BorderThickness = new Thickness(0, 2, 0, 0), Child = s };
    }

    /// <summary>La clave de una tarjeta para recordar si está plegada: su título sin las cifras («JEFES DEL MUNDO · 3 de 15» → «JEFES DEL MUNDO»).</summary>
    internal static string ClaveTarjeta(string titulo) =>
        System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(titulo, @"\s*(·\s*\d.*|\(.*)$", "").Trim(), @"\d+", "#");   // 1.9: «PRÓXIMAS 3 H» y «PRÓXIMAS 6 H» son la misma

    /// <summary>
    /// Una tarjeta con su título. 1.8: se pliega y despliega con un clic en el título (o Intro/Espacio con el foco en él) y se recuerda:
    /// así quitas de en medio lo que no usas (un jugador de McM no necesita las incursiones, y al revés).
    /// </summary>
    private Border Tarjeta(string titulo, UIElement contenido)
    {
        var s = new StackPanel();
        var clave = ClaveTarjeta(titulo);
        _clavesPintadas?.Add(clave);
        bool plegada = A.TarjetasPlegadas.Contains(clave);
        var cabecera = new DockPanel { Background = Brushes.Transparent, Cursor = Cursors.Hand, Focusable = true, ToolTip = "Clic: plegar o desplegar", Margin = new Thickness(0, 0, 0, plegada ? 0 : 10) };
        System.Windows.Automation.AutomationProperties.SetName(cabecera, titulo + (plegada ? " (plegada)" : ""));
        var flecha = new TextBlock { Text = plegada ? "▸" : "▾", Foreground = (Brush)FindResource("Tenue"), FontSize = 12, Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(flecha, Dock.Right);
        cabecera.Children.Add(flecha);
        cabecera.Children.Add(new TextBlock { Text = titulo, Style = (Style)FindResource("Etiqueta") });
        s.Children.Add(cabecera);
        contenido.Visibility = plegada ? Visibility.Collapsed : Visibility.Visible;
        s.Children.Add(contenido);
        Border? borde = null;
        void Alternar()
        {
            bool ahora = contenido.Visibility == Visibility.Visible;
            if (borde is not null) borde.VerticalAlignment = ahora ? VerticalAlignment.Top : VerticalAlignment.Stretch;   // plegada, sin el alto de la de al lado
            contenido.Visibility = ahora ? Visibility.Collapsed : Visibility.Visible;
            flecha.Text = ahora ? "▸" : "▾";
            cabecera.Margin = new Thickness(0, 0, 0, ahora ? 0 : 10);
            if (ahora) A.TarjetasPlegadas.Add(clave); else A.TarjetasPlegadas.Remove(clave);
            System.Windows.Automation.AutomationProperties.SetName(cabecera, titulo + (ahora ? " (plegada)" : ""));
            A.Guardar();
        }
        cabecera.MouseLeftButtonUp += (_, _) => Alternar();
        cabecera.KeyDown += (_, e) => { if (e.Key is Key.Enter or Key.Space) { Alternar(); e.Handled = true; } };
        borde = new Border { Style = (Style)FindResource("TarjetaAlfa"), Child = s, VerticalAlignment = plegada ? VerticalAlignment.Top : VerticalAlignment.Stretch };
        return borde;
    }

    // ---------------- 1.8: deshacer ----------------

    /// <summary>Las tarjetas que se están pintando (para que Hoy sepa cuáles de las plegadas son suyas).</summary>
    private HashSet<string>? _clavesPintadas;

    private Action? _deshacer;
    private readonly DispatcherTimer _relojDeshacer = new() { Interval = TimeSpan.FromSeconds(10) };

    /// <summary>1.8: lo que acabas de quitar se puede recuperar durante 10 s (botón en la barra de abajo o Ctrl+Z).</summary>
    private void OfrecerDeshacer(string texto, Action deshacer)
    {
        _deshacer = deshacer;
        PieEstado.Text = texto;
        PieDeshacer.ToolTip = "Deshacer: " + texto;   // aunque otro aviso tape el texto de abajo
        PieDeshacer.Visibility = Visibility.Visible;
        _relojDeshacer.Stop();
        _relojDeshacer.Tick -= FinDeshacer; _relojDeshacer.Tick += FinDeshacer;
        _relojDeshacer.Start();
    }

    private void FinDeshacer(object? s, EventArgs e) { _relojDeshacer.Stop(); _deshacer = null; PieDeshacer.Visibility = Visibility.Collapsed; }

    private void Deshacer_Click(object s, RoutedEventArgs e) => Deshacer();

    private void Deshacer()
    {
        if (_deshacer is not { } d) return;
        FinDeshacer(null, EventArgs.Empty);
        d();
        PieEstado.Text = "↶ Deshecho";
    }

    private TextBlock Titulo(string t) => new() { Text = t, Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 8, 0, 8) };
    private static TextBlock Linea(string t) => new() { Text = t, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 5) };
    private Border Aviso(string t) => new()
    {
        Style = (Style)FindResource("TarjetaAlfa"), BorderBrush = (Brush)FindResource("Oro"), BorderThickness = new Thickness(3, 0, 0, 0),
        Child = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap },
    };

    /// <summary>Aviso de que falta la API key, con el botón para conectarla ahí mismo.</summary>
    private Border AvisoClave(string t)
    {
        var d = new DockPanel();
        var b = new Button { Content = "🔑  Conectar mi clave de API", Style = (Style)FindResource("BotonPrincipal"), Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        b.Click += Clave_Click;
        DockPanel.SetDock(b, Dock.Right);
        d.Children.Add(b);
        d.Children.Add(new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        return new Border { Style = (Style)FindResource("TarjetaAlfa"), BorderBrush = (Brush)FindResource("Oro"), BorderThickness = new Thickness(3, 0, 0, 0), Child = d };
    }

    // ---------------- guías y ajustes ----------------

    private void UsarGuia_Click(object s, RoutedEventArgs e)
    {
        if (ListaGuias.SelectedItem is Guia g) { Estado.ElegirGuia(g); PieEstado.Text = $"Guía «{g.Titulo}» en el panel"; }
    }

    private void Opacidad_Cambio(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (OpacidadTexto is not null) OpacidadTexto.Text = $"{e.NewValue:P0}";
        if (_iniciando) return;
        A.Opacidad = e.NewValue; GuardarLuego(); Estado.AvisarPanel();
    }

    private void OcultarMapa_Click(object s, RoutedEventArgs e) { A.OcultarConMapa = OcultarMapa.IsChecked == true; A.Guardar(); }
    private void Compacto_Click(object s, RoutedEventArgs e) { A.PanelCompacto = Compacto.IsChecked == true; A.Guardar(); Estado.Avisar(); }
    // ---- 3.5: Ajustes en dos niveles
    private void AjMas_Click(object s, RoutedEventArgs e)
    {
        A.AjustesMas = !A.AjustesMas; A.Guardar();
        if (A.AjustesMas) Usos.Contar("más opciones");
        FiltrarAjustes();
    }

    private void AjBuscar_Cambio(object s, TextChangedEventArgs e) => FiltrarAjustes();

    /// <summary>Con algo escrito en el buscador, se ven solo las secciones de «Más opciones» que lo tienen (y se abren solas).</summary>
    private void FiltrarAjustes()
    {
        var q = Buscador.Normalizar(AjBuscar.Text.Trim());
        bool buscar = q.Length >= 2;
        AjMasBoton.Content = A.AjustesMas || buscar ? "⚙  Menos opciones  ▴" : "⚙  Más opciones  ▾";
        AjMas.Visibility = A.AjustesMas || buscar ? Visibility.Visible : Visibility.Collapsed;
        // Secciones: cada título «▍ …» con lo que va debajo hasta el siguiente
        var secciones = new List<List<UIElement>>();
        foreach (UIElement el in AjMas.Children)
        {
            if (el is TextBlock { Text: { } t } && t.StartsWith("▍") || secciones.Count == 0) secciones.Add(new());
            secciones[^1].Add(el);
        }
        int vistas = 0;
        foreach (var sec in secciones)
        {
            if (sec.Count > 0 && ReferenceEquals(sec[0], AjPanelViejo) || sec.Contains(AjPanelViejo)) { AjPanelViejo.Visibility = Visibility.Collapsed; if (sec.Count == 1) continue; }
            bool ver = !buscar || sec.Any(el => Buscador.Normalizar(TextoDe(el)).Contains(q));
            foreach (var el in sec) if (!ReferenceEquals(el, AjPanelViejo)) el.Visibility = ver ? Visibility.Visible : Visibility.Collapsed;
            if (ver) vistas++;
        }
        AjSinResultados.Visibility = buscar && vistas == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Todo el texto de un control y lo que lleva dentro (para el buscador de Ajustes).</summary>
    private static string TextoDe(DependencyObject d)
    {
        var sb = new System.Text.StringBuilder();
        void Leer(object o)
        {
            switch (o)
            {
                case TextBlock t: sb.Append(t.Text).Append(' '); break;
                case ContentControl { Content: string c } cc: sb.Append(c).Append(' '); if (cc.ToolTip is string tt) sb.Append(tt).Append(' '); return;
                case ContentControl { Content: { } c2 }: Leer(c2); break;
            }
            if (o is DependencyObject dep) foreach (var h in LogicalTreeHelper.GetChildren(dep)) Leer(h);
        }
        Leer(d);
        return sb.ToString();
    }

    private void AtajosTodos_Click(object s, RoutedEventArgs e)
    {
        A.AtajosTodos = ChkAtajosTodos.IsChecked == true; A.Guardar();
        Panel.Abierto?.ReactivarAtajos();
        PieEstado.Text = A.AtajosTodos ? "✔ Todos los atajos Ctrl+Alt activados" : "Solo Ctrl+Alt+A, Ctrl+Alt+O y Ctrl+Alt+C";
    }

    private void IniciarWindows_Click(object s, RoutedEventArgs e) { Arranque.Activo = ChkWindows.IsChecked == true; AsisWindows.IsChecked = ChkWindows.IsChecked; }
    // 0.9.15: también desde el asistente (antes solo al instalar o al final de Ajustes, y sin decir para qué)
    private void AsisWindows_Click(object s, RoutedEventArgs e) { Arranque.Activo = AsisWindows.IsChecked == true; ChkWindows.IsChecked = AsisWindows.IsChecked; }

    // ---------------- calidad: escala, atajos, copias, diagnóstico ----------------

    /// <summary>
    /// La caja de tu cuenta y oro de la cabecera se oculta si no cabe entera (ventana estrecha o texto grande): recortada enseñaba
    /// «31 o 75 p» en vez de «831 o 75 p». El oro sigue en Inicio y en el panel del juego.
    /// </summary>
    private void CabFila_Cambio(object s, SizeChangedEventArgs e)
    {
        double otros = CabFila.Children.OfType<FrameworkElement>().Where(c => c != CabCaja)
            .Sum(c => { c.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); return c.DesiredSize.Width; });
        // Lo que no puede recortarse es el oro (a la derecha de la caja); la cuenta y su detalle se recortan con «…»
        var oro = (FrameworkElement)CabOro.Parent;
        oro.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double hace = oro.DesiredSize.Width + 16 + 26 + 110;   // margen, bordes y un mínimo para el nombre de la cuenta
        CabCaja.Visibility = CabFila.ActualWidth - otros >= hace ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---------------- colores ----------------

    /// <summary>
    /// Ajustes → Colores: temas con su muestra y acento a mano (muestras o #RRGGBB). Lo que eliges se aplica al momento en toda la app.
    /// </summary>
    private void PintarColores()
    {
        AjColores.Children.Clear();
        var actual = Temas.Elegido(A.Tema);
        AjColores.Children.Add(new TextBlock { Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8),
            Text = "Elige un tema para la ventana y el panel del juego: se aplica al momento. Los colores que indican algo (verde = hecho, dorado = oro, rojo = aviso) se mantienen en todos; en el claro, algo más oscuros para que se lean." });
        var temas = new WrapPanel();
        foreach (var t in Temas.Todos)
        {
            bool elegido = t.Nombre == actual.Nombre;
            var acento = Textos.PincelFijo(t.Nombre == actual.Nombre && Temas.HexValido(A.AcentoPersonal) ? A.AcentoPersonal! : t.Acento);
            var muestra = new Border { Width = 150, Height = 74, Margin = new Thickness(0, 0, 10, 10), CornerRadius = new CornerRadius(4), Cursor = Cursors.Hand,
                Background = Textos.PincelFijo(t.Fondo), BorderBrush = elegido ? acento : Textos.PincelFijo(t.Borde), BorderThickness = new Thickness(elegido ? 2 : 1),
                ToolTip = t.Descripcion };
            var dentro = new StackPanel { Margin = new Thickness(10, 8, 10, 8) };
            dentro.Children.Add(new TextBlock { Text = (elegido ? "✔ " : "") + t.Nombre, Foreground = Textos.PincelFijo(t.Texto), FontWeight = FontWeights.SemiBold });
            dentro.Children.Add(new TextBlock { Text = "Texto secundario", Foreground = Textos.PincelFijo(t.Tenue), FontSize = 11 });
            var barra = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            barra.Children.Add(new Border { Width = 46, Height = 14, CornerRadius = new CornerRadius(2), Background = acento });
            barra.Children.Add(new Border { Width = 46, Height = 14, CornerRadius = new CornerRadius(2), Margin = new Thickness(6, 0, 0, 0), Background = Textos.PincelFijo(t.Tarjeta), BorderBrush = Textos.PincelFijo(t.Borde), BorderThickness = new Thickness(1) });
            dentro.Children.Add(barra);
            muestra.Child = dentro;
            var nombre = t.Nombre;
            void Elegir() { if (A.Tema == nombre) return; A.Tema = nombre; A.AcentoPersonal = null; A.Guardar(); CambiarTema(); }
            // 0.9.8→0.9.9: botón para el lector de pantalla, y dice cuál está elegido (antes solo se veía por el borde)
            temas.Children.Add(Clic.Boton(muestra, Elegir, $"Tema {t.Nombre}{(elegido ? ", elegido" : "")}: {t.Descripcion}"));
        }
        AjColores.Children.Add(temas);

        // Acento a mano
        var fila = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        fila.Children.Add(new TextBlock { Text = "Color de acento:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
        var delTema = new Button { Content = "El del tema", Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(8, 2, 8, 2) };
        delTema.Click += (_, _) => { if (A.AcentoPersonal is null) return; A.AcentoPersonal = null; A.Guardar(); CambiarTema(); };
        fila.Children.Add(delTema);
        foreach (var hex in Temas.Acentos)
        {
            bool este = string.Equals(A.AcentoPersonal, hex, StringComparison.OrdinalIgnoreCase);
            var cuadro = new Border { Width = 24, Height = 24, Margin = new Thickness(0, 0, 6, 0), CornerRadius = new CornerRadius(3), Background = Textos.PincelFijo(hex), Cursor = Cursors.Hand,
                BorderBrush = (Brush)FindResource("Texto"), BorderThickness = new Thickness(este ? 2 : 0), ToolTip = $"Acento {hex}" };
            var h = hex;
            void Poner() { A.AcentoPersonal = h; A.Guardar(); CambiarTema(); }
            fila.Children.Add(Clic.Boton(cuadro, Poner, $"Color de acento {hex}{(este ? ", elegido" : "")}"));
        }
        var caja = new TextBox { Width = 90, Margin = new Thickness(8, 0, 0, 0), Text = A.AcentoPersonal ?? "", ToolTip = "O escribe un color: #RRGGBB (por ejemplo #FF8800)", VerticalContentAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetName(caja, "Acento en hexadecimal");
        caja.LostFocus += (_, _) =>
        {
            var t = caja.Text.Trim(); if (t.Length > 0 && t[0] != '#') t = "#" + t;
            if (t.Length == 0 || !Temas.HexValido(t) || string.Equals(t, A.AcentoPersonal, StringComparison.OrdinalIgnoreCase)) return;
            A.AcentoPersonal = t.ToUpperInvariant(); A.Guardar(); CambiarTema();
        };
        fila.Children.Add(caja);
        AjColores.Children.Add(fila);

        // Si el acento elegido se lee mal sobre el fondo del tema, se avisa (con la medida de contraste de las pautas web)
        var acentoActual = Temas.ColorDe(Temas.HexValido(A.AcentoPersonal) ? A.AcentoPersonal! : actual.Acento);
        double contraste = Temas.Contraste(acentoActual, Temas.ColorDe(actual.Fondo));
        if (contraste < 3)
            AjColores.Children.Add(new TextBlock { Text = $"⚠ Ese acento se distingue poco del fondo (contraste {contraste:0.0}:1). Prueba otro más claro.", Foreground = (Brush)FindResource("Oro"), Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap });
    }

    /// <summary>Aplica el tema elegido al momento (sin reiniciar) y repinta lo que se dibuja desde el código.</summary>
    private void CambiarTema()
    {
        Temas.AplicarAhora(Application.Current, Temas.Elegido(A.Tema), A.AcentoPersonal);
        PintarColores();
        Refrescar();
    }

    private void AplicarEscala()
    {
        if (Content is FrameworkElement raiz) raiz.LayoutTransform = Math.Abs(A.EscalaTexto - 1) < 0.01 ? Transform.Identity : new ScaleTransform(A.EscalaTexto, A.EscalaTexto);
        if (EscalaTexto is not null) EscalaTexto.Text = $"{A.EscalaTexto:P0}";
    }

    private readonly Dictionary<string, DispatcherTimer> _luego = new();

    /// <summary>Hace algo cuando dejas de escribir (0,25 s sin teclear), no en cada tecla.</summary>
    private void Luego(string clave, Action accion, int ms = 250)
    {
        if (!_luego.TryGetValue(clave, out var t))
        {
            t = _luego[clave] = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (_, _) => { t.Stop(); accion(); };
        }
        t.Stop(); t.Start();
    }

    private System.Windows.Threading.DispatcherTimer? _guardarLuego;

    /// <summary>Al arrastrar un deslizador, los ajustes se guardan una vez al soltarlo (0,4 s sin cambios), no en cada paso.</summary>
    private void GuardarLuego()
    {
        _guardarLuego ??= new System.Windows.Threading.DispatcherTimer(TimeSpan.FromMilliseconds(400), System.Windows.Threading.DispatcherPriority.Background,
            (_, _) => { _guardarLuego!.Stop(); A.Guardar(); }, Dispatcher);
        _guardarLuego.Stop(); _guardarLuego.Start();
    }

    private void Escala_Cambio(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_iniciando) return;
        A.EscalaTexto = Math.Round(e.NewValue, 2);
        GuardarLuego();
        AplicarEscala();
    }

    /// <summary>
    /// Ctrl + F busca (Esc la vacía); Ctrl + 1…9 y Ctrl + 0 cambian de pestaña, Ctrl + , abre Ajustes; Ctrl + Tab y Ctrl + Mayús + Tab
    /// van a la pestaña siguiente o anterior; Ctrl + AvPág / RePág, a la sección siguiente o anterior de Oro.
    /// </summary>
    private void Atajos(object s, KeyEventArgs e)
    {
        if (Preparando.Visibility == Visibility.Visible) { if ((e.Key == Key.System ? e.SystemKey : e.Key) != Key.F4) e.Handled = true; return; }   // 3.1: nada hasta tener los datos (Alt+F4 sí)
        var tecla = e.Key == Key.System ? e.SystemKey : e.Key;
        if (Paleta.Visibility == Visibility.Visible || Asistente.Visibility == Visibility.Visible) return;   // nada detrás de lo que está abierto
        // 1.8: F1, los atajos de teclado
        if (tecla == Key.F1) { e.Handled = true; IrAComando("accion:atajos"); return; }
        // F5 o Ctrl + R: volver a leer tu cuenta
        if (tecla == Key.F5 || (tecla == Key.R && Keyboard.Modifiers == ModifierKeys.Control)) { e.Handled = true; _ = ActualizarConAviso(); return; }
        // Esc en el buscador: lo vacía y devuelve el foco a la ventana
        if (tecla == Key.Escape && Keyboard.FocusedElement is TextBox { Text.Length: > 0 } enFoco && (enFoco == BuscarArriba || enFoco == BuscarLogro || enFoco == BuscarMapa)) { enFoco.Clear(); e.Handled = true; return; }
        var pestanas = OrdenPestanas.Select(Pestana).ToList();   // 3.5: Ctrl+Tab recorre las secciones en el orden de los grupos
        if (tecla == Key.Tab && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            int i = pestanas.FindIndex(p => p.IsChecked == true);
            int paso = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? -1 : 1;
            pestanas[(i + paso + pestanas.Count) % pestanas.Count].IsChecked = true;
            e.Handled = true; return;
        }
        if (Keyboard.Modifiers != ModifierKeys.Control) return;
        if (tecla == Key.F)
        {
            // 1.5: la búsqueda de la pestaña en la que estás (antes siempre la de arriba)
            TextBox caja = TabEnciclopedia.IsChecked == true ? Buscar : TabLogros.IsChecked == true ? BuscarLogro : TabGuias.IsChecked == true ? BuscarMapa : BuscarArriba;
            caja.Focus(); caja.SelectAll(); e.Handled = true; return;
        }
        if (tecla == Key.K) { AbrirPaleta(); e.Handled = true; return; }
        if (tecla == Key.Z && _deshacer is not null && Keyboard.FocusedElement is not TextBox) { Deshacer(); e.Handled = true; return; }   // 1.8
        if (tecla == Key.OemComma) { TabAjustes.IsChecked = true; e.Handled = true; return; }
        if (tecla is Key.PageDown or Key.PageUp && TabOro.IsChecked == true)
        {
            var secciones = new[] { SecOroResumen, SecOroVender, SecOroFabricar, SecOroReventa, SecOroBazar, SecOroSeguimiento, SecOroGemas, SecOroSesion };   // 1.5: con la sesión de farmeo
            int i = Array.FindIndex(secciones, r => r.IsChecked == true);
            secciones[(i + (tecla == Key.PageDown ? 1 : -1) + secciones.Length) % secciones.Length].IsChecked = true;
            e.Handled = true; return;
        }
        // 3.5: Ctrl+1…6, los grupos (Ajustes es Ctrl+,)
        int n = tecla is >= Key.D1 and <= Key.D9 ? tecla - Key.D1 : tecla is >= Key.NumPad1 and <= Key.NumPad9 ? tecla - Key.NumPad1 : -1;
        if (n >= 0 && n < GruposDef.Length - 1) { ((RadioButton)Grupos.Children[n]).IsChecked = true; e.Handled = true; }
    }

    private void CopiaCrear_Click(object s, RoutedEventArgs e)
    {
        var d = new SaveFileDialog { FileName = $"alfawars-copia-{DateTime.Now:yyyy-MM-dd}.zip", Filter = "Copia de Alfa Wars|*.zip" };
        if (d.ShowDialog(this) != true) return;
        try { A.Guardar(); Copias.Crear(d.FileName); CopiasTexto.Text = $"✔ Copia guardada en {d.FileName}"; }
        catch (Exception ex) { CopiasTexto.Text = "No se pudo guardar: " + Textos.Error(ex); Api.Registro.Escribir("Copia: " + ex.Message); }
    }

    // ---------------- paleta «¿Qué quieres hacer?» (Ctrl+K) ----------------

    private void Paleta_Click(object s, RoutedEventArgs e) => AbrirPaleta();

    private IInputElement? _focoAntesPaleta;

    internal void AbrirPaleta(string texto = "")
    {
        if (Paleta.Visibility != Visibility.Visible) _focoAntesPaleta = Keyboard.FocusedElement;   // 1.9: para volver a él al cerrarla
        Contenido.IsEnabled = Pestanas.IsEnabled = false;   // el Tab no se va a lo que hay detrás
        Paleta.Visibility = Visibility.Visible;
        PaletaTexto.Text = texto;
        PintarPaleta();
        PaletaTexto.Focus();
        PaletaTexto.CaretIndex = texto.Length;
    }

    private void CerrarPaleta()
    {
        Paleta.Visibility = Visibility.Collapsed;
        Contenido.IsEnabled = Pestanas.IsEnabled = Asistente.Visibility != Visibility.Visible;
        // 1.9: el foco vuelve a donde estaba (antes siempre a la caja de arriba: la siguiente letra volvía a abrir la paleta o pisaba la búsqueda)
        var antes = _focoAntesPaleta; _focoAntesPaleta = null;
        if (antes is UIElement { IsVisible: true, IsEnabled: true } u && u != BuscarArriba) u.Focus(); else Keyboard.ClearFocus();
    }

    /// <summary>Lo de siempre más tus metas y el glosario.</summary>
    private List<Comando> TodosLosComandos()
    {
        var r = new List<Comando>(Datos.Paleta.Fijos);
        if (Estado.Catalogo is not null)
            foreach (var id in A.Objetivos)
                if (Estado.Ruta(id) is { } ruta) r.Add(new("🎯", ruta.Nombre, "Tu meta", "objetivo:" + id, "objetivo ruta"));
        // 2.1: cada pista de maestría, con lo que llevas (si ya se leyeron)
        if (Estado.Cuenta is { } c && Datos.Maestrias.Ultimo(c.Cuenta) is { } maes)
            foreach (var reg in maes)
                foreach (var (pista, hechos) in reg.Pistas)
                    r.Add(new("🎓", $"{pista.Nombre} · {Datos.Maestrias.Avance(hechos, pista.Niveles.Count)}", "Tus maestrías", "cuenta:MAESTRÍAS#pista",
                        "maestria mastery " + NombreRegion(reg.Region)));
        r.AddRange(Datos.Paleta.Glosario);
        return r;
    }

    private void PintarPaleta()
    {
        var texto = PaletaTexto.Text.Trim();
        PaletaPista.Visibility = texto.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        var lista = Datos.Paleta.Filtrar(TodosLosComandos(), texto, 6);
        // Sin escribir nada: lo último que usaste, primero
        var recientes = A.PaletaRecientes.Where(SigueValiendo).ToList();
        if (texto.Length == 0 && recientes.Count > 0)
            lista = recientes.Concat(lista.Where(c => recientes.All(r => r.Id != c.Id))).Take(12).ToList();
        lista.AddRange(EnTusDatos(texto));
        // Y siempre, al final: buscar lo escrito como objeto
        if (texto.Length >= 2 && !Buscador.Normalizar(texto).StartsWith("que es", StringComparison.Ordinal)) lista.Add(new("🔍", $"Buscar «{texto}» en la Enciclopedia", "Buscar", "buscar:" + texto));
        PaletaLista.ItemsSource = lista;
        PaletaLista.SelectedIndex = lista.Count > 0 ? 0 : -1;
        PaletaNada.Visibility = lista.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        PaletaNada.Text = "Escribe un poco más.";
    }

    /// <summary>
    /// 0.9.2: la paleta también encuentra objetos, logros y colecciones, mapas y eventos por su nombre (desde 3 letras), y lleva a su ficha.
    /// </summary>
    private List<Comando> EnTusDatos(string texto)
    {
        var r = new List<Comando>();
        var palabras = Datos.Paleta.Palabras(texto);
        if (texto.Length < 3 || palabras.Length == 0) return r;
        // Lo tuyo primero (personajes, monedas) y después lo del juego
        if (Estado.Cuenta is { } cuenta)
        {
            foreach (var pj in Datos.Paleta.Mejores(cuenta.Personajes, p => p.Nombre, palabras, 2, p => p.Profesion))
                r.Add(new("⚔", Datos.Privacidad.Texto(pj.Nombre) + $" · nivel {pj.Nivel}", "Personaje", "personaje:" + pj.Nombre));
            // Las monedas con lo que tienes: «karma» te dice cuánto karma tienes sin cambiar de pestaña
            if (Api.ClienteGw2.MonedasCache is { } nombres)
                foreach (var (id, cant) in Datos.Paleta.Mejores(cuenta.Cartera.Where(x => nombres.ContainsKey(x.Item1)), x => nombres[x.Item1].Nombre, palabras, 2))
                    r.Add(new("◉", $"{nombres[id].Nombre}: tienes {(id == 1 ? GeneradorRuta.Moneda(cant) : cant.ToString("N0"))}", "Cartera", "moneda:" + id));
        }
        var cat = Estado.Catalogo;
        if (cat is not null)
        {
            if (BuscadorListo() is { } b)
                // Sin repetir nombre: hay objetos distintos que se llaman igual (dos «Laureles de campeón»)
                foreach (var h in b.Buscar(texto, maximo: 8).resultados.DistinctBy(h => h.Objeto.Nombre).Take(3))
                    r.Add(new("📦", h.Objeto.Nombre + (Estado.Cuenta?.Cantidad(h.Objeto.Id) is > 0 and var tienes ? $" · tienes {tienes:N0}" : ""), "Objeto", "objeto:" + h.Objeto.Id));
            foreach (var l in Datos.Paleta.Mejores(cat.Logros, l => l.Nombre, palabras, 2))
                r.Add(new("🏆", l.Nombre, "Logro", "logro:" + l.Id));
        }
        if (AlfaWars.Exploracion.Mapas.EnMemoria is { } mapas)
            foreach (var m in Datos.Paleta.Mejores(mapas, m => m.Nombre, palabras, 2))
                r.Add(new("🗺", m.Nombre, "Mapa", "mapa:" + m.Id));
        else if (!_mapasPedidos) { _mapasPedidos = true; _ = PedirMapasParaPaleta(); }
        var fases = Calendario.Grupos.Where(g => !g.Id.EndsWith("-dn")).SelectMany(g => g.Fases.Values).Where(f => f.Nombre.Length > 0);
        foreach (var f in Datos.Paleta.Mejores(fases, f => Calendario.Nombre(f, A.NombresEnIngles), palabras, 2, f => f.Nombre))
            r.Add(new("⏰", Calendario.Nombre(f, A.NombresEnIngles), "Evento", "evento:" + Calendario.Nombre(f, A.NombresEnIngles)));
        return r;
    }

    /// <summary>Si un reciente se puede enseñar: su personaje u objetivo sigue en tu cuenta, y los personajes no salen al retransmitir.</summary>
    private bool SigueValiendo(Comando c)
    {
        var (tipo, valor) = c.Id.IndexOf(':') is int i and > 0 ? (c.Id[..i], c.Id[(i + 1)..]) : (c.Id, "");
        return tipo switch
        {
            "personaje" => !A.OcultarCuenta && Estado.Cuenta?.Personajes.Any(p => p.Nombre == valor) == true,
            "objetivo" => int.TryParse(valor, out var id) && A.Objetivos.Contains(id),
            _ => true,
        };
    }

    private DateTime _mapasPedidosEn = DateTime.MinValue;
    private bool _mapasPedidos { get => DateTime.Now - _mapasPedidosEn < TimeSpan.FromMinutes(5); set => _mapasPedidosEn = value ? DateTime.Now : DateTime.MinValue; }
    private async Task PedirMapasParaPaleta()
    {
        try { await AlfaWars.Exploracion.Mapas.Lista(); if (Paleta.Visibility == Visibility.Visible) PintarPaleta(); }
        catch (Exception ex) { Registro.Escribir("Paleta, mapas: " + ex.Message); _mapasPedidos = false; }
    }

    // 0.9.13: al dejar de escribir (120 ms): antes cada tecla recorría ~75.000 objetos y todos los logros y mapas, y se trababa
    private void PaletaTexto_Cambio(object s, TextChangedEventArgs e)
    {
        if (Paleta.Visibility != Visibility.Visible) return;
        _paletaPendiente = true;
        Luego("paleta", () => { _paletaPendiente = false; PintarPaleta(); }, 120);
    }
    private bool _paletaPendiente;

    /// <summary>Esc cierra y Intro hace lo elegido también con el foco en la lista (antes solo mientras escribías).</summary>
    private void PaletaCaja_Tecla(object s, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { CerrarPaleta(); e.Handled = true; }
        else if (e.Key == Key.Enter && Keyboard.FocusedElement is not TextBox && PaletaLista.SelectedItem is Comando c) { Ejecutar(c); e.Handled = true; }
    }

    private void Asistente_Tecla(object s, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { CerrarAsistente_Click(this, new RoutedEventArgs()); e.Handled = true; }
    }

    private void PaletaTexto_Tecla(object s, KeyEventArgs e)
    {
        // Con lo escrito aún sin buscar, se busca ya: Intro hace lo de lo último que escribiste
        if (_paletaPendiente && e.Key is Key.Down or Key.Up or Key.Enter) { _luego["paleta"].Stop(); _paletaPendiente = false; PintarPaleta(); }
        int n = PaletaLista.Items.Count;
        switch (e.Key)
        {
            case Key.Escape: CerrarPaleta(); e.Handled = true; break;
            case Key.Down when n > 0: PaletaLista.SelectedIndex = (PaletaLista.SelectedIndex + 1) % n; PaletaLista.ScrollIntoView(PaletaLista.SelectedItem); e.Handled = true; break;
            case Key.Up when n > 0: PaletaLista.SelectedIndex = (PaletaLista.SelectedIndex - 1 + n) % n; PaletaLista.ScrollIntoView(PaletaLista.SelectedItem); e.Handled = true; break;
            case Key.Enter: if (PaletaLista.SelectedItem is Comando c) Ejecutar(c); e.Handled = true; break;
        }
    }

    /// <summary>Las palabras del glosario se explican al elegirlas (sin cerrar: así se pueden leer varias seguidas).</summary>
    private void PaletaLista_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (PaletaLista.SelectedItem is Comando { Explicacion: { } ex } c)
        {
            PaletaTermino.Text = c.Texto; PaletaExplicacion.Text = ex; PaletaCaja.Visibility = Visibility.Visible;
        }
        else PaletaCaja.Visibility = Visibility.Collapsed;
    }

    private void PaletaLista_Clic(object s, MouseButtonEventArgs e)
    {
        if (PaletaLista.SelectedItem is Comando c) Ejecutar(c);
        if (Paleta.Visibility == Visibility.Visible) PaletaTexto.Focus();
    }

    private void PaletaFondo_Clic(object s, MouseButtonEventArgs e) => CerrarPaleta();
    private void PaletaCaja_Clic(object s, MouseButtonEventArgs e) => e.Handled = true;   // un clic dentro no cierra

    private void Ejecutar(Comando c)
    {
        if (c.Explicacion is not null) return;    // del glosario: ya se explica abajo
        CerrarPaleta();
        A.PaletaRecientes = Datos.Paleta.Recordar(A.PaletaRecientes, c); A.Guardar();
        IrAComando(c.Id);
    }

    /// <summary>1.6: lleva a lo que dice un comando («logro:ID», «evento:Nombre», «oro:Vender», «hoy:TARJETA»…): la paleta y el plan.</summary>
    internal void IrAComando(string id)
    {
        if (Preparando.Visibility == Visibility.Visible) return;   // 3.1: nada hasta tener los datos
        var (tipo, valor) = id.IndexOf(':') is int i and > 0 ? (id[..i], id[(i + 1)..]) : (id, "");
        if (tipo is "accion" or "oro" or "cuenta") Usos.Contar(id);
        switch (tipo)
        {
            case "hoy":
                _tarjetaHoyPedida = valor;
                TabHoy.IsChecked = true;
                IrATarjetaHoy();
                break;
            case "tab":
                if (Pestanas.Children.OfType<RadioButton>().FirstOrDefault(r => (string)r.Tag == valor) is { } p) p.IsChecked = true;
                break;
            case "oro":
                TabOro.IsChecked = true;
                if (FindName("SecOro" + valor) is RadioButton sec) sec.IsChecked = true;
                break;
            case "objetivo":
                TabObjetivos.IsChecked = true;
                if (int.TryParse(valor, out var oid) && ListaObjetivos.ItemsSource is List<ObjetivoVM> objs && objs.FirstOrDefault(o => o.Id == oid) is { } elegido)
                    ListaObjetivos.SelectedItem = elegido;
                break;
            case "objeto" when int.TryParse(valor, out var obj):
                TabEnciclopedia.IsChecked = true; AbrirFicha(obj);
                break;
            case "logro" when int.TryParse(valor, out var lid):
                AbrirLogro(lid);
                break;
            case "personaje":
                AbrirPersonaje(valor);
                break;
            case "moneda":
                TabCuenta.IsChecked = true;
                break;
            case "cuenta":   // 2.1: una tarjeta de Cuenta («cuenta:MAESTRÍAS»)
                _tarjetaCuentaPedida = valor.Split('#')[0];   // 2.3: «#…» distingue dos entradas de Ctrl+K que van a la misma tarjeta
                if (valor.EndsWith("#logros")) AbrirRegionConLogros();   // 2.3: y abre la expansión con el logro que da punto más cercano
                TabCuenta.IsChecked = true;
                IrATarjetaCuenta();
                break;
            case "mapa" when int.TryParse(valor, out var mid):
                AbrirMapa(mid);
                break;
            case "evento":
                _eventoPedido = valor;
                if (TabEventos.IsChecked == true) _ = PintarEventos(); else TabEventos.IsChecked = true;
                break;
            case "buscar":
                if (Estado.Catalogo is null) { TabInicio.IsChecked = true; PieEstado.Text = "Para buscar objetos, primero descarga la enciclopedia (en Inicio)."; break; }
                TabEnciclopedia.IsChecked = true;   // 1.9: fuera de la Enciclopedia, la caja de arriba abre la paleta: primero, a la Enciclopedia
                BuscarArriba.Text = "";      // si ya estaba escrito, cambiarlo por lo mismo no hacía nada
                BuscarArriba.Text = valor;
                break;
            case "accion":
                switch (valor)
                {
                    case "actualizar": Actualizar_Click(this, new RoutedEventArgs()); break;
                    case "clave": Clave_Click(this, new RoutedEventArgs()); break;
                    case "descargar": TabInicio.IsChecked = true; Descargar_Click(this, new RoutedEventArgs()); break;
                    case "copia": TabAjustes.IsChecked = true; CopiaCrear_Click(this, new RoutedEventArgs()); break;
                    case "restaurar": TabAjustes.IsChecked = true; CopiaRestaurar_Click(this, new RoutedEventArgs()); break;
                    case "novedades": VerNovedades_Click(this, new RoutedEventArgs()); break;
                    case "registro": Registro_Click(this, new RoutedEventArgs()); break;
                    case "panel": Panel.AlternarPanel(); break;   // 3.5: es el menú del juego (el panel viejo ya no se abre desde aquí)
                    case "atajos": TabAjustes.IsChecked = true; Dispatcher.BeginInvoke(() => AjAtajos.BringIntoView(), DispatcherPriority.Loaded); break;
                    case "windows": ChkWindows.IsChecked = !(ChkWindows.IsChecked == true); IniciarWindows_Click(this, new RoutedEventArgs());
                        PieEstado.Text = ChkWindows.IsChecked == true ? "✔ Alfa Wars se abrirá con Windows" : "Alfa Wars ya no se abrirá con Windows"; break;
                    case "salir": Application.Current.Shutdown(); break;
                    case "asistente":
                        PintarCatalogo();
                        (A.Experiencia == Ayuda.Veterano ? AsisVeterano : AsisNovato).IsChecked = true;   // lo que elegiste la otra vez
                        Asistente.Visibility = Visibility.Visible;
                        MostrarAsistente();
                        break;
                }
                break;
        }
    }

    private void CopiaRestaurar_Click(object s, RoutedEventArgs e)
    {
        var d = new OpenFileDialog { Filter = "Copia de Alfa Wars|*.zip", InitialDirectory = Copias.Carpeta };
        if (d.ShowDialog(this) != true) return;
        if (MessageBox.Show(this, "Se reemplazarán tus ajustes, metas e historial por los de la copia (antes se guarda una copia de lo actual).\n\nAlfa Wars se cerrará: vuelve a abrirlo para ver la copia restaurada. ¿Seguir?",
                "Alfa Wars", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try { Copias.Restaurar(d.FileName); Application.Current.Shutdown(); }
        catch (InvalidDataException ex) { CopiasTexto.Text = "⚠ " + ex.Message; Api.Registro.Escribir("Restaurar copia: " + ex.Message); }   // copia dañada: nada cambió
        catch (Exception ex)
        {
            Api.Registro.Escribir("Restaurar copia: " + ex.Message);
            // 0.9.14: si ya había empezado a cambiar archivos, Alfa Wars se cierra igual: seguir abierto no guardaba nada en toda la sesión
            // y lo de memoria ya no casaba con lo del disco
            if (Datos.ArchivoSeguro.Congelado)
            {
                MessageBox.Show(this, "La copia se restauró solo en parte (" + Textos.Error(ex) + ").\n\nAlfa Wars se cerrará. Lo que tenías antes está en la copia «antes-de-restaurar» de la carpeta de copias.",
                    "Alfa Wars", MessageBoxButton.OK, MessageBoxImage.Warning);
                Application.Current.Shutdown();
            }
            else CopiasTexto.Text = "No se pudo restaurar: " + Textos.Error(ex);
        }
    }

    private void CopiaCarpeta_Click(object s, RoutedEventArgs e) => Abrir(Copias.Carpeta);

    private void PintarDiagnostico()
    {
        PintarSalud();   // 3.2
        var copias = Copias.Lista();
        CopiasTexto.Text = copias.Count == 0 ? "Aún no hay copias." : $"{Textos.N(copias.Count, "copia", "copias")} · la última: {copias[0].LastWriteTime:dd/MM/yyyy HH:mm}";
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Versión {typeof(App).Assembly.GetName().Version?.ToString(3)} · .NET {Environment.Version} · Windows {Environment.OSVersion.Version}");
        sb.AppendLine($"Memoria: {Diagnostico.TextoMemoria()}");
        if (Diagnostico.UltimaLiberacion is { } u) sb.AppendLine($"Última liberación ({u.motivo}, {u.cuando:HH:mm}): de {u.antes} a {u.despues} MB");
        if (Diagnostico.Marcas.Count > 0) sb.AppendLine("Arranque: " + string.Join(" · ", Diagnostico.Marcas.Select(m => $"{m.paso} {m.ms} ms")));
        sb.AppendLine("Datos en " + Diagnostico.SinUsuario(Guias.Rutas.Datos));
        foreach (var (nombre, kb) in Diagnostico.Archivos().Take(10)) sb.AppendLine($"  {nombre,-28} {kb,8:N0} KB");
        DiagTexto.Text = sb.ToString();
    }

    private async void DiagProbar_Click(object s, RoutedEventArgs e)
    {
        DiagResultado.Text = "Probando…";
        var lineas = new List<string>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            using var http = HttpApi.Crear(15);
            await http.GetStringAsync("build");
            lineas.Add($"✔ API de GW2 responde ({sw.ElapsedMilliseconds} ms)");
        }
        catch (Exception ex) { lineas.Add("✖ La API de GW2 no responde: " + Textos.Error(ex)); Registro.Escribir("Diagnóstico (API): " + ex.Message); }
        if (AlmacenClave.Cargar() is string clave)
        {
            try
            {
                var (nombre, permisos) = await ClienteGw2.Validar(clave);
                var faltan = Permisos.Faltan(permisos);
                lineas.Add($"✔ Clave de API «{nombre}» válida" + (faltan.Count > 0 ? " · le faltan permisos: " + string.Join("; ", faltan.Select(f => $"{f.permiso} ({f.para})")) : " · tiene todos los permisos que usa Alfa Wars"));
            }
            catch (Exception ex)
            {
                // 0.9.11: sin conexión, 429 o mantenimiento no es la clave (antes siempre «La clave de API no funciona»)
                bool deLaClave = ex is InvalidOperationException ie && (ie.Message.Contains("(401)") || ie.Message.Contains("(403)") || ie.Message.Contains("(400)"));
                lineas.Add((deLaClave ? "✖ La clave de API no funciona: " : "✖ No se pudo comprobar la clave ahora: ") + VentanaClave.Explicar(ex));
                Registro.Escribir("Diagnóstico (clave): " + ex.Message);
            }
        }
        else lineas.Add("○ No hay clave de API guardada");
        sw.Restart();
        try
        {
            using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd($"AlfaWars/{AlfaWars.App.VersionCorta} (diagnostico)");
            await http.GetStringAsync("https://wiki.guildwars2.com/api.php?action=query&meta=siteinfo&format=json");
            lineas.Add($"✔ Wiki de GW2 responde ({sw.ElapsedMilliseconds} ms)");
        }
        catch (Exception ex) { lineas.Add("✖ La wiki no responde (los vendedores se reintentarán otro día)"); Registro.Escribir("Diagnóstico (wiki): " + ex.Message); }
        DiagResultado.Text = string.Join("\n", lineas);
    }

    private void DiagCopiar_Click(object s, RoutedEventArgs e)
    {
        Textos.Copiar(Diagnostico.Informe());
        DiagResultado.Text = "Informe copiado (no incluye tu clave de API). Pégalo donde pidas ayuda.";
    }

    private void DiagCarpeta_Click(object s, RoutedEventArgs e) => Abrir(Guias.Rutas.Datos);

    private void DiagLimpiar_Click(object s, RoutedEventArgs e)
    {
        int n = Diagnostico.LimpiarCaches();
        DiagResultado.Text = (n == 1 ? "Borrado 1 archivo" : $"Borrados {n} archivos") + " de caché. Se volverán a pedir cuando hagan falta.";
        PintarDiagnostico();
    }

    private static readonly Dictionary<string, ImageSource> _iconos = new();

    /// <summary>
    /// Icono desde la API: se reduce a 64 px y se comparte (un mismo icono en 20 sitios ocupa memoria una sola vez).
    /// </summary>
    public static ImageSource? Imagen(string url)
    {
        if (string.IsNullOrEmpty(url) || !Iconos.Valido(url)) return null;
        if (_iconos.TryGetValue(url, out var ya)) return ya;
        try
        {
            // Plan B: cada icono se guarda en el PC la primera vez; después se lee de ahí (también sin conexión)
            var enDisco = Iconos.Ruta(url);
            var origen = File.Exists(enDisco) ? new Uri(enDisco) : new Uri(url);
            if (!File.Exists(enDisco)) Iconos.Guardar(url, enDisco);
            var b = new System.Windows.Media.Imaging.BitmapImage();
            b.BeginInit();
            b.UriSource = origen;
            b.DecodePixelWidth = 64;
            b.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            b.EndInit();
            if (_iconos.Count > 3000) _iconos.Clear();
            return _iconos[url] = b;
        }
        catch { return null; }
    }

    private static void Abrir(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}

/// <summary>
/// Iconos guardados en el PC (%APPDATA%\AlfaWars\iconos): se descargan una vez y sirven sin conexión.
/// Si la carpeta pasa de 60 MB se vacía y se vuelve a llenar con lo que se use.
/// </summary>
public static class Iconos
{
    private static readonly System.Net.Http.HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private static readonly HashSet<string> _bajando = new();
    private static string Carpeta => Directory.CreateDirectory(Path.Combine(Rutas.Datos, "iconos")).FullName;

    public static string Ruta(string url)
    {
        var h = Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(url)))[..20];
        // La extensión, solo de imagen (antes la que trajera la dirección, también .lnk o .url)
        var ext = Path.GetExtension(new Uri(url).AbsolutePath).ToLowerInvariant();
        return Path.Combine(Carpeta, h + (ext is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" ? ext : ".png"));
    }

    /// <summary>
    /// Solo iconos por https de los servidores de ArenaNet. Antes valía cualquier dirección que viniera en los datos guardados
    /// (una ruta de red \\equipo\carpeta haría que Windows enviara tus credenciales a ese equipo).
    /// </summary>
    public static bool Valido(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps
        && (u.Host.EndsWith(".guildwars2.com", StringComparison.OrdinalIgnoreCase) || u.Host.Equals("guildwars2.com", StringComparison.OrdinalIgnoreCase));

    public static void Guardar(string url, string destino)
    {
        if (!Valido(url)) return;
        lock (_bajando) if (!_bajando.Add(url)) return;
        _ = Task.Run(async () =>
        {
            try
            {
                var bytes = await Http.GetByteArrayAsync(url);
                if (bytes.Length > 2_000_000) return;   // un icono no pesa más de unos KB: nada de descargas enormes
                var tmp = destino + ".tmp";
                await File.WriteAllBytesAsync(tmp, bytes);
                File.Move(tmp, destino, true);
            }
            catch { /* sin conexión: se intentará otro día */ }
            finally { lock (_bajando) _bajando.Remove(url); }
        });
    }

    /// <summary>Tamaño de la carpeta (MB); si pasa de 60 MB, se vacía (al arrancar).</summary>
    public static double Recortar()
    {
        try
        {
            var archivos = new DirectoryInfo(Carpeta).GetFiles();
            double mb = archivos.Sum(f => f.Length) / 1048576.0;
            if (mb > 60) foreach (var f in archivos) f.Delete();
            return mb;
        }
        catch { return 0; }
    }
}

/// <summary>Arranque con Windows (clave Run del usuario).</summary>
public static class Arranque
{
    private const string Clave = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>
    /// 0.9.15: al arrancar con Windows lleva «/arranque»: así, abriéndolo tú a mano se abre la ventana (antes solo salía el panelito y
    /// parecía que no se había abierto nada) y al encender el PC no.
    /// </summary>
    public const string Argumento = "/arranque";
    public static string Valor(string exe) => $"\"{exe}\" {Argumento}";
    public static bool ConWindows => Environment.GetCommandLineArgs().Any(a => a.Equals(Argumento, StringComparison.OrdinalIgnoreCase));

    /// <summary>Si está puesto pero apunta a otro .exe (otra carpeta, una versión vieja), se pone este.</summary>
    public static void Reparar()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Clave, true);
            if (k?.GetValue("AlfaWars") is string actual && Environment.ProcessPath is { } yo
                && actual != Valor(yo)   // 0.9.15: también si le falta «/arranque» (de versiones anteriores)
                && !Path.GetFileName(yo).StartsWith("Instalar", StringComparison.OrdinalIgnoreCase)
                // Solo la copia instalada: una copia suelta (de pruebas, en Descargas) no cambia tu inicio con Windows
                && Instalacion.Motor.Instalada() is { } inst
                && string.Equals(Path.GetFullPath(inst.carpeta).TrimEnd('\\'), Path.GetDirectoryName(yo), StringComparison.OrdinalIgnoreCase))
                k.SetValue("AlfaWars", Valor(yo));
        }
        catch { }
    }
    public static bool Activo
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(Clave); return k?.GetValue("AlfaWars") is not null; }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Clave);
            if (value) k.SetValue("AlfaWars", Valor(Environment.ProcessPath!));
            else k.DeleteValue("AlfaWars", false);
        }
    }
}
