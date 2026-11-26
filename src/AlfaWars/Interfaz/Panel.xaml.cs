using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using AlfaWars.Guias;
using AlfaWars.Juego;

namespace AlfaWars.Interfaz;

public partial class Panel : Window
{
    private readonly EnlaceMumble _enlace = new();
    private readonly MotorGuia _motor = new();
    private readonly Progreso _progreso = Progreso.Cargar();
    private readonly DispatcherTimer _reloj = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private EstadoJugador? _jugador;
    private bool _cargando;

    public Panel()
    {
        InitializeComponent();
        Left = _progreso.PanelX;
        Top = _progreso.PanelY;

        ListaGuias.ItemsSource = CargadorGuias.CargarTodas(Rutas.GuiasIncluidas, Rutas.GuiasUsuario);
        _reloj.Tick += (_, _) => Actualizar();
        _reloj.Start();
        Pintar();
    }

    private void Actualizar()
    {
        var antes = _jugador?.Personaje;
        _jugador = _enlace.Leer();

        if (_jugador is null) { Estado.Text = "Esperando a Guild Wars 2…"; Flecha.Visibility = Visibility.Hidden; Distancia.Text = ""; return; }
        Estado.Text = $"{_jugador.Personaje} · mapa {_jugador.MapaId}" + (_jugador.EnCombate ? " · en combate" : "");

        if (_jugador.Personaje != antes) RestaurarProgreso();
        if (_motor.Actualizar(_jugador)) { GuardarProgreso(); System.Media.SystemSounds.Asterisk.Play(); }
        Pintar();
    }

    private void Pintar()
    {
        var p = _motor.Actual;
        if (_motor.Guia is null) { Contador.Text = ""; TextoPaso.Text = "Elige una guía para empezar."; NotaPaso.Text = ""; return; }
        if (_motor.Terminada) { Contador.Text = "Guía completada"; TextoPaso.Text = "¡Bien hecho! 🐺"; NotaPaso.Text = ""; Flecha.Visibility = Visibility.Hidden; Distancia.Text = ""; return; }

        Contador.Text = $"Paso {_motor.Indice + 1} de {_motor.Guia.Pasos.Count}";
        TextoPaso.Text = p!.Texto;
        NotaPaso.Text = p.Nota ?? "";

        var r = _jugador is null ? null : MotorGuia.Rumbo(_jugador, p);
        if (r is null)
        {
            Flecha.Visibility = Visibility.Hidden;
            Distancia.Text = p.Mapa is uint m && _jugador is not null && m != _jugador.MapaId ? $"Viaja al mapa {m}" : "";
        }
        else
        {
            Flecha.Visibility = Visibility.Visible;
            Giro.Angle = r.Value.angulo;
            Distancia.Text = $"{r.Value.distancia:0} m";
        }
    }

    private void RestaurarProgreso()
    {
        if (_jugador is null || !_progreso.PorPersonaje.TryGetValue(_jugador.Personaje, out var marca)) return;
        var guia = ((List<Guia>)ListaGuias.ItemsSource).FirstOrDefault(g => g.Id == marca.Guia);
        if (guia is null) return;
        _cargando = true;
        ListaGuias.SelectedItem = guia;
        _cargando = false;
        _motor.Iniciar(guia, marca.Paso);
    }

    private void GuardarProgreso()
    {
        if (_motor.Guia is null) return;
        var clave = string.IsNullOrEmpty(_jugador?.Personaje) ? "(sin personaje)" : _jugador!.Personaje;
        _progreso.PorPersonaje[clave] = new Progreso.Marca(_motor.Guia.Id, _motor.Indice);
        _progreso.Guardar();
    }

    private void ListaGuias_Cambio(object sender, SelectionChangedEventArgs e)
    {
        if (_cargando || ListaGuias.SelectedItem is not Guia g) return;
        _motor.Iniciar(g);
        GuardarProgreso();
        Pintar();
    }

    private void Anterior_Click(object s, RoutedEventArgs e) { _motor.Anterior(); GuardarProgreso(); Pintar(); }
    private void Siguiente_Click(object s, RoutedEventArgs e) { _motor.Siguiente(); GuardarProgreso(); Pintar(); }

    private void Grabar_Click(object s, RoutedEventArgs e)
    {
        if (_jugador is null) { MessageBox.Show("Abre Guild Wars 2 y entra con un personaje.", "Alfa Wars"); return; }
        var c = CultureInfo.InvariantCulture;
        var json = $"{{ \"texto\": \"\", \"mapa\": {_jugador.MapaId}, \"destino\": [{_jugador.X.ToString("0.0", c)}, {_jugador.Y.ToString("0.0", c)}, {_jugador.Z.ToString("0.0", c)}], \"radio\": 8 }},";
        Clipboard.SetText(json);
        Estado.Text = "Punto copiado al portapapeles";
    }

    private void Cabecera_Arrastrar(object s, MouseButtonEventArgs e)
    {
        DragMove();
        _progreso.PanelX = Left; _progreso.PanelY = Top; _progreso.Guardar();
    }

    private void Plegar_Click(object s, RoutedEventArgs e) =>
        Cuerpo.Visibility = Cuerpo.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

    private void Cerrar_Click(object s, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e) { _reloj.Stop(); _enlace.Dispose(); base.OnClosed(e); }
}
