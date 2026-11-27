using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AlfaWars.Datos;
using AlfaWars.Guias;
using AlfaWars.Objetivos;

namespace AlfaWars.Interfaz;

public sealed record FilaVM(int Id, string Nombre, string Rareza, string Tipo, int Nivel, string Icono);
public sealed record ObjetivoVM(int Id, string Nombre, string Icono, double Avance, string Resumen, string Activo);
public sealed record PasoVM(string Numero, string Icono, string Texto, string Nota);
public sealed record CompraVM(string Icono, string Texto, string Precio);

public partial class VentanaAlfa : Window
{
    private readonly DispatcherTimer _esperaBusqueda = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private FilaVM? _seleccion;
    private NodoRuta? _rutaFicha;
    private bool _iniciando = true;

    public VentanaAlfa()
    {
        InitializeComponent();
        PieVersion.Text = $"Alfa Wars {typeof(App).Assembly.GetName().Version?.ToString(3)} · toxic3000 · La Jauría";
        _esperaBusqueda.Tick += (_, _) => { _esperaBusqueda.Stop(); Filtrar(); };

        FiltroTipo.ItemsSource = new[] { "Todo tipo" }.Concat(Textos.Tipos.Values.Distinct().OrderBy(x => x)).ToList();
        FiltroRareza.ItemsSource = new[] { "Toda rareza" }.Concat(Textos.Rarezas.Values.Select(r => r.nombre)).ToList();
        FiltroTipo.SelectedIndex = 0; FiltroRareza.SelectedIndex = 0;

        Opacidad.Value = Estado.Ajustes.Opacidad;
        OcultarMapa.IsChecked = Estado.Ajustes.OcultarConMapa;
        ListaGuias.ItemsSource = CargadorGuias.CargarTodas(Guias.Rutas.GuiasIncluidas, Guias.Rutas.GuiasUsuario);

        Estado.Cambio += Refrescar;
        Closed += (_, _) => Estado.Cambio -= Refrescar;
        _iniciando = false;
        Refrescar();
    }

    // ---------------- general ----------------

    private void Refrescar()
    {
        var c = Estado.Cuenta;
        CabCuenta.Text = c is null ? "Sin API key" : c.Cuenta;
        CabDetalle.Text = c is null ? "Ajustes → API key para ver tu progreso" : $"{c.LogrosHechos.Count:N0} logros · {c.Objetos.Values.Sum():N0} objetos · act. {c.Fecha:HH:mm}";

        var cat = Estado.Catalogo;
        bool hay = cat is not null;
        CatTitulo.Text = hay ? $"Enciclopedia lista: {cat!.Objetos.Count:N0} objetos" : "La enciclopedia todavía no está en este equipo";
        CatSub.Text = hay ? $"{cat!.Recetas.Count:N0} recetas y {cat.Logros.Count:N0} logros y colecciones · descargada el {cat.Fecha:dd/MM/yyyy}"
                          : "Se descarga una vez de la API oficial: todos los objetos, recetas, logros y colecciones del juego (unos 2 minutos).";
        BotonDescargar.Content = hay ? "⟳  Actualizar" : "⬇  Descargar enciclopedia";
        AjCatalogo.Text = CatSub.Text;
        PieEstado.Text = hay ? "Enciclopedia cargada" : "Falta descargar la enciclopedia";

        PintarInicio();
        PintarObjetivos();
        if (_seleccion is not null && PagEnciclopedia.Visibility == Visibility.Visible) MostrarFicha(_seleccion);
    }

    private void Tab_Cambio(object s, RoutedEventArgs e)
    {
        if (_iniciando || PagInicio is null) return;
        PagInicio.Visibility = Vis(TabInicio);
        PagEnciclopedia.Visibility = Vis(TabEnciclopedia);
        PagObjetivos.Visibility = Vis(TabObjetivos);
        PagGuias.Visibility = Vis(TabGuias);
        PagAjustes.Visibility = Vis(TabAjustes);
        if (TabEnciclopedia.IsChecked == true && Lista.ItemsSource is null) Filtrar();
        static Visibility Vis(RadioButton r) => r.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void IrEnciclopedia_Click(object s, RoutedEventArgs e) => TabEnciclopedia.IsChecked = true;
    private void IrObjetivos_Click(object s, RoutedEventArgs e) => TabObjetivos.IsChecked = true;
    private void IrGuias_Click(object s, RoutedEventArgs e) => TabGuias.IsChecked = true;

    private void Clave_Click(object s, RoutedEventArgs e)
    {
        new VentanaClave { Owner = this }.ShowDialog();
        _ = Estado.Actualizar();
    }

    private async void Actualizar_Click(object s, RoutedEventArgs e) => await Estado.Actualizar();

    // ---------------- catálogo ----------------

    private async void Descargar_Click(object s, RoutedEventArgs e)
    {
        BotonDescargar.IsEnabled = false;
        CatBarra.Visibility = Visibility.Visible;
        TabInicio.IsChecked = true;
        try
        {
            var prog = new Progress<(string fase, double avance)>(p =>
            {
                CatTitulo.Text = $"Descargando: {p.fase}…";
                CatBarra.Value = p.avance;
                PieEstado.Text = $"{p.fase} {p.avance:P0}";
            });
            Estado.Catalogo = await Task.Run(() => Catalogo.Descargar(prog));
            Lista.ItemsSource = null;
            Estado.Avisar();
        }
        catch (Exception ex) { CatTitulo.Text = "No se pudo descargar: " + ex.Message; }
        finally { BotonDescargar.IsEnabled = true; CatBarra.Visibility = Visibility.Collapsed; }
    }

    // ---------------- enciclopedia ----------------

    private void BuscarArriba_Cambio(object s, TextChangedEventArgs e)
    {
        PistaBuscar.Visibility = BuscarArriba.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        if (BuscarArriba.Text.Length == 0) return;
        TabEnciclopedia.IsChecked = true;
        Buscar.Text = BuscarArriba.Text;
    }

    private void Buscar_Cambio(object s, TextChangedEventArgs e) { _esperaBusqueda.Stop(); _esperaBusqueda.Start(); }
    private void Filtro_Cambio(object s, SelectionChangedEventArgs e) { if (!_iniciando) Filtrar(); }

    private void Filtrar()
    {
        var cat = Estado.Catalogo;
        if (cat is null) { Resultados.Text = "Primero descarga la enciclopedia en Inicio."; Lista.ItemsSource = Array.Empty<FilaVM>(); return; }

        var texto = Buscar.Text.Trim();
        var cmp = CultureInfo.InvariantCulture.CompareInfo;
        string? tipo = FiltroTipo.SelectedIndex > 0 ? (string)FiltroTipo.SelectedItem : null;
        string? rareza = FiltroRareza.SelectedIndex > 0 ? Textos.Rarezas.First(r => r.Value.nombre == (string)FiltroRareza.SelectedItem).Key : null;

        var q = cat.Objetos.Where(o => o.Nombre.Length > 0
            && (texto.Length == 0 || cmp.IndexOf(o.Nombre, texto, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
            && (tipo is null || Textos.Tipo(o.Tipo) == tipo)
            && (rareza is null || o.Rareza == rareza));
        if (texto.Length > 0) q = q.OrderBy(o => cmp.IsPrefix(o.Nombre, texto, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) ? 0 : 1).ThenBy(o => o.Nombre.Length);
        else q = q.OrderByDescending(o => o.Rareza == "Legendary").ThenBy(o => o.Nombre);

        var lista = q.Take(400).Select(o => new FilaVM(o.Id, o.Nombre, o.Rareza, Textos.Tipo(o.Tipo), o.Nivel, o.Icono)).ToList();
        Lista.ItemsSource = lista;
        Resultados.Text = lista.Count >= 400 ? "Más de 400 resultados: escribe más para afinar" : $"{lista.Count} resultados";
    }

    private void Lista_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (Lista.SelectedItem is FilaVM f) MostrarFicha(f);
    }

    private void MostrarFicha(FilaVM f)
    {
        _seleccion = f;
        FichaVacia.Visibility = Visibility.Collapsed;
        Ficha.Visibility = Visibility.Visible;
        FichaNombre.Text = f.Nombre;
        FichaNombre.Foreground = (System.Windows.Media.Brush)new ColorRareza().Convert(f.Rareza, null!, null!, null!);
        FichaMarco.BorderBrush = FichaNombre.Foreground;
        FichaTipo.Text = $"{f.Tipo.ToUpperInvariant()} · {Textos.Rarezas.GetValueOrDefault(f.Rareza).nombre?.ToUpperInvariant()}";
        FichaIcono.Source = Imagen(f.Icono);
        FichaCoste.Text = "";

        _rutaFicha = Estado.Ruta(f.Id);
        Arbol.ItemsSource = _rutaFicha is null ? null : new[] { _rutaFicha };

        FichaChips.Children.Clear();
        var cat = Estado.Catalogo!;
        if (cat.RecetasDe.TryGetValue(f.Id, out var rs)) FichaChips.Children.Add(rs.Any(r => r.Forja) ? Chip.Crear("Forja Mística", "#B57BFF") : Chip.Crear("Se fabrica", "#62A4DA"));
        if (cat.LogrosQueDan.ContainsKey(f.Id)) FichaChips.Children.Add(Chip.Crear("Premio de colección", "#E0B04B"));
        if (cat.Buscar(f.Id) is { Ligado: true }) FichaChips.Children.Add(Chip.Crear("Ligado a la cuenta", "#8F998F"));
        else FichaChips.Children.Add(Chip.Crear("Se vende en el Bazar", "#FFA405"));
        if (_rutaFicha is not null && Estado.Cuenta is not null)
            FichaChips.Children.Add(Chip.Crear(_rutaFicha.Hecho ? "Ya lo tienes" : $"Llevas {Estado.Avance(_rutaFicha):P0}", "#8BE04E"));
        else if (Estado.Cuenta is null) FichaChips.Children.Add(Chip.Crear("Sin API key: no sé qué tienes", "#8F998F"));

        BotonSeguir.Content = Estado.Ajustes.Objetivos.Contains(f.Id) ? "✔  Ya lo sigues" : "🎯  Seguir este objetivo";
    }

    private void Seguir_Click(object s, RoutedEventArgs e)
    {
        if (_seleccion is null) return;
        if (!Estado.Ajustes.Objetivos.Contains(_seleccion.Id)) Estado.Ajustes.Objetivos.Add(_seleccion.Id);
        Estado.Ajustes.ObjetivoActivo = _seleccion.Id;
        Estado.Ajustes.Guardar();
        Estado.Avisar();
        TabObjetivos.IsChecked = true;
        ListaObjetivos.SelectedItem = ((List<ObjetivoVM>)ListaObjetivos.ItemsSource).FirstOrDefault(o => o.Id == _seleccion.Id);
    }

    private void Wiki_Click(object s, RoutedEventArgs e)
    {
        if (_seleccion is null) return;
        // La wiki oficial reconoce los códigos de chat de objeto en su buscador: 0x02, cantidad, id (3 bytes LE), 0x00.
        var b = BitConverter.GetBytes(_seleccion.Id);
        var codigo = Convert.ToBase64String(new byte[] { 2, 1, b[0], b[1], b[2], 0 });
        Abrir($"https://wiki.guildwars2.com/index.php?search={Uri.EscapeDataString($"[&{codigo}]")}");
    }

    private async void Precios_Click(object s, RoutedEventArgs e)
    {
        if (_rutaFicha is null) return;
        BotonPrecios.IsEnabled = false;
        FichaCoste.Text = "Consultando el Bazar…";
        long total = await GeneradorRuta.PonerPrecios(_rutaFicha);
        var compra = GeneradorRuta.ListaCompra(_rutaFicha);
        FichaCoste.Text = total > 0 ? $"Comprar lo que falta en el Bazar: ~{GeneradorRuta.Moneda(total)} ({compra.Count} materiales)" : "No hay nada que comprar en el Bazar.";
        Arbol.ItemsSource = null; Arbol.ItemsSource = new[] { _rutaFicha };
        BotonPrecios.IsEnabled = true;
    }

    // ---------------- objetivos ----------------

    private void PintarObjetivos()
    {
        var cat = Estado.Catalogo;
        var activo = Estado.Ajustes.ObjetivoActivo;
        var lista = new List<ObjetivoVM>();
        if (cat is not null)
            foreach (var id in Estado.Ajustes.Objetivos)
            {
                var ruta = Estado.Ruta(id)!;
                var pasos = GeneradorRuta.Pasos(ruta);
                lista.Add(new ObjetivoVM(id, ruta.Nombre, ruta.Icono, Estado.Avance(ruta),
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
        var ruta = Estado.Ruta(o.Id)!;
        var pasos = GeneradorRuta.Pasos(ruta);
        ObjTitulo.Text = ruta.Nombre;
        double av = Estado.Avance(ruta);
        ObjResumen.Text = ruta.Hecho ? "¡Ya lo tienes!" : $"{pasos.Count} pasos pendientes · llevas {av:P0}"
            + (Estado.Cuenta is null ? " · conecta la API key para descontar lo que ya tienes" : "");
        int llenas = (int)Math.Round(av * 10);
        ObjPatitas.Text = string.Concat(Enumerable.Range(0, 10).Select(i => i < llenas ? "🐾" : "·  "));

        ListaPasos.ItemsSource = pasos.Select((p, i) => new PasoVM($"{i + 1}.", p.Nodo.Icono, p.Texto, p.Nota)).ToList();
        ObjCoste.Text = "Consultando el Bazar…";
        long total = await GeneradorRuta.PonerPrecios(ruta);
        if (ListaObjetivos.SelectedItem != o) return;
        var compra = GeneradorRuta.ListaCompra(ruta);
        ListaCompra.ItemsSource = compra.Select(c => new CompraVM(c.nodo.Icono, $"{c.faltan:N0} × {c.nodo.Nombre}",
            c.precio is int p ? GeneradorRuta.Moneda((long)p * c.faltan) : "—")).ToList();
        ObjCoste.Text = total > 0 ? $"Total en el Bazar: ~{GeneradorRuta.Moneda(total)}" : "Nada que comprar en el Bazar.";
        ListaPasos.ItemsSource = GeneradorRuta.Pasos(ruta).Select((p, i) => new PasoVM($"{i + 1}.", p.Nodo.Icono, p.Texto, p.Nota)).ToList();
    }

    private void Activar_Click(object s, RoutedEventArgs e)
    {
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        Estado.Ajustes.ObjetivoActivo = o.Id;
        Estado.Ajustes.Guardar();
        Estado.Avisar();
    }

    private void Quitar_Click(object s, RoutedEventArgs e)
    {
        if (ListaObjetivos.SelectedItem is not ObjetivoVM o) return;
        Estado.Ajustes.Objetivos.Remove(o.Id);
        if (Estado.Ajustes.ObjetivoActivo == o.Id) Estado.Ajustes.ObjetivoActivo = Estado.Ajustes.Objetivos.FirstOrDefault() is int x and > 0 ? x : null;
        Estado.Ajustes.Guardar();
        Estado.Avisar();
    }

    private void PintarInicio()
    {
        var id = Estado.Ajustes.ObjetivoActivo;
        var ruta = id is int i ? Estado.Ruta(i) : null;
        if (ruta is null)
        {
            InicioTitulo.Text = "Aún no sigues ningún objeto";
            InicioBarra.Value = 0; InicioSiguiente.Text = ""; InicioIcono.Source = null;
            return;
        }
        var pasos = GeneradorRuta.Pasos(ruta);
        InicioTitulo.Text = ruta.Nombre;
        InicioIcono.Source = Imagen(ruta.Icono);
        InicioBarra.Value = Estado.Avance(ruta);
        InicioSub.Text = ruta.Hecho ? "¡Conseguido! Elige tu siguiente objetivo." : $"Llevas {InicioBarra.Value:P0}. Quedan {pasos.Count} pasos; el panel del juego te dice el siguiente.";
        InicioSiguiente.Text = pasos.Count > 0 ? $"Siguiente: {pasos[0].Texto}" : "";
    }

    // ---------------- guías y ajustes ----------------

    private void UsarGuia_Click(object s, RoutedEventArgs e)
    {
        if (ListaGuias.SelectedItem is Guia g) { Estado.ElegirGuia(g); PieEstado.Text = $"Guía «{g.Titulo}» en el panel"; }
    }

    private void Opacidad_Cambio(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_iniciando) return;
        Estado.Ajustes.Opacidad = e.NewValue;
        Estado.Ajustes.Guardar();
        Estado.Avisar();
    }

    private void OcultarMapa_Click(object s, RoutedEventArgs e)
    {
        Estado.Ajustes.OcultarConMapa = OcultarMapa.IsChecked == true;
        Estado.Ajustes.Guardar();
    }

    public static System.Windows.Media.ImageSource? Imagen(string url)
    {
        if (string.IsNullOrEmpty(url)) return null;
        try { return new System.Windows.Media.Imaging.BitmapImage(new Uri(url)); } catch { return null; }
    }

    private static void Abrir(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}

