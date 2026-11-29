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
    private static readonly object Bloqueo = new();

    /// <summary>Archivos que hubo que recuperar desde su copia en esta sesión (para avisar).</summary>
    public static List<string> Recuperados { get; } = new();

    public static void Escribir(string ruta, string texto)
    {
        lock (Bloqueo)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            var tmp = ruta + ".tmp";
            File.WriteAllText(tmp, texto, new UTF8Encoding(false));
            if (File.Exists(ruta))
            {
                try { File.Replace(tmp, ruta, ruta + ".bak", ignoreMetadataErrors: true); }
                catch (IOException) { File.Copy(ruta, ruta + ".bak", true); File.Move(tmp, ruta, true); }
            }
            else File.Move(tmp, ruta, true);
        }
    }

    /// <summary>
    /// Lee y convierte un archivo; si falla o está vacío, prueba con su «.bak». Devuelve null si no hay nada válido.
    /// </summary>
    /// <summary>Igual, pero con los bytes del archivo (para leer sin pasar por un texto: menos memoria con archivos grandes).</summary>
    public static T? LeerBytes<T>(string ruta, Func<byte[], T?> convertir) where T : class
    {
        foreach (var candidato in new[] { ruta, ruta + ".bak" })
        {
            if (!File.Exists(candidato)) continue;
            try
            {
                var bytes = File.ReadAllBytes(candidato);
                if (bytes.Length == 0) throw new InvalidDataException("archivo vacío");
                var r = convertir(bytes) ?? throw new InvalidDataException("contenido no válido");
                if (candidato != ruta)
                {
                    lock (Recuperados) Recuperados.Add(Path.GetFileName(ruta));
                    Registro.Escribir($"{Path.GetFileName(ruta)} estaba dañado: se recuperó la copia .bak");
                    try { File.Copy(candidato, ruta, true); } catch { }
                }
                return r;
            }
            catch (Exception ex) { Registro.Escribir($"No se pudo leer {Path.GetFileName(candidato)}: {ex.Message}"); }
        }
        return null;
    }

    public static T? Leer<T>(string ruta, Func<string, T?> convertir) where T : class
    {
        foreach (var candidato in new[] { ruta, ruta + ".bak" })
        {
            if (!File.Exists(candidato)) continue;
            try
            {
                var texto = File.ReadAllText(candidato);
                if (string.IsNullOrWhiteSpace(texto)) throw new InvalidDataException("archivo vacío");
                var r = convertir(texto) ?? throw new InvalidDataException("contenido no válido");
                if (candidato != ruta)
                {
                    lock (Recuperados) Recuperados.Add(Path.GetFileName(ruta));
                    Registro.Escribir($"{Path.GetFileName(ruta)} estaba dañado: se recuperó la copia .bak");
                    try { File.Copy(candidato, ruta, true); } catch { }
                }
                return r;
            }
            catch (Exception ex) { Registro.Escribir($"No se pudo leer {Path.GetFileName(candidato)}: {ex.Message}"); }
        }
        return null;
    }
}
