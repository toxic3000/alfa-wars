using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Guias;
using AlfaWars.Juego;
using AlfaWars.Objetivos;
using AlfaWars.Exploracion;
using AlfaWars.Eventos;

namespace AlfaWars.Interfaz;

public partial class Panel : Window
{
    private readonly EnlaceMumble _enlace = new();
    private readonly MotorGuia _motor = new();
    private readonly Progreso _ajustes = AlfaWars.Estado.Ajustes;
    private readonly DispatcherTimer _reloj = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly DispatcherTimer _relojApi = new() { Interval = TimeSpan.FromSeconds(60) };
    private readonly List<Guia> _guias = CargadorGuias.CargarTodas(Guias.Rutas.GuiasIncluidas, Guias.Rutas.GuiasUsuario);
    private VentanaAlfa? _ventana;
    private EstadoJugador? _jugador;
    private bool _leyendoApi, _ocultoPorUsuario = true, _completando;   // 3.1: el panel es el menú del lobo dentro del juego: empieza cerrado
    private Superposicion? _superposicion;
    /// <summary>3.2: lo de dentro del juego (para calibrar desde Ajustes).</summary>
    internal Superposicion? EnJuego => _superposicion;
    internal bool Grabando => _grabadora.Grabando;   // 3.8
    /// <summary>3.2: ¿funciona Ctrl+Alt+C? (otro programa puede tenerlo, o chocar con AltGr). Sin él no se puede calibrar.</summary>
    internal bool CalibrarPosible => !_atajosOcupados.Contains(11) && !_atajosChocan.Contains(11);

    public Panel()
    {
        InitializeComponent();
        // Un poco transparentes, como antes, pero con los colores del tema (y al cambiar de tema, al momento)
        void Fondos()
        {
            Marco.Background = Temas.ConAlfa((Brush)FindResource("Fondo"), 0xEE);
            Cabecera.Background = Temas.ConAlfa((Brush)FindResource("Fondo2"), 0xF0);
        }
        Fondos();
        Temas.Cambiado += Fondos;
        Closed += (_, _) => Temas.Cambiado -= Fondos;
        Left = _ajustes.PanelX;
        Top = _ajustes.PanelY;
        Cuerpo.Visibility = _ajustes.PanelPlegado ? Visibility.Collapsed : Visibility.Visible;
        Opacity = 0;   // 3.1: el panel es el menú del lobo: no se ve al arrancar (sin esto, asomaba un momento)

        AlfaWars.Estado.Cambio += () => { PintarObjetivo(); PintarCuenta(); AplicarCompacto(); AplicarPanel(); };
        AlfaWars.Estado.PanelCambiado += () => { AplicarCompacto(); AplicarPanel(); };
        AlfaWars.Estado.GuiaElegida += g => { _motor.Iniciar(g); GuardarProgreso(); Pintar(); };
        AlfaWars.Estado.PedirActualizar += LeerApi;
        // Llegaron los personajes que se pidieron aparte: se vuelve a leer la cuenta con ellos (o al terminar la lectura en curso)
        ClienteGw2.PersonajesRenovados += () => Dispatcher.BeginInvoke(async () => { if (_leyendoApi) _releer = true; else await LeerApi(); });

        _reloj.Tick += (_, _) => Actualizar();
        _reloj.Start();
        // Con el juego cerrado y la ventana oculta no cambia casi nada: se lee cada 5 min en vez de cada minuto
        _relojApi.Tick += async (_, _) =>
        {
            if (TocaLeer(_jugador is not null, _ventana is { IsLoaded: true, IsVisible: true }, DateTime.UtcNow - _ultimaLectura)) await LeerApi();
        };
        _relojApi.Start();
        Loaded += async (_, _) =>
        {
            MantenerEnPantalla();
            // 0.9.10: si crece y se sale por abajo, sube; y si cambian las pantallas (resolución, monitor, pantalla completa), vuelve
            SizeChanged += (_, _) => NoSalirsePorAbajo();
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += AlCambiarPantallas;
            Closed += (_, _) => Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= AlCambiarPantallas;
            RegistrarAtajos();
            AplicarPanel();
            CrearBandeja();
            _ajustes.MoverLobo33(); _ajustes.MoverLobo36(); _ajustes.MoverLobo37();
            _superposicion = new Superposicion(AlternarMenu, _enlace.LeerCamara); CrearGuiaJuego();   // 3.1: el lobo y la ruta dentro del juego
            Closed += (_, _) => _superposicion?.Cerrar();
            MouseEnter += (_, _) => Desvanecer(false);
            MouseLeave += (_, _) => Desvanecer(true);
            Cabecera.MouseRightButtonUp += (_, e) => { MenuPanel(); e.Handled = true; };
            Diagnostico.Marca("panel visible");
            // La enciclopedia (≈ 75.000 objetos) se carga en segundo plano: el panel no espera por ella
            // Tus datos de la última vez, al instante (la API tarda 3–10 s): se ven marcados como «guardados» hasta que llegan los nuevos
            var claveGuardada = AlmacenClave.Cargar();
            // La primera lectura de la cuenta empieza en cuanto se ve el panel, mientras se cargan la enciclopedia y los mapas
            // (antes esperaba a todo eso). No antes: al arrancar le quitaba tiempo al panel.
            var tGuardada = claveGuardada is null ? Task.FromResult<DatosCuenta?>(null) : Task.Run(() => CuentaGuardada.Cargar(claveGuardada));
            // 0.9.11: con tus datos guardados como «anterior»: si una parte falla al arrancar (429, 503), se rellena con lo guardado.
            // Antes se leía sin ellos: un fallo de la cartera dejaba 0 de oro (y «+todo tu oro esta sesión» toda la sesión)
            _ = Comercio.Sesiones.Activa;   // 1.9: si hay una sesión de farmeo en marcha, la primera lectura ya lee los personajes al día
            if (claveGuardada is { } cl) LecturaTemprana = Task.Run(async () => ((string, DatosCuenta)?)(cl, await ClienteGw2.Leer(cl, await tGuardada)));
            var tCatalogo = Task.Run(Catalogo.CargarCache);
            AlfaWars.Estado.CargaCatalogo = tCatalogo;   // 3.1: la ventana espera a esta carga antes de descargar nada
            // Oro, reinicio y Bóveda se ven en cuanto se leen tus datos guardados, sin esperar a la enciclopedia
            if (AlfaWars.Estado.Cuenta is null && await tGuardada is { } guardada)
            {
                AlfaWars.Estado.Cuenta = guardada;
                EstadoApi.Text = $"API: {Textos.Cuenta(guardada.Cuenta)} · {guardada.Cuando(DateTime.Now)} · actualizando…";
                Diagnostico.Marca("datos guardados de la cuenta");
                PintarCuenta(); _ultimosEventos = DateTime.MinValue; PintarEventos();
            }
            AlfaWars.Estado.Catalogo = await tCatalogo;
            Diagnostico.Marca("enciclopedia cargada");
            Diagnostico.CompactarMemoria();
            AlfaWars.Estado.Avisar();
            foreach (var aviso in Datos.ArchivoSeguro.Avisos.ToList()) Avisar(aviso);
            if (AlfaWars.Estado.Catalogo is null)
            {
                if (Catalogo.HayCache) _ = ActualizarCatalogo(Catalogo.Danada ? "⚠ La enciclopedia guardada estaba dañada: descargándola de nuevo…" : "⟳ Esta versión trae datos nuevos: actualizando la enciclopedia…");
                else TraerVentana(sola: true); // primera vez: que vea la bienvenida
            }
            // 0.9.15: abierto a mano (no al encender el PC), la ventana: antes solo salía el panelito y parecía que no se había abierto nada.
            // 0.9.16: «traer», no alternar: si mientras cargaba ya la abriste (Ctrl+Alt+A o abriéndolo otra vez), se escondía
            else if (!Arranque.ConWindows) TraerVentana(sola: true);
            AplicarCompacto();
            PintarObjetivo();
            PintarCuenta();
            try { await Mapas.Lista(); await Explorador.Retomar(); } catch (Exception ex) { Registro.Escribir("Mapas: " + ex.Message); }
            Diagnostico.Marca("mapas");
            Explorador.Cambio += () => { Pintar(); AnunciarExplorado(); };
            await LeerApi();
            Diagnostico.Marca("datos de la cuenta leídos");
            Copias.Diaria();
            Diagnostico.SoltarMemoria("arranque");
            _ = Task.Delay(11_000).ContinueWith(_ => Diagnostico.GuardarArranque());
            try
            {
                await Calendario.Actualizar(); await Calendario.CargarNombres(); _ultimosEventos = DateTime.MinValue;
                // Si la wiki cambió el orden de las fases, tus favoritos siguen apuntando a lo mismo
                if (Calendario.RepararFavoritos(_ajustes.EventosFavoritos, _ajustes.EventosFavoritosNombre, Calendario.Grupos)) _ajustes.Guardar();
            }
            catch (Exception ex) { Registro.Escribir("Eventos: " + ex.Message); }
            await ActualizarCatalogoSiViejo();
            // Nombres en inglés para el buscador: una vez, en segundo plano y sin prisa
            if (AlfaWars.Estado.Catalogo is { } cat && await NombresIngles.ActualizarSiHaceFalta(cat.Fecha))
                Diagnostico.SoltarMemoria("nombres en inglés descargados");
        };
        Pintar();
    }

    // ---------------- juego (MumbleLink) ----------------

    /// <summary>Si la enciclopedia tiene más de 7 días, se descarga de nuevo en segundo plano.</summary>
    private async Task ActualizarCatalogoSiViejo()
    {
        var cat = AlfaWars.Estado.Catalogo;
        if (cat is null || DateTime.Now - cat.Fecha < TimeSpan.FromDays(7)) return;
        await ActualizarCatalogo("⟳ Actualizando la enciclopedia en segundo plano…");
    }

    private bool _descargando;

    private async Task ActualizarCatalogo(string aviso)
    {
        if (_descargando) return;
        _descargando = true;
        try
        {
            Avisar(aviso);
            AlfaWars.Estado.Catalogo = await Task.Run(() => Catalogo.Descargar(new Progress<(string, double)>(_ => { })));
            AlfaWars.Estado.Avisar();
            Avisar("✔ Enciclopedia actualizada");
            Diagnostico.SoltarMemoria("enciclopedia actualizada");
        }
        catch (Exception ex)
        {
            Registro.Escribir("Actualizar enciclopedia: " + ex.Message);
            Avisar("⚠ No se pudo actualizar la enciclopedia; sigues con la que tenías. Se reintenta al abrir Alfa Wars.");
        }
        finally { _descargando = false; }
    }

    private void PintarCuenta()
    {
        var c = AlfaWars.Estado.Cuenta;
        Oro.Text = c is null ? "" : c.SinCartera ? "◉ — (sin permiso «wallet»)" : "◉ " + GeneradorRuta.Moneda(c.Oro)
            + (Comercio.Avisos.OroSesion is long s && s != 0 ? $"  ({(s > 0 ? "+" : "−")}{GeneradorRuta.Moneda(Math.Abs(s))} esta sesión)" : "");   // no «hoy»: cuenta desde que abriste Alfa Wars
        Reinicio.Text = "⟳ " + AlfaWars.Estado.Duracion(AlfaWars.Estado.Reinicios().diario);
    }

    private void AplicarCompacto()
    {
        var v = _ajustes.PanelCompacto ? Visibility.Collapsed : Visibility.Visible;
        Proximo.Visibility = ObjNota.Visibility = v;
        Estado.Visibility = EstadoApi.Visibility = FilaOro.Visibility = _ajustes.PanelVerEstado ? v : Visibility.Collapsed;
        Botones.Visibility = _ajustes.PanelCompacto || Explorador.Activo || !_ajustes.PanelVerGuia || _sinGuia ? Visibility.Collapsed : Visibility.Visible;
        BotonesExplorar.Visibility = !_ajustes.PanelCompacto && Explorador.Activo ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Hecho_Click(object s, RoutedEventArgs e)
    {
        if (_ajustes.ObjetivoMostrado is not int id || AlfaWars.Estado.Ruta(id) is not { } ruta) return;
        var pasos = GeneradorRuta.Pasos(ruta);
        if (pasos.Count == 0) return;
        AlfaWars.Estado.MarcarManual(id, pasos[0].Nodo, true);
        PasoCumplido();
    }

    private DateTime _cuentaPintada = DateTime.UtcNow;

    private void Actualizar()
    {
        var antes = _jugador?.Personaje;
        bool estabaFuera = _jugador is null;
        _jugador = _enlace.Leer();
        SeguirPartida(_jugador, _enlace.Cargando);   // 3.8
        var ritmo = TimeSpan.FromMilliseconds(_jugador is null ? 500 : 100);
        if (_reloj.Interval != ritmo) _reloj.Interval = ritmo;
        // Al volver al juego (o abrirlo) con la cuenta leída hace más de un minuto: se lee ya, sin esperar al reloj
        if (estabaFuera && _jugador is not null && DateTime.UtcNow - _ultimaLectura > TimeSpan.FromMinutes(1)) _ = LeerApi();
        AlfaWars.Estado.Jugador = _jugador;
        if (DateTime.UtcNow - _cuentaPintada > TimeSpan.FromSeconds(30)) { _cuentaPintada = DateTime.UtcNow; PintarCuenta(); }   // 0.9.12: cada 30 s de verdad

        // Ocultar con el mapa abierto, en carga, etc., según los ajustes.
        // 3.1: el panel es el menú del lobo: solo dentro del juego, cuando lo abres (con el juego delante y sin pantalla de carga)
        bool delante = _jugador is not null && JuegoDelante();
        bool ocultar = _jugador is null || _ocultoPorUsuario || !delante || (_ajustes.OcultarCargando && _enlace.Cargando)
            || (_ajustes.OcultarConMapa && _jugador.MapaAbierto) || (_ajustes.OcultarEnCombate && _jugador.EnCombate)   // revisión 3.1: estas opciones vuelven a valer
            || _superposicion is { HayJuego: false };   // sin el juego a la vista (minimizado), tampoco el menú
        Visibility = ocultar ? Visibility.Hidden : Visibility.Visible;
        if (!ocultar && Opacity == 0) Opacity = _ajustes.Opacidad;
        // 3.3: encima de la ventana de Alfa Wars no se pinta nada del juego
        _superposicion?.Actualizar(_jugador, delante && !Application.Current.Windows.OfType<Window>().Any(w => w.IsActive && w is not (Panel or VentanaJuego or IconoLobo)), _enlace.Cargando, _ajustes, _ocultoPorUsuario && _colaAvisos.Count > 0);
        PintarGuiaJuego();
        PreguntarCalibrar(delante);
        VigilarMemoria();
        PintarEventos();
        RevisarJuego();

        if (_jugador is null)
        {
            // 0.9.15: qué va a pasar (antes solo «Esperando a Guild Wars 2…»); y se ve también en modo compacto
            Estado.Text = _enlace.Cargando ? "Cargando el mapa…" : "Esperando a Guild Wars 2: ábrelo y este panel se pondrá encima. ";
            if (Estado.Visibility != Visibility.Visible) Estado.Visibility = Visibility.Visible;
            Flecha.Visibility = Visibility.Hidden; Distancia.Text = ""; return;
        }
        if (!_ajustes.PanelVerEstado || _ajustes.PanelCompacto) { if (Estado.Visibility == Visibility.Visible) AplicarCompacto(); }
        if (IsVisible)   // 0.9.10: oculto no se monta (cada 100 ms, y con el modo para retransmitir, buscando entre tus personajes)
        {
            var prof = _jugador.Profesion is > 0 and < 10 ? Textos.ProfesionesPorId[_jugador.Profesion] : "";
            // Con el modo para retransmitir, sin el nombre del personaje (el panel es lo que sale en directo)
            Estado.Text = (_ajustes.OcultarCuenta ? Datos.Privacidad.Personaje(_jugador.Personaje) + " · " : $"{_jugador.Personaje} · ") + $"{Textos.ProfesionYElite(_jugador.Profesion, _jugador.Especializacion)} · {Calendario.MapaPorId(_jugador.MapaId) ?? Mapas.Buscar(_jugador.MapaId)?.Nombre ?? $"mapa {_jugador.MapaId}"}" + TipoMapa(_jugador.MapaTipo) + Montura(_jugador.Montura) + (_jugador.EnCombate ? " · ⚔ en combate" : "");
            Estado.Foreground = prof.Length > 0 ? Textos.Pincel(Textos.ColorProfesion(prof)) : (Brush)FindResource("Tenue");
        }

        // Solo al cambiar de personaje de verdad (antes también tras cada pantalla de carga, y pisaba la guía que acababas de elegir
        // con el juego cargando o cerrado)
        if (_jugador.Personaje.Length > 0 && _jugador.Personaje != _ultimoPersonaje)
        {
            bool primero = _ultimoPersonaje is null;
            _ultimoPersonaje = _jugador.Personaje;
            if (!(primero && _motor.Guia is not null && _guiaElegidaSinJuego)) RestaurarProgreso();
            else GuardarProgreso();   // la guía que elegiste con el juego cerrado pasa a ser la de este personaje
            _guiaElegidaSinJuego = false;
        }
        RevisarMapa();
        foreach (var punto in Explorador.Actualizar(_jugador))
        {
            if (punto.SeDescubreAlLlegar || punto.Tipo == TipoPunto.Destino) PuntoHecho(punto);   // 3.8: los demás avisan al irte de ellos
            Avisar(Explorador.Mapa is { } mh && Explorador.EsDuda(mh.Id, punto) ? $"¿Hecho? {Punto.NombreTipo(punto.Tipo)}: {punto.Nombre} (si no, búscalo en Rutas)" : $"✔ {Punto.NombreTipo(punto.Tipo)}: {punto.Nombre}");
            Sonar();
        }
        AnunciarExplorado();
        // 0.9.13: explorando, la guía (que no se ve) no avanza (antes sonaba «✔ Paso completado» de una guía que no veías)
        if (!Explorador.Activo && _motor.Actualizar(_jugador, AlfaWars.Estado.Cuenta)) PasoCumplido();
        if (IsVisible) Pintar();   // 0.9.10: oculto no se pinta (se sigue detectando todo); al volver, se pinta en la siguiente vuelta
    }

    // ---------------- API ----------------

    private DateTime _ultimaLectura = DateTime.MinValue;
    private bool _primeraLectura = true;
    private bool _releer;
    private int _lecturasHechas;

    /// <summary>La lectura de la cuenta que empezó al arrancar la app (la usa la primera <see cref="LeerApi"/>).</summary>
    internal static Task<(string clave, DatosCuenta datos)?>? LecturaTemprana;

    /// <summary>Cada minuto si juegas o miras la ventana; si no, cada 5 minutos.</summary>
    internal static bool TocaLeer(bool jugando, bool ventanaVisible, TimeSpan desdeUltima) =>
        desdeUltima >= (jugando || ventanaVisible ? TimeSpan.FromSeconds(50) : TimeSpan.FromMinutes(5) - TimeSpan.FromSeconds(10));

    /// <summary>
    /// El error de la API en una línea y en español (antes, tal cual: «API: API de GW2 (503): API not active»).
    /// </summary>
    internal static string TextoErrorApi(Exception ex) => ex switch
    {
        System.Net.Http.HttpRequestException or TaskCanceledException => "API: sin respuesta, revisa tu conexión (se reintenta cada minuto)",
        InvalidOperationException e when e.Message.Contains("(401)") || e.Message.Contains("(403)") || e.Message.Contains("(400)")
            => "API: la clave ya no vale; pega otra en ☰ → Ajustes",
        InvalidOperationException e when e.Message.Contains("(429)") => "API: demasiadas consultas; se reintenta en un minuto",
        InvalidOperationException e when System.Text.RegularExpressions.Regex.IsMatch(e.Message, @"\(5\d\d\)") => "API: GW2 en mantenimiento o sin servicio; se reintenta cada minuto",
        _ => "API: no se pudo leer tu cuenta; se reintenta cada minuto",
    };

    private async Task LeerApi()
    {
        _ultimaLectura = DateTime.UtcNow;   // 0.9.12: UTC (al atrasar la hora en otoño la cuenta dejaba de leerse una hora)
        // Pasado el reinicio diario o semanal, lo de «hoy» deja de darse por hecho aunque la API no responda
        if (AlfaWars.Estado.Cuenta is { } vieja && CuentaGuardada.Caducar(vieja, DateTime.UtcNow) is var caducada && !ReferenceEquals(caducada, vieja))
            AlfaWars.Estado.Cuenta = caducada;
        var clave = AlmacenClave.Cargar();
        if (clave is null) { _lecturasHechas++; AlfaWars.Estado.Cuenta = null; EstadoApi.Text = "🔑 API: sin clave · pulsa aquí para conectarla"; EstadoApi.Cursor = Cursors.Hand; AlfaWars.Estado.Avisar(); return; }
        EstadoApi.Cursor = null;
        if (_leyendoApi)
        {
            // 0.9.11: antes se perdía (F5, o la clave nueva pegada mientras se leía). 0.9.12: y quien la pidió espera a que acabe la
            // relectura (la de ahora y la siguiente): F5 decía «✔ Cuenta actualizada» antes de tiempo
            _releer = true;
            int hasta = _lecturasHechas + 2;
            for (int i = 0; i < 300 && _lecturasHechas < hasta; i++) await Task.Delay(200);
            // 0.9.16: no «✔ actualizada» antes de tiempo. 0.9.17: solo si la cuenta aún se está leyendo (si ya se leyó y sigue con precios
            // o vendedores, la cuenta está al día: antes se quedaba el aviso hasta la siguiente lectura)
            if (_lecturasHechas < hasta && (_leyendoApi || _releer)) AlfaWars.Estado.ErrorApi = "la lectura de tu cuenta sigue en marcha; se verá en cuanto acabe";
            return;
        }
        _leyendoApi = true;
        try
        {
            var antes = ObjetivoPasosPendientes();
            // La primera vez se aprovecha la lectura que empezó al arrancar (si es de esta misma clave y salió bien)
            var temprana = LecturaTemprana; LecturaTemprana = null;
            (string clave, DatosCuenta datos)? yaLeida = null;
            // 0.9.12: si la de al arrancar falló por la red, se dice ya (antes se leía otra vez entera: hasta un minuto de «actualizando…»).
            // Se reintenta en la siguiente vuelta. Otro error (la clave cambió…): se lee ahora
            if (temprana is not null) try { yaLeida = await temprana; } catch (Exception ex) when (ex is not (System.Net.Http.HttpRequestException or OperationCanceledException)) { }
            // Fuera del hilo de la ventana: interpretar logros, banco y personajes (cientos de KB) congelaba el panel un momento cada minuto
            var anterior = AlfaWars.Estado.Cuenta;
            var nueva = yaLeida is { } y && y.clave == clave ? y.datos : await Task.Run(() => ClienteGw2.Leer(clave, anterior));
            // 0.9.11: si cambiaste de clave mientras se leía, esta lectura es de la cuenta de antes: se tira y se lee la nueva
            if (AlmacenClave.Cargar() != clave) { _releer = true; return; }
            AlfaWars.Estado.Cuenta = nueva;
            if (_primeraLectura) Diagnostico.Marca("api: cuenta");
            AlfaWars.Estado.ErrorApi = null;
            { var leida = AlfaWars.Estado.Cuenta; _ = Task.Run(() => CuentaGuardada.Guardar(leida, clave)); }
            EstadoApi.Text = $"API: {Textos.Cuenta(AlfaWars.Estado.Cuenta.Cuenta)} · {AlfaWars.Estado.Cuenta.Cuando(DateTime.Now)}";
            try { await ClienteGw2.Monedas(); } catch { /* sin nombres de monedas se muestran los ids */ }
            var c = AlfaWars.Estado.Cuenta;
            EstadoApi.Text = $"API: {Textos.Cuenta(c.Cuenta)} · {c.Cuando(DateTime.Now)}" + (c.Errores.Count > 0 ? $" · {Textos.N(c.Errores.Count, "dato", "datos")} sin leer (se usan los de antes)" : "");
            EstadoApi.ToolTip = c.Errores.Count > 0 ? "Algunas partes de la API no respondieron; se reintenta cada minuto. Detalle en Ajustes → Diagnóstico." : null;
            if (_motor.Actualizar(_jugador, c)) PasoCumplido();
            AlfaWars.Estado.Avisar();
            if (_primeraLectura) Diagnostico.Marca("api: monedas y avisos");
            // La cuenta ya está leída: precios, vendedores de la wiki y avisos del Bazar van aparte y no bloquean la siguiente
            // lectura ni F5 (antes, con la wiki lenta, la cuenta podía quedarse minutos sin releer)
            _leyendoApi = false;
            if (_completando) return;
            _completando = true;
            try
            {
            await AlfaWars.Estado.CompletarPrecios();
            if (_primeraLectura) Diagnostico.Marca("api: precios");
            await AlfaWars.Estado.CompletarVendedores();
            if (_primeraLectura) Diagnostico.Marca("api: vendedores");
            AlfaWars.Estado.AnotarHistorial();
            // 0.9.12: los que aún no avisó el panel, aunque la ventana los viera antes (antes, con la ventana abierta no sonaba nada en el juego)
            AlfaWars.Estado.RevisarConseguidos();
            foreach (var nombre in AlfaWars.Estado.ParaElPanel()) { Avisar($"🏆 ¡Conseguiste {nombre}!"); Sonar(true); }
            foreach (var aviso in await Comercio.Avisos.Revisar()) { Avisar(aviso); Sonar(); }
            await Comercio.Sesiones.Refrescar(AlfaWars.Estado.Cuenta, AlfaWars.Estado.Catalogo, _jugador is not null);   // 1.1: el balance de la sesión de farmeo
            if (_primeraLectura) Diagnostico.Marca("api: avisos del Bazar");
            _primeraLectura = false;
            var despues = ObjetivoPasosPendientes();
            await CuentaLeida();   // 3.8
            if (antes is int a && despues is int d && d < a) Avisar($"✔ Avanzaste en tu meta: " + (d == 1 ? "queda 1 paso" : $"quedan {d} pasos"));
            Pintar();
            }
            finally { _completando = false; }
        }
        catch (Exception ex)
        {
            bool claveMala = ex is InvalidOperationException ie && (ie.Message.Contains("(401)") || ie.Message.Contains("(403)") || ie.Message.Contains("(400)"));
            EstadoApi.Text = !claveMala && AlfaWars.Estado.Cuenta is { } ultima
                ? $"API sin respuesta · {Textos.Cuenta(ultima.Cuenta)} · {(ultima.Guardada ? ultima.Cuando(DateTime.Now) : $"datos de las {ultima.Fecha:HH:mm}")}"
                : TextoErrorApi(ex);
            AlfaWars.Estado.ErrorApi = TextoErrorApi(ex)["API: ".Length..];
            if (claveMala) { EstadoApi.Cursor = Cursors.Hand; EstadoApi.ToolTip = "Clic: cambiar la clave de API"; }
            Registro.Escribir("API: " + ex.Message);
            AlfaWars.Estado.Avisar();
        }
        finally
        {
            _leyendoApi = false;
            _lecturasHechas++;
            if (_releer) { _releer = false; _ = Dispatcher.BeginInvoke(async () => await LeerApi()); }
        }
    }

    // ---------------- objetivo activo ----------------

    private int? ObjetivoPasosPendientes() =>
        _ajustes.ObjetivoMostrado is int id && AlfaWars.Estado.Ruta(id) is { } r ? GeneradorRuta.Pasos(r).Count : null;

    private void PintarObjetivo()
    {
        var ruta = _ajustes.ObjetivoMostrado is int id ? AlfaWars.Estado.Ruta(id) : null;
        CajaObjetivo.Visibility = ruta is null || !_ajustes.PanelVerObjetivo ? Visibility.Collapsed : Visibility.Visible;
        if (ruta is null) return;
        var pasos = GeneradorRuta.Pasos(ruta);
        ObjNombre.Text = ruta.Nombre;
        ObjIcono.Source = VentanaAlfa.Imagen(ruta.Icono);
        ObjBarra.Value = AlfaWars.Estado.Avance(ruta);
        ObjPaso.Text = ruta.Hecho ? "¡Conseguido! 🐺" : pasos.Count > 0 ? $"▶ {pasos[0].Texto}" : "";
        if (!ruta.Hecho && pasos.Count > 0) ObjNombre.Text = $"{ruta.Nombre} · {GeneradorRuta.NombreFase(pasos[0].Fase)[4..]} · {(pasos.Count == 1 ? "queda 1" : $"quedan {pasos.Count}")}";
        BotonHecho.Visibility = ruta.Hecho || pasos.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        // 0.9.12: con el modo para retransmitir, sin nombres de personaje (la ruta pudo hacerse antes de activarlo)
        ObjNota.Text = ruta.Hecho ? "" : Datos.Privacidad.Texto((pasos.Count > 0 ? pasos[0].Nota : "") + (pasos.Count > 1 ? $"\nDespués: {pasos[1].Texto}" : ""));
    }

    // ---------------- guía ----------------

    private uint _mapaVisto;
    private MapaInfo? _ofrecido;

    /// <summary>Al entrar en un mapa de mundo abierto: ofrecer (o empezar) su guía de exploración.</summary>
    private void RevisarMapa()
    {
        if (_jugador is null || _jugador.MapaId == _mapaVisto) return;
        // 0.9.10: con el juego ya abierto al arrancar, la lista de mapas aún no ha llegado: se espera (antes se daba el mapa por
        // visto y nunca se ofrecía explorarlo)
        if (Exploracion.Mapas.EnMemoria is null) return;
        _mapaVisto = _jugador.MapaId;
        var m = Mapas.Buscar(_jugador.MapaId);
        _ofrecido = null;
        CajaOferta.Visibility = Visibility.Collapsed;
        _guia?.QuitarOferta();
        if (m is null || Explorador.Mapa?.Id == m.Id) return;
        // 3.3: de camino a una misión, o con una ruta de un solo tipo, ni se ofrece ni se empieza otra cosa
        if (Explorador.Activo && Explorador.Actual is not null && (Explorador.Modo != TipoRuta.Todo || !_ajustes.ExplorarAlEntrar)) return;
        if (_ajustes.ExplorarAlEntrar) { _ = Explorador.Iniciar(m); return; }
        if (!_ajustes.OfrecerExploracion || _ajustes.Silencio) return;   // 3.5: en silencio, tampoco
        // 3.1: los mapas que ya tienes completos (lo dijiste, o marcaste todos sus puntos) no se vuelven a ofrecer
        if (Explorador.Completo(m.Id, _jugador.Personaje) || Explorador.Sugerido(m.Id, _jugador.Personaje)) return;   // 3.6: también si tus logros dicen que lo exploraste entero
        if (Mapas.PuntosEnCache(m.Id) is { Count: > 0 } pts && Explorador.Cuenta(m.Id, pts) is var (h, tot) && tot > 0 && h >= tot) return;
        _ofrecido = m;
        OfertaTexto.Text = $"{m.Nombre} (niveles {m.NivelMin}–{m.NivelMax}). ¿Te guío para explorarlo?";
        CajaOferta.Visibility = Visibility.Visible;
        _guia?.Ofrecer($"¿Te guío por {m.Nombre}?", () => { CajaOferta.Visibility = Visibility.Collapsed; _ = Explorador.Iniciar(m); });
    }

    /// <summary>3.1: «Ya lo tengo completo»: no se vuelve a ofrecer este mapa con este personaje.</summary>
    private void MapaCompleto_Click(object s, RoutedEventArgs e)
    {
        if (_ofrecido is null || _jugador is null) return;
        if (!_ajustes.MapasCompletos.TryGetValue(_jugador.Personaje, out var lista)) _ajustes.MapasCompletos[_jugador.Personaje] = lista = new();
        lista.Add(_ofrecido.Id);
        _ajustes.Guardar();
        CajaOferta.Visibility = Visibility.Collapsed;
        Avisar($"✔ {_ofrecido.Nombre}: no te lo vuelvo a ofrecer con este personaje");
        _ofrecido = null;
    }

    private async void Explorar_Click(object s, RoutedEventArgs e)
    {
        if (_ofrecido is null) return;
        CajaOferta.Visibility = Visibility.Collapsed;
        _ = await Explorador.Iniciar(_ofrecido);
    }

    // 0.9.10: sin exploración en marcha (o con el mapa ya hecho) no suenan ni dicen «hecho» (antes, siempre)
    private void ExpHecho_Click(object s, RoutedEventArgs e) { if (!Explorador.Activo || Explorador.Actual is not { } p) return; PuntoHecho(p); Explorador.Hecho(); PasoCumplido(); }
    private void ExpSaltar_Click(object s, RoutedEventArgs e) => Explorador.Saltar();
    private void ExpRecalcular_Click(object s, RoutedEventArgs e) { if (!Explorador.Activo || Explorador.Actual is null) return; Explorador.Recalcular(); Avisar("⟳ Ruta reordenada desde aquí"); }

    private void ExpChat_Click(object s, RoutedEventArgs e)
    {
        if (_jugador is null || Explorador.Mapa is null) return;
        // El punto de ruta ya descubierto más cercano al siguiente punto que te toca: al que puedes ir de verdad (antes, el más
        // cercano a ti: normalmente en el que ya estabas, y a veces uno aún sin descubrir)
        var hechos = Explorador.Hechos(Explorador.Mapa.Id);
        float ox = Explorador.Actual?.X ?? _jugador.ContX, oy = Explorador.Actual?.Y ?? _jugador.ContY;
        var candidatos = (Mapas.PuntosEnCache(Explorador.Mapa.Id) ?? new()).Where(p => p.Tipo == TipoPunto.PuntoRuta && p.Chat is not null).ToList();
        var descubiertos = candidatos.Where(p => hechos.Contains(p.Clave)).ToList();
        var wp = (descubiertos.Count > 0 ? descubiertos : candidatos).MinBy(p => (p.X - ox) * (p.X - ox) + (p.Y - oy) * (p.Y - oy));
        if (wp is null) return;
        Textos.Copiar(wp.Chat!);
        Avisar($"⧉ Copiado: {wp.Nombre} {wp.Chat}");
    }

    /// <summary>Pinta la exploración en la caja de la guía. Devuelve false si no hay exploración activa.</summary>
    private bool PintarExploracion()
    {
        BotonesExplorar.Visibility = Explorador.Activo && !_ajustes.PanelCompacto ? Visibility.Visible : Visibility.Collapsed;
        Botones.Visibility = Explorador.Activo || _ajustes.PanelCompacto || !_ajustes.PanelVerGuia || _sinGuia ? Visibility.Collapsed : Visibility.Visible;
        if (Explorador.Mapa is not { } m) return false;
        SinGuia(false);
        var (hechos, total) = Explorador.CuentaRuta();
        TituloGuia.Text = (Explorador.Modo == TipoRuta.Todo ? $"EXPLORAR · {m.Nombre}" : Explorador.Titulo).ToUpperInvariant();
        Contador.Text = $"{hechos} / {total}";
        BarraGuia.Value = total == 0 ? 0 : hechos / (double)total;
        var p = Explorador.Actual;
        if (p is null)
        {
            // 0.9.13: con todos los tipos de punto quitados no es «¡explorado!» (salía con 0 / 0)
            if (total == 0 && Explorador.Todos.Count > 0) { TextoPaso.Text = "No hay tipos de punto elegidos"; NotaPaso.Text = "Elige qué puntos seguir en ☰ → Guías."; }
            else if (Explorador.Modo != TipoRuta.Todo && PasoGuia.Ahora(_jugador) is { } fin) { TextoPaso.Text = fin.Donde; NotaPaso.Text = fin.Que; }
            else { TextoPaso.Text = $"¡{m.Nombre} explorado! 🐺"; NotaPaso.Text = "Elige otro mapa en ☰ → Guías."; }
            Distancia.Text = ""; Proximo.Text = ""; Flecha.Visibility = Visibility.Hidden;
            return true;
        }
        TextoPaso.Text = $"{p.Icono} {p.Nombre}";
        NotaPaso.Text = Punto.NombreTipo(p.Tipo) + (p.Nivel > 0 ? $" · nivel {p.Nivel}" : "")
            + (p.SeDescubreAlLlegar ? " · se marca solo al llegar" : p.Tipo == TipoPunto.Destino ? "" : " · pulsa «Hecho» al terminarlo");   // las vistas, a mano (hay que subir)
        var sig = Explorador.Despues;
        Proximo.Text = sig is null ? "" : $"Después: {sig.Icono} {sig.Nombre}";
        if (_jugador is null || !Mapas.Es(_jugador.MapaId, m.Id))   // cualquier versión del mapa
        {
            Flecha.Visibility = Visibility.Hidden;
            Distancia.Text = _jugador is null ? "Entra al juego" : $"Viaja a {m.Nombre}";
            return true;
        }
        var (metros, ang) = Mapas.Rumbo(_jugador, p);
        Flecha.Visibility = Visibility.Visible;
        Giro.Angle = ang;
        bool cerca = metros <= p.Radio * EstadoJugador.MetrosPorUnidad * 3;
        Anillo.Stroke = (Brush)FindResource(cerca ? "Acento" : "Borde");
        Distancia.Text = $"{metros:0} m" + (cerca ? " · ¡ya casi!" : "");
        return true;
    }

    /// <summary>Sin guía ni exploración: fuera la brújula vacía y los botones Anterior / Siguiente / Grabar (no hacían nada).</summary>
    private void SinGuia(bool sin)
    {
        _sinGuia = sin;
        Brujula.Visibility = sin ? Visibility.Collapsed : Visibility.Visible;
        BarraGuia.Visibility = sin ? Visibility.Collapsed : Visibility.Visible;
        // Las líneas vacías (distancia, «después») también ocupaban sitio: dejaban un hueco bajo «Sin guía activa»
        Distancia.Visibility = sin ? Visibility.Collapsed : Visibility.Visible;
        if (sin) Proximo.Visibility = Visibility.Collapsed;
        ColBrujula.Width = new GridLength(sin ? 0 : 62);
        CajaGuia.Cursor = sin ? Cursors.Hand : null;
        CajaGuia.ToolTip = sin ? "Elegir una guía o un mapa para explorar (pestaña Guías)" : null;
        if (sin) Botones.Visibility = Visibility.Collapsed;
        else AplicarCompacto();
    }

    private bool _sinGuia;

    private void CajaGuia_Click(object s, MouseButtonEventArgs e)
    {
        if (!_sinGuia) return;
        if (_ventana is null || !_ventana.IsLoaded || !_ventana.IsVisible) AbrirVentana();
        _ventana?.IrAGuias();
    }

    /// <summary>«API: sin clave» o «la clave ya no vale»: un clic abre la ventana para pegarla (antes, con una clave caducada, no hacía nada).</summary>
    private void EstadoApi_Click(object s, MouseButtonEventArgs e)
    {
        if (AlmacenClave.Cargar() is not null && AlfaWars.Estado.ErrorApi is null) return;
        new VentanaClave().ShowDialog();
        _ = LeerApi();
    }

    private void Pintar()
    {
        if (PintarExploracion()) return;
        var p = _motor.Actual;
        if (_motor.Guia is null)
        {
            TituloGuia.Text = "GUÍA"; Contador.Text = ""; BarraGuia.Value = 0;
            TextoPaso.Text = "Sin guía activa"; NotaPaso.Text = "Pulsa aquí para elegir una guía o explorar un mapa."; Proximo.Text = ""; Distancia.Text = "";
            Flecha.Visibility = Visibility.Hidden;
            SinGuia(true);
            return;
        }
        SinGuia(false);
        TituloGuia.Text = _motor.Guia.Titulo.ToUpperInvariant();
        BarraGuia.Value = _motor.Indice / (double)_motor.Guia.Pasos.Count;
        if (_motor.Terminada) { Contador.Text = "Completada"; TextoPaso.Text = "¡Guía completada! 🐺"; NotaPaso.Text = ""; Flecha.Visibility = Visibility.Hidden; Distancia.Text = ""; Proximo.Text = ""; return; }

        Contador.Text = $"{_motor.Indice + 1} / {_motor.Guia.Pasos.Count}";
        TextoPaso.Text = p!.Texto;
        NotaPaso.Text = p.Nota ?? "";
        Proximo.Text = _motor.Indice + 1 < _motor.Guia.Pasos.Count ? $"Después: {_motor.Guia.Pasos[_motor.Indice + 1].Texto}" : "";

        var r = _jugador is null ? null : MotorGuia.Rumbo(_jugador, p);
        var cuenta = AlfaWars.Estado.Cuenta;
        Flecha.Visibility = r is null ? Visibility.Hidden : Visibility.Visible;
        if (r is not null) Giro.Angle = r.Value.angulo;
        bool cerca = r is not null && r.Value.distancia <= p.Radio * 3;
        Anillo.Stroke = (Brush)FindResource(cerca ? "Acento" : "Borde");

        Distancia.Text = p.Tipo switch
        {
            "logro" or "objeto" when cuenta is null => "Necesita la clave de API",
            "objeto" when p.Objeto is int o => $"Tienes {cuenta!.Cantidad(o)} / {p.Cantidad}",
            "logro" => "Pendiente según la API",
            _ when r is not null => $"{r.Value.distancia:0} m" + (cerca ? " · ¡ya casi!" : ""),
            _ when p.Mapa is uint m && _jugador is not null && !Mapas.Es(_jugador.MapaId, (int)m) && !Mapas.Es(m, (int)_jugador.MapaId) => $"Viaja a {Calendario.MapaPorId(m) ?? Mapas.Buscar(m)?.Nombre ?? "otro mapa"}",
            _ => "",
        };
    }

    private void PasoCumplido()
    {
        GuardarProgreso();
        Sonar();
        Avisar("✔ Paso completado");
        // Destello del color de acento en el borde (sigue el tema)
        static Color De(object r, Color otro) => r is SolidColorBrush b ? b.Color : otro;
        var anim = new ColorAnimation((Color)FindResource("CFondo"), De(FindResource("Acento"), Color.FromRgb(0x8B, 0xE0, 0x4E)), TimeSpan.FromMilliseconds(250)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(2) };
        // 0.9.10: si el panel es atravesable, el borde vuelve a su color de aviso (antes se quedaba normal hasta un minuto)
        var pincel = new SolidColorBrush(_ajustes.PanelAtravesable ? Color.FromRgb(0x4B, 0xC0, 0xC0) : De(FindResource("Borde"), Color.FromRgb(0x32, 0x3B, 0x33)));
        Marco.BorderBrush = pincel;
        pincel.BeginAnimation(SolidColorBrush.ColorProperty, anim);
    }


    private readonly HashSet<int> _anunciados = new();

    /// <summary>
    /// «¡Mapa explorado!» una vez por mapa, también si el último punto se marca a mano (antes solo al marcarse solo al llegar).
    /// Nunca con un mapa sin puntos que contar.
    /// </summary>
    private void AnunciarExplorado()
    {
        if (Explorador.Mapa is not { } m || Explorador.Modo != TipoRuta.Todo || Explorador.Actual is not null) return;
        var (hechos, total) = Explorador.Cuenta(m.Id, Explorador.Todos);
        if (total == 0 || hechos < total || !_anunciados.Add(m.Id)) return;
        Avisar($"🏆 ¡{m.Nombre} explorado!");
        Sonar(true);
    }

    private string? _ultimoPersonaje;
    private bool _guiaElegidaSinJuego;

    private void RestaurarProgreso()
    {
        if (_jugador is null) return;
        // 0.9.10: un personaje sin guía guardada empieza sin guía. Antes heredaba la del anterior (y la guardaba como suya)
        if (!_ajustes.PorPersonaje.TryGetValue(_jugador.Personaje, out var marca)) { _motor.Detener(); return; }
        var guia = _guias.FirstOrDefault(g => g.Id == marca.Guia);
        if (guia is not null) _motor.Iniciar(guia, marca.Paso);
    }

    private void GuardarProgreso()
    {
        if (_motor.Guia is null) return;
        // Con el juego cerrado o cargando, el último personaje con el que jugaste (antes se guardaba en «(sin personaje)»)
        var clave = !string.IsNullOrEmpty(_jugador?.Personaje) ? _jugador!.Personaje
            : _ultimoPersonaje ?? (string.IsNullOrEmpty(_ajustes.UltimoPersonaje) ? "(sin personaje)" : _ajustes.UltimoPersonaje);
        if (_jugador is null && _ultimoPersonaje is null) _guiaElegidaSinJuego = true;
        _ajustes.PorPersonaje[clave] = new Progreso.Marca(_motor.Guia.Id, _motor.Indice);
        _ajustes.Guardar();
    }

    // ---------------- botones ----------------

    private void Anterior_Click(object s, RoutedEventArgs e) { _motor.Anterior(); GuardarProgreso(); Pintar(); }
    private void Siguiente_Click(object s, RoutedEventArgs e) { _motor.Siguiente(); GuardarProgreso(); Pintar(); }
    private void Abrir_Click(object s, RoutedEventArgs e) => AbrirVentana();

    private void Personaje_Click(object s, MouseButtonEventArgs e)
    {
        if (_jugador is null || string.IsNullOrEmpty(_jugador.Personaje)) return;
        if (_ventana is null || !_ventana.IsLoaded || !_ventana.IsVisible) AbrirVentana();
        _ventana?.AbrirPersonaje(_jugador.Personaje);
        _ventana?.Activate();
    }

    private DispatcherTimer? _soltarTrasVentana;

    /// <summary>Al cerrar u ocultar la ventana principal, su memoria (enciclopedia, imágenes) se devuelve a Windows a los pocos segundos.</summary>
    private void VentanaOculta()
    {
        _soltarTrasVentana?.Stop();
        _soltarTrasVentana = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _soltarTrasVentana.Tick += (_, _) =>
        {
            _soltarTrasVentana!.Stop();
            if (_ventana is null || !_ventana.IsLoaded || !_ventana.IsVisible) Diagnostico.SoltarMemoria("ventana cerrada");
        };
        _soltarTrasVentana.Start();
    }

    /// <summary>Muestra la ventana y la pone delante (sin el «abrir o cerrar» de Ctrl + Alt + A): al abrir Alfa Wars cuando ya está abierto.</summary>
    public void TraerVentana(bool sola = false)
    {
        // 3.5: si se abre sola (al arrancar) con Guild Wars 2 delante, se enseña sin quitarle el teclado al juego
        bool sinFoco = sola && JuegoConFoco();
        if (_ventana is null || !_ventana.IsLoaded) AbrirVentana(sinFoco);
        else { _ventana.ShowActivated = !sinFoco; _ventana.Show(); }
        if (_ventana is null || sinFoco) return;
        if (_ventana.WindowState == WindowState.Minimized) _ventana.WindowState = WindowState.Normal;
        // Aunque Windows no le dé el foco, que se vea encima del resto (cuando ya se ha dibujado)
        var v = _ventana;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, () => { v.Topmost = true; v.Topmost = false; v.Activate(); });
    }

    /// <summary>3.5: ¿tiene el teclado Guild Wars 2 (no Alfa Wars)?</summary>
    internal bool JuegoConFoco()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
        return pid != PidPropio && JuegoDelante();
    }

    // 3.5: con la ventana cerrada, por debajo de 150 MB: cada 5 minutos se mira y, si ha vuelto a crecer, se suelta lo que no se usa
    internal const long MemoriaObjetivoMb = 150;
    private DateTime _memoriaMirada = DateTime.UtcNow;
    private void VigilarMemoria()
    {
        if (DateTime.UtcNow - _memoriaMirada < TimeSpan.FromMinutes(5)) return;
        _memoriaMirada = DateTime.UtcNow;
        if (_ventana is { IsLoaded: true, IsVisible: true } || _menu is { IsVisible: true }) return;
        if (Diagnostico.MemoriaMb() > MemoriaObjetivoMb) Diagnostico.SoltarMemoria("más de 150 MB con la ventana cerrada");
    }

    private void AbrirVentana() => AbrirVentana(false);
    private void AbrirVentana(bool sinFoco)
    {
        if (_ventana is null || !_ventana.IsLoaded)
        {
            _ventana = new VentanaAlfa { ShowActivated = !sinFoco };
            _ventana.Closed += (_, _) => VentanaOculta();
            _ventana.IsVisibleChanged += (_, e) => { if (e.NewValue is false) VentanaOculta(); };
            _ventana.Show();
        }
        else if (_ventana.IsVisible && _ventana.IsActive) _ventana.Hide();
        else { _ventana.Show(); _ventana.Activate(); }
    }

    private void Grabar_Click(object s, RoutedEventArgs e)
    {
        if (_jugador is null) { Avisar("Entra al juego con un personaje para copiar tu posición."); return; }
        var c = CultureInfo.InvariantCulture;
        Textos.Copiar($"{{ \"texto\": \"\", \"mapa\": {_jugador.MapaId}, \"destino\": [{_jugador.X.ToString("0.0", c)}, {_jugador.Y.ToString("0.0", c)}, {_jugador.Z.ToString("0.0", c)}], \"radio\": 8 }},");
        Avisar("📍 Punto copiado al portapapeles");
    }

    private void Cabecera_Arrastrar(object s, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed || _ajustes.PanelBloqueado) return;
        DragMove();
        GuardarPosicion();
    }

    private void Plegar_Click(object s, RoutedEventArgs e)
    {
        _ajustes.PanelPlegado = Cuerpo.Visibility == Visibility.Visible;
        Cuerpo.Visibility = _ajustes.PanelPlegado ? Visibility.Collapsed : Visibility.Visible;
        BotonPlegar.Content = _ajustes.PanelPlegado ? "▸" : "▾";
        _ajustes.Guardar();
    }

    private bool _avisadoBandeja;

    private void Cerrar_Click(object s, RoutedEventArgs e)
    {
        if (_bandeja is null || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            // Cerrar del todo se pregunta: el ✕ dice «Ocultar el panel» y con Mayús (o sin icono en la bandeja) cerraba sin avisar
            if (MessageBox.Show("¿Cerrar Alfa Wars? El panel y los avisos del juego dejarán de funcionar hasta que lo vuelvas a abrir.", "Alfa Wars",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes) Application.Current.Shutdown();
            return;
        }
        _ocultoPorUsuario = true;
        ActualizarBandeja();
        Actualizar();
        if (!_avisadoBandeja)
        {
            _avisadoBandeja = true;
            _bandeja.ShowBalloonTip(5000, "Alfa Wars sigue abierto", "En el juego, pulsa el lobo para abrir su menú; Ctrl+Alt+A abre la ventana. Para salir: clic derecho en este icono → Salir.", System.Windows.Forms.ToolTipIcon.Info);
        }
    }

    // ---------------- atajos globales ----------------

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    private const uint CtrlAlt = 0x0001 | 0x0002;

    private void RegistrarAtajos()
    {
        var h = new WindowInteropHelper(this).Handle;
        ActivarAtajos(true);
        var chocan = Atajos.Where(a => _atajosChocan.Contains(a.id)).Select(a => $"Ctrl+Alt+{a.tecla}").ToList();
        if (chocan.Count > 0) Avisar($"⌨ {string.Join(", ", chocan)} escriben un carácter con tu teclado (AltGr): desactivados para no robártelo");
        // Los que otro programa ya usa (p. ej. los de girar la pantalla de Intel o AMD): antes no hacían nada sin decir por qué
        var ocupados = Atajos.Where(a => _atajosOcupados.Contains(a.id)).Select(a => $"Ctrl+Alt+{a.tecla}").ToList();
        if (ocupados.Count > 0) Avisar($"⌨ {string.Join(", ", ocupados)} ya los usa otro programa: no funcionarán en Alfa Wars");
        // Panel atravesable sin forma de quitarlo (ni Ctrl+Alt+T ni icono en la bandeja): se quita, para no dejarte sin poder usarlo
        bool sinT = Atajos.Any(a => a.tecla == "T" && (_atajosOcupados.Contains(a.id) || _atajosChocan.Contains(a.id)));
        if (_ajustes.PanelAtravesable && sinT && !_ajustes.IconoBandeja)
        {
            _ajustes.PanelAtravesable = false; _ajustes.Guardar(); AplicarPanel();
            Avisar("✋ Panel atravesable desactivado: Ctrl+Alt+T no está disponible y no hay icono en la bandeja para volver");
        }
        HwndSource.FromHwnd(h).AddHook((IntPtr hwnd, int msg, IntPtr wp, IntPtr lp, ref bool manejado) =>
        {
            if (msg != 0x0312) return IntPtr.Zero; // WM_HOTKEY
            switch (wp.ToInt32())
            {
                case 1: AbrirVentana(); break;
                case 2: AlternarMenu(); break;
                case 3: if (Explorador.Activo) Explorador.Saltar(); else Siguiente_Click(this, new RoutedEventArgs()); break;
                case 4: Anterior_Click(this, new RoutedEventArgs()); break;
                case 5: Hecho_Click(this, new RoutedEventArgs()); break;
                case 6: ExpHecho_Click(this, new RoutedEventArgs()); break;
                case 7: ExpRecalcular_Click(this, new RoutedEventArgs()); break;
                case 8: if (_ventana is null || !_ventana.IsLoaded || !_ventana.IsVisible) AbrirVentana(); _ventana?.IrAOro(); break;
                case 9: CambiarAtravesable(); break;
                case 10: Eventos_Click(this, null!); break;
                case 11: if (_superposicion is { Calibrando: true } sc) sc.ConfirmarCalibrar(); else CopiarProximo(); break;   // 3.2: al calibrar, «aquí está mi personaje»
            }
            manejado = true;
            return IntPtr.Zero;
        });
    }

    private void AlCambiarPantallas(object? s, EventArgs e) => Dispatcher.BeginInvoke(MantenerEnPantalla);

    protected override void OnClosed(EventArgs e)
    {
        var h = new WindowInteropHelper(this).Handle;
        ActivarAtajos(false);
        _reloj.Stop(); _relojApi.Stop(); _enlace.Dispose(); _bandeja?.Dispose();
        base.OnClosed(e);
    }
}
