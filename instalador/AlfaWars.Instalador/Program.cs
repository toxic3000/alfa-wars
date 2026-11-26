using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using Microsoft.Win32;

// Instalador propio de Alfa Wars: instala por usuario, sin permisos de administrador.
const string Nombre = "Alfa Wars";
var destino = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AlfaWars");
var exe = Path.Combine(destino, "AlfaWars.exe");
var accesoMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), $"{Nombre}.lnk");
var accesoEscritorio = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"{Nombre}.lnk");
const string ClaveDesinstalar = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AlfaWars";
var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";

Console.Title = $"Instalar {Nombre}";
Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine($"\n  ALFA WARS {version} · guía para Guild Wars 2\n");
Console.ResetColor();

try
{
    if (args.Contains("/desinstalar")) { Desinstalar(); return 0; }

    foreach (var p in Process.GetProcessesByName("AlfaWars")) { p.Kill(); p.WaitForExit(3000); }

    using var carga = Assembly.GetExecutingAssembly().GetManifestResourceStream("carga.zip")
        ?? throw new InvalidOperationException("Este instalador no trae la aplicación dentro. Constrúyelo con construir.ps1.");

    Console.WriteLine($"  Instalando en {destino} ...");
    if (Directory.Exists(destino)) Directory.Delete(destino, true);
    Directory.CreateDirectory(destino);
    using (var zip = new ZipArchive(carga)) zip.ExtractToDirectory(destino, true);

    // Copia del instalador para poder desinstalar desde Windows.
    File.Copy(Environment.ProcessPath!, Path.Combine(destino, "Desinstalar-AlfaWars.exe"), true);

    CrearAcceso(accesoMenu, exe);
    CrearAcceso(accesoEscritorio, exe);

    using (var k = Registry.CurrentUser.CreateSubKey(ClaveDesinstalar))
    {
        k.SetValue("DisplayName", Nombre);
        k.SetValue("DisplayVersion", version);
        k.SetValue("Publisher", "toxic3000");
        k.SetValue("DisplayIcon", exe);
        k.SetValue("InstallLocation", destino);
        k.SetValue("UninstallString", $"\"{Path.Combine(destino, "Desinstalar-AlfaWars.exe")}\" /desinstalar");
        k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
    }

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("  ¡Listo! Alfa Wars quedó instalado. Abriéndolo...");
    Console.ResetColor();
    Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = destino });
    Thread.Sleep(1500);
    return 0;
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"  Error: {ex.Message}");
    Console.ResetColor();
    Console.WriteLine("  Pulsa una tecla para salir.");
    Console.ReadKey();
    return 1;
}

void Desinstalar()
{
    foreach (var p in Process.GetProcessesByName("AlfaWars")) { p.Kill(); p.WaitForExit(3000); }
    File.Delete(accesoMenu);
    File.Delete(accesoEscritorio);
    Registry.CurrentUser.DeleteSubKeyTree(ClaveDesinstalar, false);
    // El desinstalador vive dentro de la carpeta: se borra después de cerrarse.
    Process.Start(new ProcessStartInfo("cmd.exe", $"/c timeout /t 2 >nul & rmdir /s /q \"{destino}\"")
        { CreateNoWindow = true, UseShellExecute = false });
    Console.WriteLine("  Alfa Wars se desinstaló. Tus guías y progreso siguen en %APPDATA%\\AlfaWars.");
    Thread.Sleep(1500);
}

static void CrearAcceso(string ruta, string objetivo)
{
    var tipo = Type.GetTypeFromProgID("WScript.Shell")!;
    dynamic shell = Activator.CreateInstance(tipo)!;
    dynamic acceso = shell.CreateShortcut(ruta);
    acceso.TargetPath = objetivo;
    acceso.WorkingDirectory = Path.GetDirectoryName(objetivo);
    acceso.Description = "Alfa Wars · guía para Guild Wars 2";
    acceso.Save();
}
