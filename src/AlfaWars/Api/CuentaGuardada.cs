using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AlfaWars.Datos;
using AlfaWars.Guias;

namespace AlfaWars.Api;

/// <summary>
/// La última lectura buena de tu cuenta, guardada en tu PC. Sirve para que al abrir Alfa Wars veas tu oro, objetivos
/// e inventario al instante (sin esperar 3–10 s al servidor de GW2) y para seguir funcionando si la API no responde.
/// Lo «de hoy» (jefes, cofres de meta, Bóveda diaria…) caduca en el reinicio diario y lo semanal en el semanal,
/// para no marcar nunca como hecho algo que ya no lo está.
/// </summary>
public static class CuentaGuardada
{
    // 2 desde la 0.9.0: la de antes no separaba lo ligado al usarlo (salía como vendible hasta la primera lectura) y en versiones
    // muy viejas no traía los permisos de la clave. Es solo una copia: se vuelve a leer de la API
    private const int Version = 2;
    /// <summary>El formato de cuenta.json de esta versión (para el informe de salud).</summary>
    public const int Formato = Version;
    private static string Ruta => Path.Combine(Rutas.Datos, "cuenta.json");
    private static DateTime _ultimaEscritura = DateTime.MinValue;
    private static bool _avisadoSinGuardar;

    private static readonly JsonSerializerOptions Opciones = new() { IncludeFields = true };   // las tuplas guardan sus valores como campos

    private sealed class Archivo
    {
        public int Version { get; set; }
        public string Clave { get; set; } = "";       // huella de la clave de API (no se puede volver atrás a la clave)
        public DatosCuenta? Datos { get; set; }
    }

    /// <summary>Huella de la clave: SHA-256 recortado. Sirve para no mezclar cuentas si cambias de clave; no revela la clave.</summary>
    internal static string Huella(string clave) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(clave)))[..16];

    internal static string Serializar(DatosCuenta c, string clave) =>
        JsonSerializer.Serialize(new Archivo { Version = Version, Clave = Huella(clave), Datos = c with { Errores = new() } }, Opciones);

    internal static DatosCuenta? Deserializar(string texto, string clave, DateTime ahoraUtc)
    {
        var a = JsonSerializer.Deserialize<Archivo>(texto, Opciones);
        if (a?.Datos is null || a.Version != Version || a.Clave != Huella(clave)) return null;
        return Caducar(a.Datos, ahoraUtc) with { Guardada = true };
    }

    /// <summary>Guarda la lectura (solo si salió entera, y como mucho cada 5 minutos para no escribir de más).</summary>
    public static void Guardar(DatosCuenta c, string clave, bool forzar = false)
    {
        // Con partes que fallaron solo se guarda si se completaron con la lectura anterior: antes, una parte que fallaba siempre
        // (un servicio de la API apagado semanas) impedía guardar nunca y, sin conexión, salían datos de hacía semanas
        if ((c.Errores.Count > 0 && !c.Completada) || c.Guardada)
        {
            // 3.2: se dice por qué (una vez por sesión): durante días no se guardó y nada lo decía
            if (!c.Guardada && !_avisadoSinGuardar) { _avisadoSinGuardar = true; Registro.Escribir("cuenta.json no se guarda: la lectura salió a medias (" + string.Join("; ", c.Errores.Take(3)) + ")"); }
            return;
        }
        if (!forzar && DateTime.UtcNow - _ultimaEscritura < TimeSpan.FromMinutes(5)) return;
        _ultimaEscritura = DateTime.UtcNow;
        try { ArchivoSeguro.Escribir(Ruta, Serializar(c, clave)); }
        catch (Exception ex) { Registro.Escribir("No se pudo guardar cuenta.json: " + ex.Message); }
    }

    public static DatosCuenta? Cargar(string clave)
    {
        try { return File.Exists(Ruta) ? ArchivoSeguro.Leer(Ruta, t => Deserializar(t, clave, DateTime.UtcNow)) : null; }
        catch (Exception ex) { Registro.Escribir("No se pudo leer cuenta.json: " + ex.Message); return null; }
    }

    /// <summary>Al borrar la clave se borran también los datos guardados de esa cuenta.</summary>
    public static void Borrar()
    {
        foreach (var f in new[] { Ruta, Ruta + ".bak" }) try { File.Delete(f); } catch { }
        // Y las copias de personajes de la API (una por clave)
        try { foreach (var f in Directory.GetFiles(Guias.Rutas.Datos, "personajes-api-*.json")) File.Delete(f); } catch { }
        BorrarCopias();
    }

    /// <summary>
    /// Las copias sin conexión de personajes y colección son de una cuenta: al borrar o cambiar la clave se borran
    /// (antes seguían ahí, con el equipo y la build de tus personajes en claro, y se enseñaban con la clave nueva si la API fallaba).
    /// </summary>
    public static void BorrarCopias()
    {
        foreach (var n in new[] { "personajes.json", "coleccion.json", "coleccion.json.bak" })
            try { File.Delete(Path.Combine(Guias.Rutas.Datos, n)); } catch { }
        // Y la copia completa de personajes (inventarios, equipo) de la clave anterior: antes solo se borraba al quitar la clave
        try { foreach (var f in Directory.GetFiles(Guias.Rutas.Datos, "personajes-api-*.json")) File.Delete(f); } catch { }
        Personajes.Fichas.Olvidar();
        Desbloqueos.Olvidar();
    }

    /// <summary>Último reinicio diario (00:00 UTC) y semanal (lunes 07:30 UTC) antes de «ahora».</summary>
    internal static (DateTime diario, DateTime semanal) UltimosReinicios(DateTime ahoraUtc)
    {
        var diario = ahoraUtc.Date;
        int dias = ((int)ahoraUtc.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var semanal = ahoraUtc.Date.AddDays(-dias).AddHours(7.5);
        if (semanal > ahoraUtc) semanal = semanal.AddDays(-7);
        return (diario, semanal);
    }

    /// <summary>Quita lo diario o semanal que ya no vale porque hubo un reinicio desde que se leyó.</summary>
    internal static DatosCuenta Caducar(DatosCuenta c, DateTime ahoraUtc)
    {
        var leida = c.Fecha.Kind == DateTimeKind.Utc ? c.Fecha : c.Fecha.ToUniversalTime();
        var (diario, semanal) = UltimosReinicios(ahoraUtc);
        bool diarioVacio = c.JefesHoy.Length == 0 && c.MazmorrasHoy.Length == 0 && c.CofresMapaHoy.Length == 0 && c.ArtesaniaHoy.Length == 0 && c.BovedaDiaria is null;
        bool semanalVacio = c.IncursionesSemana.Length == 0 && c.BovedaSemanal is null;
        if (leida < diario && !diarioVacio)
            c = c with { JefesHoy = Array.Empty<string>(), MazmorrasHoy = Array.Empty<string>(), CofresMapaHoy = Array.Empty<string>(), ArtesaniaHoy = Array.Empty<string>(), BovedaDiaria = null };
        if (leida < semanal && !semanalVacio)
            c = c with { IncursionesSemana = Array.Empty<string>(), BovedaSemanal = null };
        return c;
    }
}
