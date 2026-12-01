using System.IO;
using System.Text;
using AlfaWars.Api;

namespace AlfaWars.Datos;

/// <summary>
/// Guardado a prueba de cortes: se escribe en un archivo temporal y luego se reemplaza el bueno, dejando el anterior
/// como «.bak». Al leer, si el archivo está dañado o vacío, se recupera la copia.
/// </summary>
public static class ArchivoSeguro
{
    // Un cerrojo por archivo: guardar tus ajustes ya no espera a que acabe de escribirse otro archivo grande
    // (los precios del Bazar, ~1 MB, o la cuenta) en segundo plano
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> Bloqueos = new(StringComparer.OrdinalIgnoreCase);
    private static object Bloqueo(string ruta) => Bloqueos.GetOrAdd(Path.GetFullPath(ruta), _ => new object());

    /// <summary>Archivos que hubo que recuperar desde su copia en esta sesión (para avisar).</summary>
    public static List<string> Recuperados { get; } = new();

    /// <summary>
    /// Tras restaurar una copia, Alfa Wars se cierra sin volver a guardar: si no, al cerrarse escribía sus ajustes de memoria
    /// encima de los restaurados y la restauración no servía de nada.
    /// </summary>
    public static bool Congelado { get; set; }

    public static void Escribir(string ruta, string texto)
    {
        if (Congelado) return;
        lock (Bloqueo(ruta))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            var tmp = ruta + ".tmp";
            // 0.9.14: escrito a disco de verdad antes de cambiar el archivo (antes, con un corte de luz justo después, el archivo nuevo
            // podía quedar vacío aunque el cambio de nombre sí se hubiera hecho)
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var bytes = new UTF8Encoding(false).GetBytes(texto);
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);
            }
            // 0.9.14: un archivo de solo lectura (p. ej. copiado de un USB) ya no impide guardar para siempre
            foreach (var f in new[] { ruta, ruta + ".bak" })
                if (File.Exists(f) && File.GetAttributes(f).HasFlag(FileAttributes.ReadOnly)) File.SetAttributes(f, File.GetAttributes(f) & ~FileAttributes.ReadOnly);
            if (File.Exists(ruta))
            {
                try { File.Replace(tmp, ruta, ruta + ".bak", ignoreMetadataErrors: true); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { File.Copy(ruta, ruta + ".bak", true); File.Move(tmp, ruta, true); }
            }
            else File.Move(tmp, ruta, true);
        }
    }

    /// <summary>Lo que hay que contarte al arrancar: archivos recuperados (y de dónde) o dañados sin copia.</summary>
    public static List<string> Avisos { get; } = new();

    /// <summary>
    /// Lee y convierte un archivo; si falla o está vacío, prueba con su «.bak» y, si tampoco vale, con la copia diaria más reciente
    /// (copias/*.zip). Si nada vale, el dañado se guarda aparte (nunca se pierde al guardar encima). Devuelve null si no hay nada válido.
    /// </summary>
    public static T? Leer<T>(string ruta, Func<string, T?> convertir) where T : class => LeerCon(ruta, b => convertir(Texto(b)));

    /// <summary>Igual, pero con los bytes del archivo (para leer sin pasar por un texto: menos memoria con archivos grandes).</summary>
    public static T? LeerBytes<T>(string ruta, Func<byte[], T?> convertir) where T : class => LeerCon(ruta, convertir);

    /// <summary>Texto UTF-8 (con o sin BOM), como File.ReadAllText.</summary>
    private static string Texto(byte[] b)
    {
        using var r = new StreamReader(new MemoryStream(b), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return r.ReadToEnd();
    }

    private static T? LeerCon<T>(string ruta, Func<byte[], T?> convertir) where T : class
    {
        var nombre = Path.GetFileName(ruta);
        // «Dañado» = no se puede leer (vacío o JSON roto). Un archivo bueno que simplemente no sirve (p. ej. cuenta.json de otra clave)
        // no cuenta: no se aparta ni se avisa
        bool danado = false;
        foreach (var candidato in new[] { ruta, ruta + ".bak" })
        {
            if (!File.Exists(candidato)) continue;
            // La copia .bak solo se usa si el archivo principal falta o está dañado; si es bueno pero no sirve (otra clave),
            // la copia vieja no lo pisa ni se avisa de un daño que no hay
            if (candidato != ruta && File.Exists(ruta) && !danado) break;
            try
            {
                var bytes = LeerConReintentos(candidato);
                if (bytes.Length == 0) throw new InvalidDataException("archivo vacío");
                if (convertir(bytes) is not { } r) { Registro.Escribir($"{Path.GetFileName(candidato)} no sirve ahora (no está dañado)"); continue; }
                if (candidato != ruta)
                {
                    Anotar(nombre, $"⚠ {nombre} estaba dañado: se recuperó tu copia de seguridad");
                    Registro.Escribir($"{nombre} estaba dañado: se recuperó la copia .bak");
                    try { File.Copy(candidato, ruta, true); } catch { }
                }
                return r;
            }
            catch (Exception ex)
            {
                if (candidato == ruta) danado = true;
                Registro.Escribir($"No se pudo leer {Path.GetFileName(candidato)}: {ex.Message}");
            }
        }
        if (!danado) return null;   // no había nada, o no servía: no es un fallo

        // Ni el archivo ni su .bak valen: el dañado se aparta para que guardar encima no lo borre
        Apartar(ruta);
        // La copia diaria más reciente que lo tenga (las hace la app sola cada día: progreso, historial de oro y vendedores)
        foreach (var (zip, fecha, bytes) in CopiasDiarias(Path.GetDirectoryName(ruta)!, nombre))
        {
            try
            {
                if (convertir(bytes) is not { } r) continue;
                File.WriteAllBytes(ruta, bytes);
                Anotar(nombre, $"⚠ {nombre} estaba dañado: se recuperó la copia automática del {fecha:dd/MM HH:mm}");
                Registro.Escribir($"{nombre} estaba dañado (y su .bak): se recuperó de {zip}");
                return r;
            }
            catch (Exception ex) { Registro.Escribir($"La copia {zip} no sirve para {nombre}: {ex.Message}"); }
        }
        Anotar(nombre, $"⚠ {nombre} estaba dañado y no había copia buena: se empieza de nuevo (el dañado se guardó aparte, en la carpeta de datos)");
        return null;
    }

    /// <summary>
    /// 0.9.14: si otro programa (el antivirus al arrancar, una carpeta sincronizada) tiene el archivo un momento, se espera y se reintenta.
    /// Antes se tomaba por dañado y se ponía encima una copia más vieja.
    /// </summary>
    private static byte[] LeerConReintentos(string ruta)
    {
        for (int i = 0; ; i++)
        {
            try { return File.ReadAllBytes(ruta); }
            catch (IOException e) when (i < 4 && e is not FileNotFoundException and not DirectoryNotFoundException) { Thread.Sleep(150 * (i + 1)); }
        }
    }

    private static void Anotar(string nombre, string aviso)
    {
        lock (Recuperados) { Recuperados.Add(nombre); Avisos.Add(aviso); }
    }

    /// <summary>Guarda el archivo dañado como «nombre.dañado-AAAAMMDD-HHMMSS» (solo si existe).</summary>
    internal static string? Apartar(string ruta)
    {
        if (!File.Exists(ruta)) return null;
        try
        {
            // Si ya se apartó este mismo archivo (sigue igual de dañado), no se guarda otra copia en cada arranque
            var actual = File.ReadAllBytes(ruta);
            foreach (var ya in Directory.GetFiles(Path.GetDirectoryName(ruta)!, Path.GetFileName(ruta) + ".dañado-*"))
                if (new FileInfo(ya).Length == actual.Length && File.ReadAllBytes(ya).AsSpan().SequenceEqual(actual)) return ya;
            var destino = $"{ruta}.dañado-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Copy(ruta, destino, true);
            Registro.Escribir($"{Path.GetFileName(ruta)} dañado: se guardó aparte como {Path.GetFileName(destino)}");
            return destino;
        }
        catch (Exception ex) { Registro.Escribir($"No se pudo apartar {Path.GetFileName(ruta)}: {ex.Message}"); return null; }
    }

    /// <summary>Las copias diarias (copias/*.zip) que tienen ese archivo, de la más nueva a la más vieja.</summary>
    internal static IEnumerable<(string zip, DateTime fecha, byte[] bytes)> CopiasDiarias(string carpetaDatos, string nombre)
    {
        var carpeta = Path.Combine(carpetaDatos, "copias");
        if (!Directory.Exists(carpeta)) yield break;
        // 0.9.14: solo las copias automáticas («auto-AAAA-MM-DD.zip»), por la fecha de su nombre. Antes valía cualquier .zip de la carpeta:
        // la de «antes de restaurar» devolvía justo lo que habías decidido cambiar, y un .zip ajeno podía colarse
        foreach (var z in new DirectoryInfo(carpeta).GetFiles("auto-*.zip").OrderByDescending(f => f.Name, StringComparer.Ordinal))
        {
            byte[]? bytes = null;
            try
            {
                using var zip = System.IO.Compression.ZipFile.OpenRead(z.FullName);
                if (zip.GetEntry(nombre) is { } e)
                {
                    using var s = e.Open(); using var m = new MemoryStream();
                    s.CopyTo(m); bytes = m.ToArray();
                }
            }
            catch (Exception ex) { Registro.Escribir($"No se pudo abrir la copia {z.Name}: {ex.Message}"); }
            if (bytes is { Length: > 0 }) yield return (z.Name, z.LastWriteTime, bytes);
        }
    }
}
