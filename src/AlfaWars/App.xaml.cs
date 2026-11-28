using System.Windows;
using AlfaWars.Api;

namespace AlfaWars;

public partial class App : Application
{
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
        var panel = new Interfaz.Panel();
        MainWindow = panel;
        panel.Show();
    }
}
