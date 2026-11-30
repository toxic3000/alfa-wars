using System.Windows;
using AlfaWars.Api;

namespace AlfaWars;

public partial class App : Application
{
    /// <summary>Versión de la app (p. ej. 0.3.2) para mostrarla y para identificarse ante la wiki y la API.</summary>
    public static string VersionCorta => typeof(App).Assembly.GetName().Version?.ToString(3) ?? "0";

    private System.Threading.Mutex? _unica;

    /// <summary>Cierra y vuelve a abrir Alfa Wars (para aplicar un tema de color). Suelta antes la «copia única» para que la nueva arranque.</summary>
    public static void Reiniciar()
    {
        if (Current is App a && a._unica is { } m) { try { m.ReleaseMutex(); } catch { } m.Dispose(); a._unica = null; }
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!, "/reiniciado") { UseShellExecute = false });
        Current.Shutdown();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "AllowSetForegroundWindow")]
    private static extern bool PermitirDelante(int proceso);
    public App()
    {
        // Cualquier error inesperado queda en %APPDATA%\AlfaWars\registro.txt en vez de cerrar la app.
        DispatcherUnhandledException += (_, e) =>
        {
            Registro.Escribir("Error: " + e.Exception);
            e.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Registro.Escribir("Error fatal: " + e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => { Registro.Escribir("Tarea: " + e.Exception); e.SetObserved(); };
    }

    /// <summary>El mismo .exe es la app, el instalador («Instalar-AlfaWars.exe») y el desinstalador (/desinstalar).</summary>
    private void Arrancar(object sender, StartupEventArgs e)
    {
        if (Instalacion.ModoInstalador.Arrancar(e.Args)) return;
        // Tras «Reiniciar para aplicar el tema»: se espera a que la copia anterior suelte los atajos de teclado
        if (e.Args.Contains("/reiniciado")) System.Threading.Thread.Sleep(1500);
        // Una sola copia: dos a la vez se pisarían los atajos de teclado y los ajustes
        _unica = new System.Threading.Mutex(true, "AlfaWars-LaJauria-unica", out bool primera);
        // Abrir Alfa Wars cuando ya está abierto trae su ventana delante (antes: un mensaje «ya está abierto»)
        var traer = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, "AlfaWars-LaJauria-traer");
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
        Datos.Diagnostico.Marca("inicio");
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
