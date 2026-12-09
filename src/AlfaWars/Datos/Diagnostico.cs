using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime;
using System.Text;
using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Datos;

/// <summary>Tiempos de arranque, memoria y el informe de diagnóstico (sin la API key).</summary>
public static class Diagnostico
{
    private static readonly Stopwatch Reloj = Stopwatch.StartNew();
    private static readonly List<(string paso, long ms)> _marcas = new();

    public static IReadOnlyList<(string paso, long ms)> Marcas => _marcas;

    public static void Marca(string paso) { lock (_marcas) _marcas.Add((paso, Reloj.ElapsedMilliseconds)); }

    public static void GuardarArranque() =>
        Registro.Escribir("Arranque: " + string.Join(" · ", _marcas.Select(m => $"{m.paso} {m.ms} ms")) + $" · {TextoMemoria()}" + (UltimaLiberacion is { } u ? $" · antes de soltar lo del arranque: {u.antes} MB" : ""));

    /// <summary>RAM que Alfa Wars ocupa ahora mismo (lo que el Administrador de tareas llama «memoria»).</summary>
    public static long MemoriaMb() { using var p = Process.GetCurrentProcess(); return p.WorkingSet64 / 1_048_576; }

    /// <summary>Memoria reservada en total (incluye lo que Windows ya pasó al disco porque no se usa).</summary>
    public static long ReservadaMb() { using var p = Process.GetCurrentProcess(); return p.PrivateMemorySize64 / 1_048_576; }

    public static string TextoMemoria() => $"{MemoriaMb()} MB de RAM en uso ({ReservadaMb()} MB reservados; montón de .NET {GC.GetTotalMemory(false) / 1_048_576} MB)";

    /// <summary>Tras cargar la enciclopedia, devuelve a Windows la memoria temporal que usó la descompresión.</summary>
    public static void CompactarMemoria()
    {
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
    }

    [System.Runtime.InteropServices.DllImport("psapi.dll")] private static extern bool EmptyWorkingSet(IntPtr proceso);

    /// <summary>
    /// Devuelve a Windows la RAM que solo se usó al arrancar (descomprimir la enciclopedia, leer la cuenta, preparar el código).
    /// Medido: de ~280 MB a ~45 MB mientras juegas. Lo que vuelva a hacer falta (abrir la ventana, buscar) Windows lo trae solo.
    /// </summary>
    public static void SoltarMemoria(string motivo)
    {
        try
        {
            long antes = MemoriaMb();
            CompactarMemoria();
            using var p = Process.GetCurrentProcess();
            EmptyWorkingSet(p.Handle);
            // Justo después la cifra sale artificialmente baja: se anota a los 10 s, con lo que de verdad se sigue usando
            var cuando = DateTime.Now;
            _ = Task.Delay(10_000).ContinueWith(_ => UltimaLiberacion = (cuando, antes, MemoriaMb(), motivo));
        }
        catch (Exception ex) { Registro.Escribir("Soltar memoria: " + ex.Message); }
    }

    public static (DateTime cuando, long antes, long despues, string motivo)? UltimaLiberacion { get; private set; }

    /// <summary>Tamaño de cada archivo o carpeta de datos (en KB).</summary>
    public static List<(string nombre, long kb)> Archivos()
    {
        var r = new List<(string, long)>();
        foreach (var f in Directory.GetFiles(Rutas.Datos).Where(f => !f.EndsWith(".tmp")))
            r.Add((Path.GetFileName(f), new FileInfo(f).Length / 1024));
        foreach (var d in Directory.GetDirectories(Rutas.Datos))
            r.Add((Path.GetFileName(d) + "\\", Directory.GetFiles(d, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) / 1024));
        return r.OrderByDescending(x => x.Item2).ToList();
    }

    public static IEnumerable<string> UltimosErrores(int n = 20)
    {
        try { return File.Exists(Registro.Ruta) ? File.ReadLines(Registro.Ruta).Reverse().Take(n) : Array.Empty<string>(); }
        catch { return Array.Empty<string>(); }
    }

    /// <summary>Informe para pedir ayuda: versión, sistema, datos y últimos errores. Nunca incluye la API key.</summary>
    public static string Informe()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Alfa Wars {typeof(Diagnostico).Assembly.GetName().Version?.ToString(3)}");
        sb.AppendLine($"Windows {Environment.OSVersion.Version} · .NET {Environment.Version} · {(Environment.Is64BitProcess ? "64" : "32")} bits");
        sb.AppendLine($"Memoria: {TextoMemoria()}");
        if (UltimaLiberacion is { } u) sb.AppendLine($"Última liberación ({u.motivo}, {u.cuando:HH:mm}): de {u.antes} a {u.despues} MB");
        sb.AppendLine("Arranque: " + string.Join(" · ", _marcas.Select(m => $"{m.paso} {m.ms} ms")));
        var cat = Estado.Catalogo;
        sb.AppendLine(cat is null ? "Enciclopedia: no cargada" : $"Enciclopedia: {cat.Objetos.Count} objetos · {cat.Recetas.Count} recetas · {cat.Logros.Count} logros · del {cat.Fecha:dd/MM/yyyy}");
        sb.AppendLine(Estado.Cuenta is null ? "API: sin conectar" : $"API: conectada · {Estado.Cuenta.Personajes.Count} personajes");
        sb.AppendLine("Juego: " + (Estado.Jugador is null ? "cerrado" : $"abierto · mapa {Estado.Jugador.MapaId}"));
        // El nombre de la copia de personajes lleva una huella de tu clave: se oculta en el informe
        sb.AppendLine("Archivos: " + string.Join(", ", Archivos().Select(a => $"{(a.nombre.StartsWith("personajes-api-") ? "personajes-api-….json" : a.nombre)} {a.kb} KB")));
        var aj = Estado.Ajustes;
        if (aj.Usos.Count > 0) sb.AppendLine("Lo que usas: " + string.Join(", ", aj.Usos.OrderByDescending(u => u.Value).Take(25).Select(u => $"{u.Key} {u.Value}")));
        if (aj.FlechasMal.Count > 0) { sb.AppendLine("Flechas 👎:"); foreach (var f in aj.FlechasMal.Take(10)) sb.AppendLine("  " + f); }
        sb.AppendLine("Últimos registros:");
        foreach (var l in UltimosErrores(15).Reverse()) sb.AppendLine("  " + l);
        // Y tu carpeta de usuario de Windows (sale en los errores con rutas) como %USERPROFILE%
        return SinUsuario(sb.ToString());
    }

    /// <summary>
    /// 3.2: tu carpeta de usuario de Windows (lleva tu nombre) como %USERPROFILE%: en el informe, en Diagnóstico y en la salud. Antes la
    /// ruta de datos salía tal cual en Ajustes, también en modo retransmitir.
    /// </summary>
    public static string SinUsuario(string t)
    {
        var perfil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return perfil.Length > 3 ? t.Replace(perfil, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase) : t;
    }

    /// <summary>Borra lo que se puede volver a descargar (mapas, nombres, vendedores consultados). No toca tus ajustes.</summary>
    public static int LimpiarCaches()
    {
        int n = 0;
        foreach (var d in new[] { "mapas", "referencias" })
        {
            var ruta = Path.Combine(Rutas.Datos, d);
            if (Directory.Exists(ruta)) { n += Directory.GetFiles(ruta).Length; Directory.Delete(ruta, true); }
        }
        foreach (var f in new[] { "vendedores-wiki.json", "vendedores-wiki.json.bak" })
        {
            var ruta = Path.Combine(Rutas.Datos, f);
            if (File.Exists(ruta)) { File.Delete(ruta); n++; }
        }
        return n;
    }
}

/// <summary>Copias de seguridad de tus datos (ajustes, metas, historial, guías). Nunca incluyen la API key.</summary>
public static class Copias
{
    private static readonly string[] Incluir = { "progreso.json", "historial-oro.json", "vendedores-wiki.json" };
    public static string Carpeta => Directory.CreateDirectory(Path.Combine(Rutas.Datos, "copias")).FullName;

    /// <summary>Crea un .zip con tus datos.</summary>
    public static void Crear(string destino)
    {
        // Lo que estuviera esperando para guardarse entra en la copia
        if (System.Windows.Application.Current?.Dispatcher.CheckAccess() == true) Progreso.GuardarPendiente();
        // Se arma en un .tmp y se mueve al final: una copia a medias (archivo en uso, disco lleno) no queda con el nombre bueno
        // (antes, la copia diaria rota impedía hacer otra ese día)
        var tmp = destino + ".tmp";
        if (File.Exists(tmp)) File.Delete(tmp);
        try
        {
            using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
            {
                foreach (var f in Incluir.Select(f => Path.Combine(Rutas.Datos, f)).Where(File.Exists))
                    using (var lector = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var entrada = zip.CreateEntry(Path.GetFileName(f)).Open())
                        lector.CopyTo(entrada);
                foreach (var g in Directory.GetFiles(Rutas.GuiasUsuario, "*.json"))
                    zip.CreateEntryFromFile(g, "guias/" + Path.GetFileName(g));
            }
            File.Move(tmp, destino, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    /// <summary>¿Esta entrada de una copia se restaura? Solo los archivos conocidos y «guias/<nombre>.json», de 50 MB como mucho.</summary>
    internal static bool SeRestaura(string ruta, string nombre, long largo)
    {
        bool guia = ruta.StartsWith("guias/") && nombre.EndsWith(".json") && ruta == "guias/" + nombre
                    && nombre.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !nombre.Contains("..");
        return (Incluir.Contains(ruta) || guia) && largo <= 50_000_000;
    }

    /// <summary>Restaura un .zip de copia (antes guarda una copia de lo que hay ahora, por si acaso).</summary>
    public static void Restaurar(string origen)
    {
        ZipArchive abierto;
        try { abierto = ZipFile.OpenRead(origen); }
        catch (InvalidDataException) { throw new InvalidDataException("Ese archivo no es una copia de Alfa Wars (no es un .zip válido). No se ha cambiado nada."); }
        using var zip = abierto;
        // Antes de tocar nada: que los ajustes de la copia se puedan leer (antes se ponían igual y, al arrancar, se recuperaba en
        // silencio tu .bak de antes: creías haber restaurado y no)
        if (zip.GetEntry("progreso.json") is { } ajustes)
        {
            using var r = new StreamReader(ajustes.Open());
            try { if (Progreso.Deserializar(r.ReadToEnd()) is null) throw new InvalidDataException(); }
            catch (Exception) { throw new InvalidDataException("La copia está dañada: sus ajustes no se pueden leer. No se ha cambiado nada."); }
        }
        // 0.9.14: un .zip sin nada de Alfa Wars no se toma por una copia (antes «se restauraba» sin cambiar nada y se cerraba)
        if (!zip.Entries.Any(e => e.Name.Length > 0 && SeRestaura(e.FullName, e.Name, e.Length)))
            throw new InvalidDataException("Ese .zip no tiene nada de Alfa Wars que restaurar. No se ha cambiado nada.");
        Crear(Path.Combine(Carpeta, $"antes-de-restaurar-{DateTime.Now:yyyyMMdd-HHmmss}.zip"));
        // Desde aquí, nada de Alfa Wars escribe encima de lo que se restaura (antes se congelaba al final)
        Datos.ArchivoSeguro.Congelado = true;
        foreach (var e in zip.Entries)
        {
            if (e.Name.Length == 0) continue;
            // Solo lo que sabemos restaurar: los archivos conocidos o «guias/<nombre>.json» sin rutas raras. Antes «guias/../cuenta.json»
            // pasaba el filtro y una copia manipulada podía cambiar otros archivos; y sin límite de tamaño podía llenar el disco
            if (!SeRestaura(e.FullName, e.Name, e.Length)) continue;
            var raiz = Path.GetFullPath(Rutas.Datos).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var ruta = Path.GetFullPath(Path.Combine(Rutas.Datos, e.FullName));
            if (!ruta.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            // Primero a un .tmp y luego se cambia: si la copia está cortada, tu archivo actual no queda a medias
            e.ExtractToFile(ruta + ".tmp", true);
            File.Move(ruta + ".tmp", ruta, true);
            // La copia de seguridad (.bak) era de lo de antes: fuera, para que no se recupere en lugar de lo restaurado
            try { File.Delete(ruta + ".bak"); } catch { }
        }
    }

    /// <summary>Una copia automática al día; se guardan las 7 últimas.</summary>
    public static void Diaria()
    {
        try
        {
            var hoy = Path.Combine(Carpeta, $"auto-{DateTime.Now:yyyy-MM-dd}.zip");
            if (!File.Exists(hoy)) Crear(hoy);
            foreach (var vieja in Directory.GetFiles(Carpeta, "auto-*.zip").OrderByDescending(f => f).Skip(7)) File.Delete(vieja);
            // Antes estas no se borraban nunca: se guardan las 5 últimas de cada tipo
            foreach (var vieja in Directory.GetFiles(Carpeta, "antes-de-restaurar-*.zip").OrderByDescending(f => f).Skip(5)) File.Delete(vieja);
            foreach (var vieja in Directory.GetFiles(Rutas.Datos, "*.dañado-*", SearchOption.AllDirectories).OrderByDescending(File.GetLastWriteTime).Skip(5)) File.Delete(vieja);
            // La lista de mapas de antes de la 0.8.9 (ahora es lista-2.json)
            foreach (var n in new[] { "lista.json", "lista.json.bak" }) { var f = Path.Combine(Rutas.Datos, "mapas", n); if (File.Exists(f)) File.Delete(f); }
        }
        catch (Exception ex) { Registro.Escribir("Copia diaria: " + ex.Message); }
    }

    public static List<FileInfo> Lista() => Directory.GetFiles(Carpeta, "*.zip").Select(f => new FileInfo(f)).OrderByDescending(f => f.LastWriteTime).ToList();
}
