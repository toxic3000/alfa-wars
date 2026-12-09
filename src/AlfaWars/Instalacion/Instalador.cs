using System.IO;
﻿using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace AlfaWars.Instalacion;

/// <summary>Lo que hace el instalador, sin ventana (la ventana y el modo silencioso lo usan igual).</summary>
public static class Motor
{
    public const string Nombre = "Alfa Wars";
    public const string ClaveDesinstalar = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AlfaWars";
    public static string Version => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";
    public static string CarpetaPorDefecto => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AlfaWars");
    public static string AccesoMenu => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), $"{Nombre}.lnk");
    public static string AccesoEscritorio => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"{Nombre}.lnk");
    public static string Datos => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlfaWars");

    /// <summary>Versión y carpeta de la instalación que ya hay (o null).</summary>
    public static (string version, string carpeta)? Instalada()
    {
        using var k = Registry.CurrentUser.OpenSubKey(ClaveDesinstalar);
        if (k?.GetValue("InstallLocation") is not string c || !File.Exists(Path.Combine(c, "AlfaWars.exe"))) return null;
        return ((k.GetValue("DisplayVersion") as string) ?? "?", c);
    }

    /// <summary>¿Está Guild Wars 2 instalado? (solo para avisar; no hace falta para instalar).</summary>
    public static bool HayGuildWars2()
    {
        foreach (var raiz in new[] { Registry.LocalMachine, Registry.CurrentUser })
            foreach (var ruta in new[] { @"SOFTWARE\ArenaNet\Guild Wars 2", @"SOFTWARE\WOW6432Node\ArenaNet\Guild Wars 2" })
                using (var k = raiz.OpenSubKey(ruta)) if (k is not null) return true;
        // Lista de programas instalados de Windows
        foreach (var raiz in new[] { Registry.LocalMachine, Registry.CurrentUser })
            foreach (var ruta in new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" })
            {
                using var lista = raiz.OpenSubKey(ruta);
                if (lista is null) continue;
                foreach (var n in lista.GetSubKeyNames())
                    using (var k = lista.OpenSubKey(n))
                        if ((k?.GetValue("DisplayName") as string)?.Contains("Guild Wars 2", StringComparison.OrdinalIgnoreCase) == true) return true;
            }
        return new[] { @"C:\Program Files\Guild Wars 2", @"C:\Program Files (x86)\Guild Wars 2", @"C:\Program Files (x86)\Steam\steamapps\common\Guild Wars 2" }
            .Any(d => File.Exists(Path.Combine(d, "Gw2-64.exe")));
    }

    public sealed record Opciones(string Carpeta, bool Escritorio, bool Menu, bool ConWindows);

    /// <summary>Si la versión que ya tienes es más nueva que la de este instalador.</summary>
    public static bool EsMasNueva(string instalada, string esta) =>
        System.Version.TryParse(instalada, out var a) && System.Version.TryParse(esta, out var b) && a > b;

    /// <summary>
    /// Una carpeta que ya existe, tiene cosas y no es una instalación de Alfa Wars: no se toca (antes se apartaba y,
    /// si la instalación salía bien, se borraba con lo que tuviera dentro).
    /// </summary>
    /// <remarks>
    /// Desde la 0.9.0 basta con que tenga algo que no sea de Alfa Wars (antes valía con que hubiera un AlfaWars.exe: una carpeta con el
    /// .exe suelto junto a tus capturas se apartaba y se borraba entera).
    /// </remarks>
    public static bool CarpetaAjena(string carpeta) =>
        Directory.Exists(carpeta) && Directory.EnumerateFileSystemEntries(carpeta).Any() && !SoloNuestro(carpeta);

    /// <summary>Lo que instala Alfa Wars en su carpeta: el .exe y la carpeta «contenido». Nada más se borra nunca.</summary>
    public static readonly string[] Nuestros = { "AlfaWars.exe", "contenido" };

    /// <summary>¿La carpeta solo tiene cosas de Alfa Wars? (solo entonces se aparta o se borra entera)</summary>
    public static bool SoloNuestro(string carpeta) =>
        Directory.Exists(carpeta) && Directory.EnumerateFileSystemEntries(carpeta).All(e => Nuestros.Contains(Path.GetFileName(e), StringComparer.OrdinalIgnoreCase));

    /// <summary>Lo que ocupa el programa instalado (el propio .exe y su contenido), en bytes.</summary>
    public static long Tamano => (Environment.ProcessPath is { } p && File.Exists(p) ? new FileInfo(p).Length : 0) + 2_000_000;

    /// <summary>Megas libres en el disco de esa carpeta (o null si no se puede saber).</summary>
    public static long? LibresMb(string carpeta)
    {
        try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(carpeta))!).AvailableFreeSpace / 1_048_576; }
        catch { return null; }
    }

    /// <summary>Hace falta sitio para la copia nueva y un margen (la anterior se aparta en el mismo disco: no ocupa más).</summary>
    public static bool FaltaEspacio(long? libresMb, long tamano) => libresMb is long l && l * 1_048_576 < tamano + 50_000_000;

    /// <summary>Instala o actualiza. Si algo falla, deja la versión anterior como estaba.</summary>
    public static void Instalar(Opciones o, IProgress<(double, string)> avance)
    {
        var destino = o.Carpeta;
        var vieja = Instalada()?.carpeta;
        var respaldo = destino.TrimEnd('\\', '/') + ".anterior";
        // Una instalación que se quedó a medias (se cerró el instalador, se fue la luz): se recupera la versión anterior apartada.
        // Antes la carpeta a medias se tomaba por «ajena» y ya no se podía volver a instalar ahí.
        if (Directory.Exists(respaldo) && File.Exists(Path.Combine(respaldo, "AlfaWars.exe")) && !File.Exists(Path.Combine(destino, "AlfaWars.exe")))
        {
            try { if (Directory.Exists(destino)) Directory.Delete(destino, true); Directory.Move(respaldo, destino); } catch { }
        }
        if (CarpetaAjena(destino))
            throw new InvalidOperationException($"La carpeta «{destino}» tiene otras cosas además de Alfa Wars. Elige una carpeta solo para Alfa Wars (o una vacía) para no tocar lo que hay dentro.");
        if (FaltaEspacio(LibresMb(destino), Tamano))
            throw new IOException($"No hay sitio en el disco: hacen falta unos {Tamano / 1_048_576 + 50} MB y quedan {LibresMb(destino)} MB.");
        avance.Report((0.02, "Cerrando Alfa Wars si está abierto…"));
        CerrarOtros();
        if (Directory.Exists(respaldo))
        {
            if (!SoloNuestro(respaldo)) throw new InvalidOperationException($"Hay una carpeta «{respaldo}» con cosas que no son de Alfa Wars: muévela o bórrala tú antes de instalar.");
            Directory.Delete(respaldo, true);
        }
        bool habia = Directory.Exists(destino);
        if (habia) { avance.Report((0.06, "Guardando la versión anterior por si algo falla…")); Directory.Move(destino, respaldo); }

        try
        {
            Directory.CreateDirectory(destino);
            // El instalador ES la app: se copia a sí mismo y saca de dentro las guías y datos incluidos.
            avance.Report((0.15, "Copiando Alfa Wars…"));
            File.Copy(Environment.ProcessPath!, Path.Combine(destino, "AlfaWars.exe"), true);
            // Sin la marca «descargado de internet» que trae el instalador: si no, Windows podía avisar al abrir Alfa Wars desde
            // sus accesos directos o al iniciar con Windows, como si fuera un archivo bajado
            try { File.Delete(Path.Combine(destino, "AlfaWars.exe") + ":Zone.Identifier"); } catch { }
            var asm = Assembly.GetExecutingAssembly();
            var recursos = asm.GetManifestResourceNames().Where(n => n.StartsWith("contenido/")).ToList();
            var carpetaContenido = Directory.CreateDirectory(Path.Combine(destino, "contenido")).FullName;
            for (int i = 0; i < recursos.Count; i++)
            {
                using var origen = asm.GetManifestResourceStream(recursos[i])!;
                using var archivo = File.Create(Path.Combine(carpetaContenido, recursos[i]["contenido/".Length..]));
                origen.CopyTo(archivo);
                avance.Report((0.6 + 0.25 * (i + 1) / recursos.Count, $"Copiando {recursos[i]["contenido/".Length..]}…"));
            }
            var exe = Path.Combine(destino, "AlfaWars.exe");

            avance.Report((0.88, "Creando accesos directos…"));
            // Si Windows (o un antivirus) no deja crear un acceso directo, se instala igual (antes se deshacía toda la instalación)
            try { if (o.Menu) CrearAcceso(AccesoMenu, exe); else Borrar(AccesoMenu); } catch (Exception ex) { avance.Report((0.9, "No se pudo crear el acceso del menú Inicio: " + ex.Message)); }
            try { if (o.Escritorio) CrearAcceso(AccesoEscritorio, exe); else Borrar(AccesoEscritorio); } catch (Exception ex) { avance.Report((0.9, "No se pudo crear el acceso del escritorio: " + ex.Message)); }

            avance.Report((0.94, "Registrando en Windows…"));
            using (var k = Registry.CurrentUser.CreateSubKey(ClaveDesinstalar))
            {
                k.SetValue("DisplayName", Nombre);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", "toxic3000 · La Jauría");
                k.SetValue("DisplayIcon", exe);
                k.SetValue("InstallLocation", destino);
                k.SetValue("UninstallString", $"\"{exe}\" /desinstalar");
                k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
            }
            using (var run = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                if (o.ConWindows) run.SetValue("AlfaWars", $"\"{exe}\" /arranque"); else run.DeleteValue("AlfaWars", false);   // 0.9.15: con «/arranque» (ver Arranque)

            avance.Report((1, "Listo"));
        }
        catch
        {
            // Volver a dejarlo todo como estaba
            try { if (Directory.Exists(destino)) Directory.Delete(destino, true); } catch { }
            if (habia && Directory.Exists(respaldo))
            {
                try { Directory.Move(respaldo, destino); }
                catch (Exception ex)
                {
                    // Se dice dónde quedó la versión anterior, en vez de prometer que «quedó como estaba»
                    throw new IOException($"No se pudo instalar ni devolver la versión anterior a su sitio: está en «{respaldo}» ({ex.Message}).");
                }
            }
            throw;
        }
        // Si actualizaste a otra carpeta, la instalación vieja se quita (antes se quedaba para siempre, sin desinstalador, y los
        // iconos anclados a la barra de tareas seguían abriendo la versión vieja)
        if (vieja is not null && !string.Equals(Path.GetFullPath(vieja).TrimEnd('\\'), Path.GetFullPath(destino).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
            && File.Exists(Path.Combine(vieja, "AlfaWars.exe")))
            try { BorrarLoNuestro(vieja); } catch { }
        // 3.5: el .exe de la versión de antes se guarda (solo uno) en «anterior», para poder volver a ella desde Ajustes.
        // Si era la misma versión (reinstalar), no: se quedaría la de antes de verdad.
        try
        {
            var viejoExe = Path.Combine(respaldo, "AlfaWars.exe");
            if (File.Exists(viejoExe) && System.Diagnostics.FileVersionInfo.GetVersionInfo(viejoExe).FileVersion is { } fv
                && System.Version.TryParse(fv, out var vv) && vv.ToString(3) != Version)
            {
                var guardado = Directory.CreateDirectory(Path.Combine(destino, "anterior")).FullName;
                File.Move(viejoExe, Path.Combine(guardado, "AlfaWars.exe"), true);
            }
            // Reinstalar la misma versión: se conserva la de antes que ya estaba guardada
            else if (Directory.Exists(Path.Combine(respaldo, "anterior")) && !Directory.Exists(Path.Combine(destino, "anterior")))
                Directory.Move(Path.Combine(respaldo, "anterior"), Path.Combine(destino, "anterior"));
        }
        catch { }
        // Quitar la copia de la versión anterior es lo último y no puede deshacer una instalación que salió bien
        // (antes, si un antivirus tenía abierto un archivo, se deshacía todo con el registro ya cambiado)
        try { if (Directory.Exists(respaldo)) BorrarLoNuestro(respaldo); } catch { }
    }

    /// <summary>Borra el .exe y «contenido» de una carpeta, y la carpeta si queda vacía. Lo demás que haya no se toca.</summary>
    public static void BorrarLoNuestro(string carpeta)
    {
        var exe = Path.Combine(carpeta, "AlfaWars.exe");
        if (File.Exists(exe)) File.Delete(exe);
        var cont = Path.Combine(carpeta, "contenido");
        if (Directory.Exists(cont)) Directory.Delete(cont, true);
        var anterior = Path.Combine(carpeta, "anterior");
        if (Directory.Exists(anterior)) Directory.Delete(anterior, true);
        if (!Directory.EnumerateFileSystemEntries(carpeta).Any()) Directory.Delete(carpeta);
    }

    /// <summary>3.5: la versión de antes guardada al actualizar (su .exe y su número), o null.</summary>
    public static (string exe, string version)? Anterior()
    {
        try
        {
            var carpeta = Path.GetDirectoryName(Environment.ProcessPath);
            if (carpeta is null) return null;
            var exe = Path.Combine(carpeta, "anterior", "AlfaWars.exe");
            if (!File.Exists(exe)) return null;
            var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe).FileVersion;
            return v is not null && System.Version.TryParse(v, out var vv) && vv.ToString(3) != Version ? (exe, vv.ToString(3)) : null;
        }
        catch { return null; }
    }

    /// <summary>
    /// 3.5: vuelve a la versión de antes. Se copia a la carpeta temporal (desde dentro de la instalación no podría apartarla) y se
    /// instala sola, como al actualizar; luego se abre. Tus datos no se tocan.
    /// </summary>
    public static void VolverAAnterior()
    {
        if (Anterior() is not { } a) throw new InvalidOperationException("no hay versión anterior guardada");
        var carpeta = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "AlfaWars-volver")).FullName;
        var copia = Path.Combine(carpeta, "Instalar-AlfaWars.exe");
        File.Copy(a.exe, copia, true);
        // La versión de antes no sabe de esta carpeta: se quita ya (si no, se quedaría para siempre al instalar ella)
        try { Directory.Delete(Path.GetDirectoryName(a.exe)!, true); } catch { }
        Process.Start(new ProcessStartInfo(copia, "/instalar /silencioso /abrir") { UseShellExecute = false, WorkingDirectory = carpeta });
    }

    /// <summary>¿Es la carpeta de una instalación nuestra aunque le falte el .exe (antivirus, instalación a medias)?</summary>
    public static bool EsNuestra(string carpeta)
    {
        if (File.Exists(Path.Combine(carpeta, "contenido", "novedades.json"))) return true;
        using var k = Registry.CurrentUser.OpenSubKey(ClaveDesinstalar);
        return k?.GetValue("InstallLocation") is string c && string.Equals(Path.GetFullPath(c).TrimEnd('\\'), Path.GetFullPath(carpeta).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>¿Está puesto «Iniciar con Windows»? (al actualizar se respeta lo que tenías)</summary>
    public static bool ConWindowsAhora()
    {
        using var run = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        return run?.GetValue("AlfaWars") is not null;
    }

    public static void Desinstalar(bool borrarDatos)
    {
        CerrarOtros();
        var carpeta = Instalada()?.carpeta ?? CarpetaPorDefecto;
        Borrar(AccesoMenu); Borrar(AccesoEscritorio);
        using (var run = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true)) run?.DeleteValue("AlfaWars", false);
        // El desinstalador vive dentro de la carpeta: se borra cuando ESTE proceso termine (antes se esperaban 2 s fijos y, como la
        // ventana seguía abierta hasta pulsar «Cerrar», el .exe y su carpeta se quedaban para siempre). Solo si de verdad es la de
        // Alfa Wars (antes se borraba la carpeta que dijera el registro, sin comprobarlo). También la copia «.anterior» que quedara.
        if (File.Exists(Path.Combine(carpeta, "AlfaWars.exe")))
        {
            // Solo se borra lo de Alfa Wars (el .exe y «contenido») y la carpeta si queda vacía: si guardaste otras cosas ahí, se quedan.
            // Las rutas van en variables de entorno, no dentro de la orden: un nombre de carpeta con comillas raras (D’Angelo) ya no
            // puede romperla. Y PowerShell desde su ruta de Windows, no el primero que se encuentre.
            const string orden = "Wait-Process -Id $env:AW_PID -ErrorAction SilentlyContinue; Start-Sleep -Seconds 1; " +
                "foreach ($c in @($env:AW_CARPETA, $env:AW_ANTERIOR)) { if (Test-Path -LiteralPath $c) { " +
                "Remove-Item -LiteralPath (Join-Path $c 'AlfaWars.exe') -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item -LiteralPath (Join-Path $c 'contenido') -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item -LiteralPath (Join-Path $c 'anterior') -Recurse -Force -ErrorAction SilentlyContinue; " +
                "if (-not (Get-ChildItem -LiteralPath $c -Force)) { Remove-Item -LiteralPath $c -Force -ErrorAction SilentlyContinue } } }; " +
                "Remove-Item -LiteralPath $env:AW_NET -Recurse -Force -ErrorAction SilentlyContinue";
            var ps = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
                "-NoProfile -WindowStyle Hidden -EncodedCommand " + Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(orden)))
                { CreateNoWindow = true, UseShellExecute = false };
            ps.Environment["AW_PID"] = Environment.ProcessId.ToString();
            ps.Environment["AW_CARPETA"] = carpeta;
            ps.Environment["AW_ANTERIOR"] = carpeta.TrimEnd('\\', '/') + ".anterior";
            // Lo que .NET desempaqueta en la carpeta temporal al abrir Alfa Wars (una carpeta por versión)
            ps.Environment["AW_NET"] = Path.Combine(Path.GetTempPath(), ".net", "AlfaWars");
            Process.Start(ps);
        }
        // La entrada de «Aplicaciones» se quita cuando el programa ya está en camino de borrarse
        Registry.CurrentUser.DeleteSubKeyTree(ClaveDesinstalar, false);
        // Tus datos, lo último y aparte: si un archivo está en uso, lo demás ya está hecho y se dice qué quedó
        if (borrarDatos && Directory.Exists(Datos))
        {
            try { Directory.Delete(Datos, true); }
            catch (Exception ex) { throw new IOException($"Alfa Wars se desinstaló, pero no se pudieron borrar todos tus datos de «{Datos}» ({ex.Message}). Puedes borrar esa carpeta a mano."); }
        }
    }

    private static void Borrar(string f) { try { File.Delete(f); } catch { } }

    /// <summary>Cierra Alfa Wars si está abierto (menos este mismo proceso, que puede ser la app desinstalándose).</summary>
    private static void CerrarOtros()
    {
        var otros = Process.GetProcessesByName("AlfaWars").Where(p => p.Id != Environment.ProcessId).ToList();
        if (otros.Count == 0) return;
        // Primero se le pide que se cierre ella misma (así guarda tus ajustes); solo si no lo hace en 5 s, se cierra a la fuerza.
        // Antes se cerraba a la fuerza siempre, y se podía perder lo último que habías cambiado.
        try
        {
            using var cerrar = System.Threading.EventWaitHandle.OpenExisting("AlfaWars-LaJauria-cerrar");
            cerrar.Set();
            foreach (var p in otros) p.WaitForExit(5000);
        }
        catch { }
        foreach (var p in otros) { try { if (!p.HasExited) { p.Kill(); p.WaitForExit(5000); } } catch { } }
    }

    private static void CrearAcceso(string ruta, string objetivo)
    {
        var tipo = Type.GetTypeFromProgID("WScript.Shell")!;
        dynamic shell = Activator.CreateInstance(tipo)!;
        dynamic acceso = shell.CreateShortcut(ruta);
        acceso.TargetPath = objetivo;
        acceso.WorkingDirectory = Path.GetDirectoryName(objetivo);
        acceso.Description = "Alfa Wars · guía para Guild Wars 2";
        acceso.Save();
    }
}

/// <summary>Decide al arrancar si Alfa Wars se abre como instalador o desinstalador.</summary>
public static class ModoInstalador
{
    /// <summary>
    /// Instalador si el .exe se llama «Instalar-…» o recibe /instalar; desinstalador con /desinstalar.
    /// Devuelve true si se encargó del arranque (la app normal no debe abrirse).
    /// </summary>
    public static bool Arrancar(string[] args)
    {
        bool desinstalar = args.Contains("/desinstalar");
        bool instalar = args.Contains("/instalar") || Path.GetFileName(Environment.ProcessPath ?? "").StartsWith("Instalar", StringComparison.OrdinalIgnoreCase);
        if (!desinstalar && !instalar) return false;
        if (args.Contains("/silencioso"))
        {
            int codigo = 0;
            try
            {
                if (desinstalar) Motor.Desinstalar(false);
                else
                {
                    bool habia = Motor.Instalada() is not null;
                    var destino = Motor.Instalada()?.carpeta ?? Motor.CarpetaPorDefecto;
                    Motor.Instalar(new Motor.Opciones(destino,
                        !habia || File.Exists(Motor.AccesoEscritorio), !habia || File.Exists(Motor.AccesoMenu), Motor.ConWindowsAhora()), new Progress<(double, string)>());
                    // 3.2: al actualizar desde la app («Actualizar ahora»), se vuelve a abrir la versión nueva
                    if (args.Contains("/abrir")) Process.Start(new ProcessStartInfo(Path.Combine(destino, "AlfaWars.exe")) { UseShellExecute = true, WorkingDirectory = destino });
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message); codigo = 1;
                if (!desinstalar && args.Contains("/abrir"))
                {
                    // 3.2: si falló después de cerrar Alfa Wars, no te quedes sin ella: se vuelve a abrir la que haya (la de antes, si
                    // se deshizo) y el fallo queda en su registro, para que el informe de salud lo enseñe.
                    try { Api.Registro.Escribir("Actualizar: el instalador falló: " + ex.Message); } catch { }
                    try
                    {
                        if (Motor.Instalada() is { } i)
                            Process.Start(new ProcessStartInfo(Path.Combine(i.carpeta, "AlfaWars.exe")) { UseShellExecute = true, WorkingDirectory = i.carpeta });
                    }
                    catch { }
                }
            }
            Application.Current.Shutdown(codigo);
            return true;
        }
        var v = new Asistente(desinstalar);
        if (args.SkipWhile(a => a != "/capturas").Skip(1).FirstOrDefault() is string carpeta) v.Capturas = carpeta;
        Application.Current.ShutdownMode = ShutdownMode.OnMainWindowClose;
        Application.Current.MainWindow = v;
        v.Show();
        return true;
    }
}

/// <summary>El asistente: Bienvenida → Opciones → Instalando → Listo (o la pantalla de desinstalar).</summary>
public sealed class Asistente : Window
{
    private static readonly Brush Fondo = Pincel("#151A16"), Fondo2 = Pincel("#1C221D"), Tarjeta = Pincel("#202721"), Borde = Pincel("#323B33"),
        Acento = Pincel("#8BE04E"), Texto = Pincel("#E8EDE6"), Tenue = Pincel("#8F998F"), Rojo = Pincel("#E0674B");

    private readonly ContentControl _pagina = new();
    private ScrollViewer? _desplazar;
    private readonly Button _atras = Boton("Atrás", false), _siguiente = Boton("Siguiente", true), _cancelar = Boton("Cancelar", false);
    private readonly TextBlock _paso = new() { Foreground = Tenue, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
    private readonly bool _desinstalar;
    private int _actual;
    private string _carpeta = Motor.Instalada()?.carpeta ?? Motor.CarpetaPorDefecto;
    // Al actualizar, se respeta lo que tenías (antes cada actualización apagaba «Iniciar con Windows» y volvía a poner el acceso
    // del escritorio aunque lo hubieras quitado)
    private static readonly bool HabiaInstalacion = Motor.Instalada() is not null;
    private readonly CheckBox _escritorio = Casilla("Crear un acceso directo en el escritorio", !HabiaInstalacion || File.Exists(Motor.AccesoEscritorio));
    private readonly CheckBox _menu = Casilla("Crear un acceso directo en el menú Inicio", !HabiaInstalacion || File.Exists(Motor.AccesoMenu));
    // 0.9.15: marcado en una instalación nueva: GW2 no abre Alfa Wars, y así está listo cuando juegues
    private readonly CheckBox _conWindows = Casilla("Iniciar Alfa Wars con Windows (recomendado)", !HabiaInstalacion || Motor.ConWindowsAhora());
    private readonly CheckBox _abrir = Casilla("Abrir Alfa Wars ahora", true);
    private readonly CheckBox _borrarDatos = Casilla("Borrar también mis datos: ajustes, metas, la clave de API, la enciclopedia descargada, tus guías hechas a mano, el historial del oro y las copias de seguridad", false);
    private readonly ProgressBar _barra = new() { Height = 6, Maximum = 1, Foreground = Pincel("#8BE04E"), Background = Pincel("#323B33"), BorderThickness = new Thickness(0) };
    private readonly TextBlock _estado = new() { Foreground = Pincel("#8F998F"), Margin = new Thickness(0, 10, 0, 0) };
    private string? _error;
    public string? Capturas { get; set; }

    public Asistente(bool desinstalar)
    {
        _desinstalar = desinstalar;
        // Cerrar a mitad de instalar dejaba la instalación a medias: mientras copia, la ventana no se cierra
        Closing += (_, e) => { if (_instalando) { e.Cancel = true; _estado.Text = "Espera a que acabe de instalar (unos segundos)…"; } };
        Title = desinstalar ? "Desinstalar Alfa Wars" : $"Instalar Alfa Wars {Motor.Version}";
        Width = 640; Height = 470; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Fondo; Foreground = Texto; FontFamily = new FontFamily("Segoe UI");
        if (Application.Current.TryFindResource("Logo") is ImageSource icono) Icon = icono;

        // Cabecera con el logo
        var cabecera = new DockPanel { Background = Fondo2, Height = 84 };
        var logo = new Image { Width = 52, Height = 52, Margin = new Thickness(22, 0, 14, 0) };
        logo.Source = Application.Current.TryFindResource("Logo") as ImageSource;
        DockPanel.SetDock(logo, Dock.Left);
        cabecera.Children.Add(logo);
        var titulos = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titulos.Children.Add(new TextBlock { Text = "A L F A   W A R S", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = Texto });
        titulos.Children.Add(new TextBlock { Text = $"Guía para Guild Wars 2 · versión {Motor.Version} · La Jauría", FontSize = 12, Foreground = Tenue });
        cabecera.Children.Add(titulos);
        var linea = new Border { Height = 2, Background = Acento, HorizontalAlignment = HorizontalAlignment.Left, Width = 90 };

        // Pie con botones
        var pie = new DockPanel { Background = Fondo2, Height = 62, LastChildFill = false };
        _paso.Margin = new Thickness(22, 0, 0, 0);
        DockPanel.SetDock(_paso, Dock.Left);
        pie.Children.Add(_paso);
        foreach (var b in new[] { _cancelar, _siguiente, _atras }) { DockPanel.SetDock(b, Dock.Right); pie.Children.Add(b); }
        _cancelar.Margin = new Thickness(8, 0, 22, 0);
        _atras.Click += (_, _) => Ir(_actual - 1);
        _siguiente.Click += (_, _) => Siguiente();
        _cancelar.Click += (_, _) => Close();

        var raiz = new DockPanel { Background = Fondo };
        DockPanel.SetDock(cabecera, Dock.Top); DockPanel.SetDock(linea, Dock.Top); DockPanel.SetDock(pie, Dock.Bottom);
        raiz.Children.Add(cabecera); raiz.Children.Add(linea); raiz.Children.Add(pie);
        _pagina.Margin = new Thickness(30, 22, 30, 10);
        // 1.0: si una página tiene más avisos de la cuenta, se desplaza en vez de cortarse
        _desplazar = new ScrollViewer { Content = _pagina, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        raiz.Children.Add(_desplazar);
        Content = raiz;
        Ir(0);
        Loaded += async (_, _) => { if (Capturas is not null) await HacerCapturas(); };
    }

    // ---------------- páginas ----------------

    private void Ir(int n)
    {
        _actual = n;
        _desplazar?.ScrollToTop();   // 1.0: cada página empieza arriba
        if (_desinstalar) { PaginaDesinstalar(n); return; }
        _atras.Visibility = n is 1 ? Visibility.Visible : Visibility.Hidden;
        _cancelar.Visibility = n < 2 ? Visibility.Visible : Visibility.Hidden;
        _siguiente.IsEnabled = true;
        _paso.Text = $"Paso {Math.Min(n + 1, 4)} de 4";
        switch (n)
        {
            case 0: _pagina.Content = Bienvenida(); _siguiente.Content = "Siguiente"; break;
            case 1: _pagina.Content = Opciones(); _siguiente.Content = Motor.Instalada() is null ? "Instalar" : "Actualizar"; break;
            case 2: _pagina.Content = Instalando(); _siguiente.Content = "…"; _siguiente.IsEnabled = false; break;
            default: _pagina.Content = Listo(); _siguiente.Content = "Finalizar"; break;
        }
    }

    private async void Siguiente()
    {
        if (_desinstalar) { await PasoDesinstalar(); return; }
        if (_actual == 3) { Finalizar(); return; }
        Ir(_actual + 1);
        if (_actual == 2) await InstalarAhora();
    }

    /// <summary>«1.0» para 1.0.0, «1.2.3» para 1.2.3.</summary>
    internal static string VersionCorta(string v) => v.EndsWith(".0") && v.Count(c => c == '.') == 2 ? v[..^2] : v;

    private UIElement Bienvenida()
    {
        var s = Pila();
        // 1.0: qué es, de un vistazo (antes la pantalla quedaba medio vacía)
        s.Children.Add(Titulo($"Bienvenido a Alfa Wars {VersionCorta(Motor.Version)}"));
        s.Children.Add(Parrafo("Tu compañero para Guild Wars 2:\n◆  un panel encima del juego con eventos, tu guía y la Bóveda del Brujo\n◆  rutas completas para tus legendarias y lo que te falta\n◆  oro: qué vender, qué fabricar y qué revender en el Bazar"));
        var ya = Motor.Instalada();
        if (ya is { } y && Motor.EsMasNueva(y.version, Motor.Version))
            s.Children.Add(Aviso($"Ya tienes Alfa Wars {y.version}, más nueva que esta ({Motor.Version}). Si sigues, volverás a la {Motor.Version}; tus ajustes y metas se conservan.", Pincel("#E0B04B")));
        else
            s.Children.Add(Aviso(ya is null ? "Instalación nueva." : $"Ya tienes Alfa Wars {ya.Value.version}. Se actualizará a la {Motor.Version} y conservarás tus ajustes, metas y enciclopedia.", Acento));
        if (!Motor.HayGuildWars2())
            s.Children.Add(Aviso("No encontré Guild Wars 2 en este equipo. Alfa Wars se instala igual; su panel aparecerá encima del juego cuando abras GW2 con Alfa Wars abierto.", Pincel("#E0B04B")));
        s.Children.Add(Parrafo("Sin permisos de administrador. Solo lee lo que GW2 comparte y la API oficial: no toca el juego ni automatiza nada."));
        // 1.0: si hay más avisos (GW2 no encontrado, versión más nueva), la página se desplaza en vez de cortarse
        return s;
    }

    private UIElement Opciones()
    {
        var s = Pila();
        s.Children.Add(Titulo("Opciones"));
        s.Children.Add(new TextBlock { Text = "Carpeta de instalación", Foreground = Tenue, Margin = new Thickness(0, 0, 0, 4) });
        var fila = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
        var cambiar = Boton("Cambiar…", false);
        cambiar.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(cambiar, Dock.Right);
        var texto = new TextBox { Text = _carpeta, IsReadOnly = true, Background = Fondo2, Foreground = Texto, BorderBrush = Borde, Padding = new Thickness(8, 6, 8, 6) };
        cambiar.Click += (_, _) =>
        {
            var d = new OpenFolderDialog { Title = "Elige dónde instalar Alfa Wars" };
            // Si eliges una carpeta que ya se llama AlfaWars, se usa tal cual (antes salía «…\AlfaWars\AlfaWars»)
            if (d.ShowDialog(this) == true)
            {
                _carpeta = string.Equals(Path.GetFileName(d.FolderName.TrimEnd('\\', '/')), "AlfaWars", StringComparison.OrdinalIgnoreCase)
                    ? d.FolderName : Path.Combine(d.FolderName, "AlfaWars");
                texto.Text = _carpeta;
            }
        };
        fila.Children.Add(cambiar); fila.Children.Add(texto);
        s.Children.Add(fila);
        s.Children.Add(new TextBlock { Text = $"Ocupa unos {Motor.Tamano / 1_048_576} MB" + (Motor.LibresMb(_carpeta) is long l ? $" (quedan {l:N0} MB libres en ese disco)" : "") +
            ". Tus ajustes y la enciclopedia van aparte, en tu carpeta de usuario.", Foreground = Tenue, FontSize = 12, Margin = new Thickness(0, -10, 0, 14), TextWrapping = TextWrapping.Wrap });
        s.Children.Add(Suelto(_escritorio)); s.Children.Add(Suelto(_menu)); s.Children.Add(Suelto(_conWindows));
        return s;
    }

    private UIElement Instalando()
    {
        var s = Pila();
        s.Children.Add(Titulo(Motor.Instalada() is null ? "Instalando…" : "Actualizando…"));
        s.Children.Add(Parrafo("No cierres esta ventana."));
        s.Children.Add(new Border { Height = 20 });
        s.Children.Add(Suelto(_barra));
        s.Children.Add(Suelto(_estado));
        return s;
    }

    private UIElement Listo()
    {
        var s = Pila();
        if (_error is not null)
        {
            s.Children.Add(Titulo("No se pudo instalar"));
            s.Children.Add(Aviso(_error, Rojo));
            s.Children.Add(Parrafo("Tu versión anterior quedó tal como estaba. Cierra Alfa Wars si está abierto y vuelve a intentarlo."));
            _abrir.IsChecked = false; _abrir.Visibility = Visibility.Collapsed;
            return s;
        }
        s.Children.Add(Titulo("¡Listo! 🐺"));
        s.Children.Add(Parrafo($"Alfa Wars {Motor.Version} quedó instalado."));
        s.Children.Add(Aviso("Para empezar: abre Alfa Wars, conecta tu clave de API y descarga la enciclopedia (el asistente te guía).", Acento));
        s.Children.Add(Parrafo("· GW2 no abre Alfa Wars: ábrelo antes de jugar (o deja marcado «Iniciar Alfa Wars con Windows»).\n· GW2 en «Ventana sin bordes» para ver el lobo y las flechas encima.\n· Ctrl+Alt+A abre la ventana; Ctrl+Alt+O abre el menú dentro del juego."));
        s.Children.Add(Suelto(_abrir));
        return s;
    }

    private bool _instalando;

    private async Task InstalarAhora()
    {
        _instalando = true;
        var o = new Motor.Opciones(_carpeta, _escritorio.IsChecked == true, _menu.IsChecked == true, _conWindows.IsChecked == true);
        var avance = new Progress<(double v, string t)>(p => { _barra.Value = p.v; _estado.Text = p.t; });
        try { await Task.Run(() => Motor.Instalar(o, avance)); }
        catch (UnauthorizedAccessException) { _error = "Windows no deja escribir en esa carpeta. Elige otra (por ejemplo, la que viene por defecto)."; }
        catch (InvalidOperationException ex) { _error = ex.Message; }
        catch (IOException ex) { _error = "Algún archivo está en uso: " + ex.Message; }
        catch (Exception ex) { _error = ex.Message; }
        _instalando = false;
        Ir(3);
    }

    private void Finalizar()
    {
        if (_error is null && _abrir.IsChecked == true)
        {
            var exe = Path.Combine(_carpeta, "AlfaWars.exe");
            try { Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = _carpeta }); } catch { }
        }
        Close();
    }

    // ---------------- desinstalar ----------------

    private void PaginaDesinstalar(int n)
    {
        _desplazar?.ScrollToTop();
        _atras.Visibility = Visibility.Hidden;
        _paso.Text = "";
        var s = Pila();
        if (n == 0)
        {
            s.Children.Add(Titulo("Desinstalar Alfa Wars"));
            s.Children.Add(Parrafo("Se quitarán el programa, los accesos directos y el inicio con Windows."));
            s.Children.Add(Suelto(_borrarDatos));
            s.Children.Add(Parrafo("Si no marcas la casilla, tus ajustes y metas se quedan por si vuelves a instalarlo."));
            _siguiente.Content = "Desinstalar";
        }
        else
        {
            s.Children.Add(Titulo(_error is null ? "Alfa Wars se desinstaló" : "No se pudo desinstalar"));
            s.Children.Add(_error is null ? Parrafo("Gracias por probarlo. ¡Nos vemos en Tyria! 🐺") : Aviso(_error, Rojo));
            _siguiente.Content = "Cerrar";
            _cancelar.Visibility = Visibility.Hidden;
        }
        _pagina.Content = s;
    }

    private async Task PasoDesinstalar()
    {
        if (_actual == 1) { Close(); return; }
        // La casilla se lee aquí, en el hilo de la ventana: leerla dentro de Task.Run lanzaba «el propietario es otro subproceso» y no
        // se desinstalaba nada.
        bool borrarDatos = _borrarDatos.IsChecked == true;
        try { await Task.Run(() => Motor.Desinstalar(borrarDatos)); } catch (Exception ex) { _error = ex.Message; }
        Ir(1);
    }

    // ---------------- capturas para revisar el diseño ----------------

    private async Task HacerCapturas()
    {
        Directory.CreateDirectory(Capturas!);
        for (int i = 0; i < (_desinstalar ? 2 : 4); i++)
        {
            if (_desinstalar) { Ir(i); }
            else if (i == 2) { Ir(1); _pagina.Content = Instalando(); _barra.Value = 0.6; _estado.Text = "Copiando AlfaWars.exe…"; _siguiente.Content = "…"; _siguiente.IsEnabled = false; _atras.Visibility = _cancelar.Visibility = Visibility.Hidden; _paso.Text = "Paso 3 de 4"; }
            else if (i == 1) { Ir(1); Ir(0); Ir(1); }   // ida y vuelta: es lo que rompía la página de Opciones
            else Ir(i);   // la 3 es «Listo» con sus botones de verdad (Ir no instala nada)
            await Task.Delay(400);
            UpdateLayout();
            var bmp = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bmp.Render((Visual)Content);
            var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp));
            using var f = File.Create(Path.Combine(Capturas!, $"{(_desinstalar ? "desinstalador" : "instalador")}-{i + 1}.png"));
            enc.Save(f);
        }
        Close();
    }

    // ---------------- piezas ----------------

    private static StackPanel Pila() => new();

    /// <summary>
    /// Las casillas y la barra se crean una vez y se reutilizan en cada página: antes de ponerlas en la nueva hay que quitarlas de la
    /// anterior. Sin esto, «Atrás» y luego «Siguiente» rompía la página de Opciones (WPF no deja un control en dos sitios).
    /// </summary>
    private static T Suelto<T>(T e) where T : FrameworkElement
    {
        if (e.Parent is Panel p) p.Children.Remove(e);
        return e;
    }
    private static TextBlock Titulo(string t) => new() { Text = t, FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = Texto, Margin = new Thickness(0, 0, 0, 10) };
    private static TextBlock Parrafo(string t) => new() { Text = t, Foreground = Tenue, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6), LineHeight = 20 };
    private static Border Aviso(string t, Brush color) => new()
    {
        Background = Tarjeta, BorderBrush = color, BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 8, 0, 8),
        Child = new TextBlock { Text = t, Foreground = Texto, TextWrapping = TextWrapping.Wrap, FontSize = 13 },
    };
    private static CheckBox Casilla(string t, bool marcada) => new()
    {
        Content = new TextBlock { Text = t, Foreground = Texto, FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxWidth = 540 }, IsChecked = marcada, Margin = new Thickness(0, 0, 0, 10), VerticalContentAlignment = VerticalAlignment.Top,
    };

    private static Button Boton(string t, bool principal)
    {
        var b = new Button { Content = t, Width = 112, Height = 34, Margin = new Thickness(8, 0, 0, 0), Cursor = System.Windows.Input.Cursors.Hand, FontWeight = principal ? FontWeights.SemiBold : FontWeights.Normal };
        var plantilla = new ControlTemplate(typeof(Button));
        var borde = new FrameworkElementFactory(typeof(Border));
        borde.SetValue(Border.BackgroundProperty, principal ? Pincel("#8BE04E") : Pincel("#202721"));
        borde.SetValue(Border.BorderBrushProperty, principal ? Pincel("#8BE04E") : Pincel("#323B33"));
        borde.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        borde.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));
        var contenido = new FrameworkElementFactory(typeof(ContentPresenter));
        contenido.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contenido.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        borde.AppendChild(contenido);
        plantilla.VisualTree = borde;
        var desactivado = new Trigger { Property = IsEnabledProperty, Value = false };
        desactivado.Setters.Add(new Setter(OpacityProperty, 0.4));
        plantilla.Triggers.Add(desactivado);
        b.Template = plantilla;
        b.Foreground = principal ? Pincel("#10200A") : Pincel("#E8EDE6");
        return b;
    }

    private static SolidColorBrush Pincel(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
}
