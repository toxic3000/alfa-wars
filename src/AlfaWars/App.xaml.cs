using System.Windows;
using AlfaWars.Api;

namespace AlfaWars;

public partial class App : Application
{
    /// <summary>Versión de la app (p. ej. 0.3.2) para mostrarla y para identificarse ante la wiki y la API.</summary>
    public static string VersionCorta => typeof(App).Assembly.GetName().Version?.ToString(3) ?? "0";

    private System.Threading.Mutex? _unica;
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
        // Una sola copia: dos a la vez se pisarían los atajos de teclado y los ajustes
        _unica = new System.Threading.Mutex(true, "AlfaWars-LaJauria-unica", out bool primera);
        if (!primera)
        {
            MessageBox.Show("Alfa Wars ya está abierto.\n\nPulsa Ctrl + Alt + A para ver su ventana.", "Alfa Wars", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }
        Datos.Diagnostico.Marca("inicio");
        // Plan B: precios guardados del Bazar para las rutas, y la carpeta de iconos a raya
        _ = Task.Run(Comercio.Bazar.SembrarRutas);   // leer los precios guardados (1 MB) sin frenar el arranque
        _ = Task.Run(() => Interfaz.Iconos.Recortar());
        var panel = new Interfaz.Panel();
        MainWindow = panel;
        panel.Show();
    }
}
