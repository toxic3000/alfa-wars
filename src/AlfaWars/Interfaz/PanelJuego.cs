using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AlfaWars.Eventos;

namespace AlfaWars.Interfaz;

/// <summary>Panel del juego 2.0: eventos, avisos en cola con historial, modo atravesable, escala, bloqueo y reglas para ocultarse.</summary>
public partial class Panel
{
    // ---------------- avisos en cola ----------------

    private readonly Queue<string> _colaAvisos = new();
    private readonly List<(DateTime hora, string texto)> _historial = new();
    private DispatcherTimer? _relojAviso;

    /// <summary>Historial de los últimos avisos (para la pestaña Inicio y el tooltip del panel).</summary>
    public static IReadOnlyList<(DateTime hora, string texto)> Historial => _instancia?._historial ?? new();
    private static Panel? _instancia;

    private void Avisar(string texto)
    {
        _historial.Insert(0, (DateTime.Now, texto));
        if (_historial.Count > 20) _historial.RemoveAt(_historial.Count - 1);
        Aviso.ToolTip = string.Join("\n", _historial.Select(h => $"{h.hora:HH:mm}  {h.texto}"));
        _colaAvisos.Enqueue(texto);
        if (_relojAviso is null) SiguienteAviso();
    }

    private void SiguienteAviso()
    {
        if (_colaAvisos.Count == 0) { Aviso.Visibility = Visibility.Collapsed; _relojAviso = null; return; }
        Aviso.Text = _colaAvisos.Dequeue() + (_colaAvisos.Count > 0 ? $"   (+{_colaAvisos.Count})" : "");
        Aviso.Visibility = Visibility.Visible;
        // Con cola, cada aviso dura menos para no quedarse atrás
        _relojAviso = new DispatcherTimer { Interval = TimeSpan.FromSeconds(_colaAvisos.Count > 2 ? 2 : 4) };
        _relojAviso.Tick += (_, _) => { _relojAviso!.Stop(); SiguienteAviso(); };
        _relojAviso.Start();
    }

    private void Sonar(bool fuerte = false)
    {
        if (!_ajustes.Sonidos) return;
        (fuerte ? System.Media.SystemSounds.Exclamation : System.Media.SystemSounds.Asterisk).Play();
    }

    // ---------------- eventos ----------------

    private readonly HashSet<string> _avisados = new();
    private DateTime _ultimosEventos;

    /// <summary>Los próximos eventos: tus favoritos o, si no tienes, los jefes del mundo. Avisa N minutos antes de un favorito.</summary>
    private void PintarEventos()
    {
        var ahora = DateTime.UtcNow;
        if (ahora - _ultimosEventos < TimeSpan.FromSeconds(5)) return;
        _ultimosEventos = ahora;
        bool hayFav = _ajustes.EventosFavoritos.Count > 0;
        CajaEventos.Visibility = _ajustes.PanelVerEventos && !_ajustes.PanelCompacto ? Visibility.Visible : Visibility.Collapsed;

        // Avisos de favoritos (aunque la caja esté oculta)
        foreach (var o in Calendario.Proximos(ahora, Math.Max(1, _ajustes.AvisoEventosMin) / 60.0 + 0.01).Where(o => _ajustes.EventosFavoritos.Contains(o.Clave)))
        {
            var id = $"{o.Clave}@{o.InicioUtc:O}";
            if (o.InicioUtc <= ahora || !_avisados.Add(id)) continue;
            var donde = Calendario.Lugar(o.Fase.Chat) is { } l ? $" · {l.mapa}" : "";
            Avisar($"⏰ {o.Fase.Nombre} en {Math.Max(1, (int)Math.Ceiling((o.InicioUtc - ahora).TotalMinutes))} min{donde}");
            Sonar(true);
        }
        if (CajaEventos.Visibility != Visibility.Visible) return;

        var grupos = Calendario.Grupos.Where(g => hayFav || g.Id is "core-wb" or "core-hwb");
        var lista = Calendario.Proximos(ahora, 3, grupos)
            .Where(o => !hayFav || _ajustes.EventosFavoritos.Contains(o.Clave))
            .Where(o => o.Fase.Nombre is not ("Reset" or "Day" or "Night" or "Dawn" or "Dusk"))
            .Where(o => !Calendario.HechoHoy(o.Fase) || o.EnCurso(ahora))
            .Take(3).ToList();
        TituloEventos.Text = hayFav ? "TUS EVENTOS" : "PRÓXIMOS JEFES DEL MUNDO";
        ListaEventos.Children.Clear();
        foreach (var o in lista)
        {
            bool enCurso = o.EnCurso(ahora);
            var t = enCurso ? "ahora" : (o.InicioUtc - ahora).TotalMinutes < 60 ? $"{(int)Math.Ceiling((o.InicioUtc - ahora).TotalMinutes)} min" : o.InicioUtc.ToLocalTime().ToString("HH:mm");
            var fila = new DockPanel { Margin = new Thickness(0, 1, 0, 1) };
            var cuando = new TextBlock { Text = t, Width = 48, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Textos.Pincel(enCurso ? "#8BE04E" : "#E0B04B") };
            DockPanel.SetDock(cuando, Dock.Left);
            fila.Children.Add(cuando);
            var donde = Calendario.Lugar(o.Fase.Chat) is { } l ? l.mapa : Calendario.MapaEs(o.Grupo.Nombre);
            fila.Children.Add(new TextBlock { Text = $"{o.Fase.Nombre} · {donde}", FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = o.Fase.Chat is null ? null : $"{o.Fase.Chat} (clic en la caja: pestaña Eventos)" });
            ListaEventos.Children.Add(fila);
        }
        if (lista.Count == 0) ListaEventos.Children.Add(new TextBlock { Text = "Nada en las próximas 3 horas.", FontSize = 11, Foreground = (Brush)FindResource("Tenue") });
    }

    private void Eventos_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_ventana is null || !_ventana.IsLoaded || !_ventana.IsVisible) AbrirVentana();
        _ventana?.IrAEventos();
    }

    // ---------------- secciones, escala, bloqueo ----------------

    private void AplicarPanel()
    {
        _instancia = this;
        var compacto = _ajustes.PanelCompacto;
        Estado.Visibility = EstadoApi.Visibility = FilaOro.Visibility = _ajustes.PanelVerEstado && !compacto ? Visibility.Visible : Visibility.Collapsed;
        CajaGuia.Visibility = _ajustes.PanelVerGuia || Explorador_Activo ? Visibility.Visible : Visibility.Collapsed;
        if (!_ajustes.PanelVerObjetivo) CajaObjetivo.Visibility = Visibility.Collapsed;
        double e = Math.Clamp(_ajustes.PanelEscala, 0.7, 1.6);
        Marco.LayoutTransform = Math.Abs(e - 1) < 0.01 ? Transform.Identity : new ScaleTransform(e, e);
        Candado.Visibility = _ajustes.PanelBloqueado ? Visibility.Visible : Visibility.Collapsed;
        Opacity = _ajustes.Opacidad;
        AplicarAtravesable();
        _ultimosEventos = DateTime.MinValue;
        PintarEventos();
    }

    private static bool Explorador_Activo => Exploracion.Explorador.Activo;

    /// <summary>Si el panel quedó fuera de las pantallas (otro monitor, otra resolución), lo devuelve a la vista.</summary>
    private void MantenerEnPantalla()
    {
        double x = SystemParameters.VirtualScreenLeft, y = SystemParameters.VirtualScreenTop;
        double w = SystemParameters.VirtualScreenWidth, h = SystemParameters.VirtualScreenHeight;
        if (Left < x - 300 || Left > x + w - 60 || Top < y - 10 || Top > y + h - 40)
        {
            Left = x + 40; Top = y + 200;
            _ajustes.PanelX = Left; _ajustes.PanelY = Top; _ajustes.Guardar();
        }
    }

    private void MenuPanel()
    {
        var m = new ContextMenu();
        MenuItem Opcion(string texto, bool marcado, Action alPulsar)
        {
            var i = new MenuItem { Header = texto, IsCheckable = true, IsChecked = marcado };
            i.Click += (_, _) => { alPulsar(); _ajustes.Guardar(); AplicarPanel(); AplicarCompacto(); PintarObjetivo(); };
            return i;
        }
        m.Items.Add(Opcion("Bloquear posición", _ajustes.PanelBloqueado, () => _ajustes.PanelBloqueado = !_ajustes.PanelBloqueado));
        m.Items.Add(Opcion("Atravesable: los clics van al juego (Ctrl+Alt+T)", _ajustes.PanelAtravesable, () => _ajustes.PanelAtravesable = !_ajustes.PanelAtravesable));
        m.Items.Add(Opcion("Modo compacto", _ajustes.PanelCompacto, () => _ajustes.PanelCompacto = !_ajustes.PanelCompacto));
        m.Items.Add(new Separator());
        m.Items.Add(Opcion("Ver personaje, API y oro", _ajustes.PanelVerEstado, () => _ajustes.PanelVerEstado = !_ajustes.PanelVerEstado));
        m.Items.Add(Opcion("Ver objetivo", _ajustes.PanelVerObjetivo, () => _ajustes.PanelVerObjetivo = !_ajustes.PanelVerObjetivo));
        m.Items.Add(Opcion("Ver guía y flecha", _ajustes.PanelVerGuia, () => _ajustes.PanelVerGuia = !_ajustes.PanelVerGuia));
        m.Items.Add(Opcion("Ver próximos eventos", _ajustes.PanelVerEventos, () => _ajustes.PanelVerEventos = !_ajustes.PanelVerEventos));
        m.Items.Add(new Separator());
        var tam = new MenuItem { Header = "Tamaño" };
        foreach (var (n, v) in new[] { ("80 %", 0.8), ("90 %", 0.9), ("100 %", 1.0), ("115 %", 1.15), ("130 %", 1.3), ("150 %", 1.5) })
            tam.Items.Add(Opcion(n, Math.Abs(_ajustes.PanelEscala - v) < 0.01, () => _ajustes.PanelEscala = v));
        m.Items.Add(tam);
        m.Items.Add(Opcion("Ocultar si Guild Wars 2 no está en primer plano", _ajustes.OcultarSinJuego, () => _ajustes.OcultarSinJuego = !_ajustes.OcultarSinJuego));
        m.Items.Add(Opcion("Ocultar en combate", _ajustes.OcultarEnCombate, () => _ajustes.OcultarEnCombate = !_ajustes.OcultarEnCombate));
        m.Items.Add(Opcion("Ocultar con el mapa abierto", _ajustes.OcultarConMapa, () => _ajustes.OcultarConMapa = !_ajustes.OcultarConMapa));
        m.Items.Add(Opcion("Sonidos", _ajustes.Sonidos, () => _ajustes.Sonidos = !_ajustes.Sonidos));
        m.Items.Add(new Separator());
        var hist = new MenuItem { Header = "Últimos avisos" };
        foreach (var (hora, texto) in _historial.Take(10)) hist.Items.Add(new MenuItem { Header = $"{hora:HH:mm}  {texto}", IsEnabled = false });
        if (_historial.Count == 0) hist.Items.Add(new MenuItem { Header = "(ninguno todavía)", IsEnabled = false });
        m.Items.Add(hist);
        var centrar = new MenuItem { Header = "Volver a la posición inicial" };
        centrar.Click += (_, _) => { Left = SystemParameters.VirtualScreenLeft + 40; Top = SystemParameters.VirtualScreenTop + 200; _ajustes.PanelX = Left; _ajustes.PanelY = Top; _ajustes.Guardar(); };
        m.Items.Add(centrar);
        Cabecera.ContextMenu = m;
        m.IsOpen = true;
    }

    // ---------------- atravesable ----------------

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr h, int i, int v);
    private const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x08000000;

    private void AplicarAtravesable()
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h == IntPtr.Zero) return;
        int estilo = GetWindowLong(h, GWL_EXSTYLE) | WS_EX_NOACTIVATE;   // el panel nunca roba el foco al juego
        estilo = _ajustes.PanelAtravesable ? estilo | WS_EX_TRANSPARENT | WS_EX_LAYERED : estilo & ~WS_EX_TRANSPARENT;
        SetWindowLong(h, GWL_EXSTYLE, estilo);
        Marco.BorderBrush = _ajustes.PanelAtravesable ? Textos.Pincel("#4BC0C0") : (Brush)FindResource("Borde");
    }

    private void CambiarAtravesable()
    {
        _ajustes.PanelAtravesable = !_ajustes.PanelAtravesable;
        _ajustes.Guardar();
        AplicarAtravesable();
        Avisar(_ajustes.PanelAtravesable ? "👻 Panel atravesable: Ctrl+Alt+T para volver a usarlo" : "✋ Panel normal: ya puedes hacer clic en él");
    }

    // ---------------- ¿está el juego delante? ----------------

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    private uint _pidVisto;
    private bool _pidEsJuego;
    private static readonly uint PidPropio = (uint)Environment.ProcessId;

    /// <summary>True si la ventana activa es Guild Wars 2 o la propia Alfa Wars.</summary>
    internal bool JuegoDelante()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
        if (pid == PidPropio) return true;
        if (pid != _pidVisto)
        {
            _pidVisto = pid;
            try { using var p = Process.GetProcessById((int)pid); _pidEsJuego = EsProcesoJuego(p.ProcessName); }
            catch { _pidEsJuego = false; }
        }
        return _pidEsJuego;
    }

    internal static bool EsProcesoJuego(string nombre) => nombre.StartsWith("Gw2", StringComparison.OrdinalIgnoreCase);

    /// <summary>Reglas para ocultar el panel (todas opcionales salvo Ctrl+Alt+O).</summary>
    internal static bool DebeOcultarse(Guias.Progreso a, bool ocultoPorUsuario, Juego.EstadoJugador? j, bool juegoDelante) =>
        ocultoPorUsuario
        || (a.OcultarConMapa && j?.MapaAbierto == true)
        || (a.OcultarEnCombate && j?.EnCombate == true)
        || (a.OcultarSinJuego && j is not null && !juegoDelante);
}
