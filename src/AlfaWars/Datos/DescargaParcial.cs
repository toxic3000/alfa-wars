using System.IO;
using System.Security.Cryptography;
using System.Text;
using AlfaWars.Guias;

namespace AlfaWars.Datos;

/// <summary>
/// 0.9.7: las páginas de la enciclopedia ya descargadas se guardan mientras dura la descarga. Si se corta (conexión, cerrar Alfa Wars),
/// el siguiente intento solo pide las que faltan, en vez de empezar de cero (unos 3 minutos). Al terminar bien se borran.
/// Valen 24 horas: más viejas, la API puede haber cambiado y no se mezclan.
/// </summary>
public static class DescargaParcial
{
    public static readonly TimeSpan Validez = TimeSpan.FromHours(24);

    /// <summary>La carpeta (cambiable en las pruebas).</summary>
    public static string Carpeta { get; set; } = Path.Combine(Rutas.Datos, "descarga-parcial");

    private static string Prefijo(string ruta) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ruta)))[..16];

    private static string Archivo(string ruta, int pagina) => Path.Combine(Carpeta, $"{Prefijo(ruta)}-{pagina}.json");

    /// <summary>La página guardada (texto y total de páginas), o null si no está o es vieja.</summary>
    public static (string texto, string paginas)? Leer(string ruta, int pagina, DateTime? ahora = null)
    {
        try
        {
            var f = Archivo(ruta, pagina);
            if (!File.Exists(f) || (ahora ?? DateTime.Now) - File.GetLastWriteTime(f) > Validez) return null;
            var todo = File.ReadAllText(f);
            int salto = todo.IndexOf('\n');
            return salto > 0 ? (todo[(salto + 1)..], todo[..salto]) : null;
        }
        catch { return null; }
    }

    public static void Guardar(string ruta, int pagina, string paginas, string texto)
    {
        try
        {
            Directory.CreateDirectory(Carpeta);
            var f = Archivo(ruta, pagina);
            File.WriteAllText(f + ".tmp", paginas + "\n" + texto);
            File.Move(f + ".tmp", f, true);
        }
        catch (Exception ex) { Api.Registro.Escribir("Descarga parcial: " + ex.Message); }   // sin guardar: solo se pierde poder retomarla
    }

    /// <summary>Cuántas páginas de esa ruta hay guardadas y valen.</summary>
    public static int Guardadas(string ruta, DateTime? ahora = null)
    {
        try
        {
            if (!Directory.Exists(Carpeta)) return 0;
            var limite = (ahora ?? DateTime.Now) - Validez;
            return Directory.GetFiles(Carpeta, Prefijo(ruta) + "-*.json").Count(f => File.GetLastWriteTime(f) >= limite);
        }
        catch { return 0; }
    }

    /// <summary>Borra lo guardado de esa ruta (o todo, sin ruta) al terminar bien.</summary>
    public static void Borrar(string? ruta = null)
    {
        try
        {
            if (!Directory.Exists(Carpeta)) return;
            foreach (var f in Directory.GetFiles(Carpeta, ruta is null ? "*" : Prefijo(ruta) + "-*")) File.Delete(f);
            if (ruta is null || !Directory.EnumerateFileSystemEntries(Carpeta).Any()) Directory.Delete(Carpeta, true);
        }
        catch (Exception ex) { Api.Registro.Escribir("Descarga parcial, limpiar: " + ex.Message); }
    }
}
