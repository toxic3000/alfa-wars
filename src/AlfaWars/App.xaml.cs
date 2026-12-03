using System.Windows;
using AlfaWars.Api;

namespace AlfaWars;

public partial class App : Application
{
    /// <summary>Versión de la app (p. ej. 0.3.2) para mostrarla y para identificarse ante la wiki y la API.</summary>
    public static string VersionCorta => typeof(App).Assembly.GetName().Version?.ToString(3) ?? "0";

    private System.Threading.Mutex? _unica;

    /// <summary>
    /// 3.2: con otra carpeta de datos (ALFAWARS_DATOS, la de las pruebas) la instancia única es otra: antes, con tu Alfa Wars abierto,
    /// una copia de prueba se cerraba al momento (la prueba de humo fallaba y no se podía medir nada). Sin esa variable, la de siempre.
    /// </summary>
    internal static string SufijoInstancia => Sufijo(Environment.GetEnvironmentVariable("ALFAWARS_DATOS"));

    internal static string Sufijo(string? datos)
    {
        if (datos is not { Length: > 0 } d) return "";
        string ruta;
        try { ruta = System.IO.Path.GetFullPath(d); } catch { ruta = d; }   // una ruta rara no puede impedir que arranque
        return "-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(ruta.TrimEnd('\\', '/').ToUpperInvariant())))[..12];
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "AllowSetForegroundWindow")]
    private static extern bool PermitirDelante(int proceso);
    public App()
    {
        Exit += (_, _) => Guias.Progreso.GuardarPendiente();
        SessionEnding += (_, _) => Guias.Progreso.GuardarPendiente();   // apagar Windows con Alfa Wars abierto
        // Cualquier error inesperado queda en %APPDATA%\AlfaWars\registro.txt en vez de cerrar la app.
        DispatcherUnhandledException += (_, e) =>
        {
            Registro.Escribir("Error: " + e.Exception);
            e.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Registro.Escribir("Error fatal: " + e.ExceptionObject);
            Interfaz.Panel.Abierto?.QuitarBandeja();   // sin icono fantasma en la bandeja
        };
        TaskScheduler.UnobservedTaskException += (_, e) => { Registro.Escribir("Tarea: " + e.Exception); e.SetObserved(); };
    }

    /// <summary>El mismo .exe es la app, el instalador («Instalar-AlfaWars.exe») y el desinstalador (/desinstalar).</summary>
    private void Arrancar(object sender, StartupEventArgs e)
    {
        if (Instalacion.ModoInstalador.Arrancar(e.Args)) return;
        // 0.9.12: si cambias la zona horaria de Windows con Alfa Wars abierto, las horas «de tu PC» pasan a la nueva (antes, al reiniciar)
        Microsoft.Win32.SystemEvents.TimeChanged += (_, _) => TimeZoneInfo.ClearCachedData();
        // Una sola copia: dos a la vez se pisarían los atajos de teclado y los ajustes
        _unica = new System.Threading.Mutex(true, "AlfaWars-LaJauria-unica" + SufijoInstancia, out bool primera);
        // Abrir Alfa Wars cuando ya está abierto trae su ventana delante (antes: un mensaje «ya está abierto»)
        var traer = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, "AlfaWars-LaJauria-traer" + SufijoInstancia);
        if (!primera)
        {
            // Esta copia la abriste tú, así que puede ponerse delante: le cede ese permiso a la que ya estaba abierta
            PermitirDelante(-1);
            traer.Set();
            Shutdown();
            return;
        }
        new System.Threading.Thread(() =>
        {
            while (true)
            {
                traer.WaitOne();
                Dispatcher.BeginInvoke(() => (MainWindow as Interfaz.Panel)?.TraerVentana());
            }
        }) { IsBackground = true, Name = "Traer ventana" }.Start();
        // El instalador, al actualizar, pide que te cierres: así se guarda lo pendiente (antes te cerraba a la fuerza)
        var cerrar = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, "AlfaWars-LaJauria-cerrar" + SufijoInstancia);
        new System.Threading.Thread(() => { cerrar.WaitOne(); Dispatcher.BeginInvoke(() => Shutdown()); }) { IsBackground = true, Name = "Cerrar para actualizar" }.Start();
        try { ArrancarApp(); }
        catch (Exception ex)
        {
            // Si algo falla antes de que se vea nada, no se queda un Alfa Wars invisible que impide abrir otro (antes había que
            // cerrarlo desde el Administrador de tareas)
            Api.Registro.Escribir("Error al arrancar: " + ex);
            try { _unica?.ReleaseMutex(); } catch { }
            MessageBox.Show("Alfa Wars no pudo arrancar: " + Interfaz.Textos.Error(ex) + ".\n\nEl detalle está en %APPDATA%\\AlfaWars\\registro.txt.", "Alfa Wars",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private void ArrancarApp()
    {
        Datos.Diagnostico.Marca("inicio");
        // «Iniciar con Windows» apuntando a otra carpeta (moviste o reinstalaste Alfa Wars en otro sitio): se corrige a este .exe
        Interfaz.Arranque.Reparar();
        // Colores: antes de crear ninguna ventana (los estilos cogen sus colores la primera vez que se usan)
        if (Interfaz.Temas.Diccionario(this) is { } tema)
            Interfaz.Temas.Aplicar(tema, Interfaz.Temas.Elegido(Estado.Ajustes.Tema), Estado.Ajustes.AcentoPersonal);
        // Plan B: precios guardados del Bazar para las rutas, y la carpeta de iconos a raya
        _ = Task.Run(Comercio.Bazar.SembrarRutas);   // leer los precios guardados (1 MB) sin frenar el arranque
        _ = Task.Run(() => Interfaz.Iconos.Recortar());
        var panel = new Interfaz.Panel();
        MainWindow = panel;
        panel.Show();
    }
}
