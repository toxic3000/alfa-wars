using System.IO;
using System.Runtime.CompilerServices;

namespace AlfaWars.Pruebas;

/// <summary>Antes de cualquier prueba: los datos van a una carpeta temporal, nunca a %APPDATA%\AlfaWars.</summary>
internal static class Aislamiento
{
    public static readonly string Carpeta = Path.Combine(Path.GetTempPath(), "AlfaWars-pruebas-" + Environment.ProcessId);

    [ModuleInitializer]
    internal static void Iniciar()
    {
        Directory.CreateDirectory(Carpeta);
        Environment.SetEnvironmentVariable("ALFAWARS_DATOS", Carpeta);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { Directory.Delete(Carpeta, true); } catch { } };
    }
}
