using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Datos;

/// <summary>Qué archivos de datos hay y su huella. «fecha» dice cuál es más nuevo: el de esta versión o el de GitHub.</summary>
public sealed record IndiceDatos(int Formato, string Fecha, Dictionary<string, string> Archivos);

/// <summary>
/// 3.8: los datos incluidos (vendedores por zona, farmeo, misiones, puntos de los mapas…) se corrigen sin esperar a otra versión. Una
/// vez al día se mira el índice del repositorio de Alfa Wars en GitHub; si es más nuevo, se baja solo lo que cambió, se comprueba (huella,
/// que se lea y que no venga a medias) y se usa al volver a abrir. Si algo falla, los incluidos. Solo datos: nunca programa.
/// </summary>
public static class DatosNuevos
{
    public const int Formato = 1;
    internal const string Base = "https://raw.githubusercontent.com/" + Actualizaciones.Repositorio + "/main/src/AlfaWars/contenido/";
    internal const string NombreIndice = "datos-indice.json";
    private const int Tope = 10_000_000;
    /// <summary>Los que se pueden corregir así. Lo que no esté aquí no se descarga aunque lo diga el índice.</summary>
    internal static readonly string[] Permitidos =
    {
        "eventos-es.json", "eventos-sitios.json", "exploradores.json", "farmeo.json", "fractales.json", "mapas-puntos.json", "misiones.json", "tiendas-monedas.json", "vendedores-sitios.json",
    };

    private static string Carpeta => Path.Combine(Rutas.Datos, "datos-nuevos");
    private static readonly object Cerrojo = new();
    private static (string carpeta, IndiceDatos? indice, Dictionary<string, string?> rutas)? _leido;

    internal static IndiceDatos? Leer(string json)
    {
        try
        {
            var i = JsonSerializer.Deserialize<IndiceDatos>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return i is { Formato: Formato, Archivos: not null } && DateTime.TryParseExact(i.Fecha, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out _) ? i : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>La huella sin los «\r»: git puede cambiar los finales de línea.</summary>
    internal static string Huella(byte[] b) => Convert.ToHexString(SHA256.HashData(b.Where(x => x != (byte)'\r').ToArray())).ToLowerInvariant();

    private static IndiceDatos? Incluido()
    {
        var f = Path.Combine(Rutas.GuiasIncluidas, NombreIndice);
        return File.Exists(f) ? Leer(File.ReadAllText(f)) : null;
    }

    /// <summary>La fecha de los datos que se usan, para enseñarla («2026-12-12»), y si son los descargados.</summary>
    public static (string fecha, bool descargados) EnUso()
    {
        lock (Cerrojo) return Vigente() is { } d ? (d.Fecha, true) : (Incluido()?.Fecha ?? "", false);
    }

    /// <summary>El índice descargado, si está completo y es más nuevo que el de esta versión.</summary>
    private static IndiceDatos? Vigente()
    {
        if (_leido is not { } l || l.carpeta != Carpeta)
        {
            IndiceDatos? i = null;
            try
            {
                var f = Path.Combine(Carpeta, NombreIndice);
                if (Estado.Ajustes.DatosAlDia && File.Exists(f) && Leer(File.ReadAllText(f)) is { } d && string.CompareOrdinal(d.Fecha, Incluido()?.Fecha ?? "") > 0) i = d;
            }
            catch (Exception ex) { Registro.Escribir("Datos nuevos: " + ex.Message); }
            _leido = l = (Carpeta, i, new());
        }
        return l.indice;
    }

    /// <summary>El archivo descargado que hay que usar, o null para el incluido. Se comprueba la huella antes de usarlo.</summary>
    internal static string? Ruta(string nombre)
    {
        lock (Cerrojo)
        {
            if (Vigente() is not { } i || !Permitidos.Contains(nombre) || !i.Archivos.TryGetValue(nombre, out var huella)) return null;
            var rutas = _leido!.Value.rutas;
            if (rutas.TryGetValue(nombre, out var ya)) return ya;
            var f = Path.Combine(Carpeta, nombre);
            try { return rutas[nombre] = File.Exists(f) && Huella(File.ReadAllBytes(f)) == huella ? f : null; }
            catch (Exception ex) { Registro.Escribir($"Datos nuevos ({nombre}): {ex.Message}"); return rutas[nombre] = null; }
        }
    }

    internal static void Olvidar() { lock (Cerrojo) _leido = null; }

    /// <summary>¿Vale lo descargado? La huella, que sea JSON del mismo tipo y que no traiga menos de la mitad que el incluido.</summary>
    internal static string? Fallo(byte[] nuevo, string huella, byte[]? incluido)
    {
        if (nuevo.Length > Tope) return "es demasiado grande";
        if (Huella(nuevo) != huella) return "no coincide con su huella";
        try
        {
            using var n = JsonDocument.Parse(SinBom(nuevo));
            if (incluido is null) return null;
            using var v = JsonDocument.Parse(SinBom(incluido));
            if (n.RootElement.ValueKind != v.RootElement.ValueKind) return "tiene otra forma";
            return Cuantos(n.RootElement) * 2 < Cuantos(v.RootElement) ? "viene a medias" : null;
        }
        catch (JsonException) { return "no se puede leer"; }
        static ReadOnlyMemory<byte> SinBom(byte[] b) => b.Length > 2 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF ? b.AsMemory(3) : b;
        // Los elementos de los dos primeros niveles: {"rutas":{…},"materiales":{…}} cuenta lo de dentro
        static int Cuantos(JsonElement e) => Hijos(e).Sum(h => 1 + Hijos(h).Count());
        static IEnumerable<JsonElement> Hijos(JsonElement e) => e.ValueKind switch
        {
            JsonValueKind.Array => e.EnumerateArray(), JsonValueKind.Object => e.EnumerateObject().Select(p => p.Value), _ => Enumerable.Empty<JsonElement>(),
        };
    }

    internal static bool Toca(bool activado, DateTime ultima, DateTime ahora) => activado && (ahora - ultima > TimeSpan.FromHours(24) || ultima > ahora);

    /// <summary>Mira si hay datos nuevos y los descarga. Devuelve cuántos archivos cambiaron (0: al día; null: no se pudo).</summary>
    public static async Task<int?> Buscar(HttpMessageHandler? prueba = null)
    {
        try
        {
            using var h = prueba is null ? new HttpClient() : new HttpClient(prueba);
            h.Timeout = TimeSpan.FromSeconds(60); h.MaxResponseContentBufferSize = Tope;
            h.DefaultRequestHeaders.UserAgent.ParseAdd($"AlfaWars/{App.VersionCorta}");
            if (Leer(await h.GetStringAsync(Base + NombreIndice)) is not { } remoto) { Registro.Escribir("Datos nuevos: el índice no sirve para esta versión"); return null; }
            var incluido = Incluido();
            IndiceDatos? tengo; lock (Cerrojo) tengo = Vigente();
            if (string.CompareOrdinal(remoto.Fecha, tengo?.Fecha ?? incluido?.Fecha ?? "") <= 0) return 0;

            var bajados = new Dictionary<string, byte[]>(); var archivos = new Dictionary<string, string>();
            foreach (var (n, huella) in remoto.Archivos.Where(a => Permitidos.Contains(a.Key)))
            {
                if (incluido?.Archivos.GetValueOrDefault(n) == huella) continue;   // igual que el incluido
                archivos[n] = huella;
                if (tengo?.Archivos.GetValueOrDefault(n) == huella && Ruta(n) is not null) continue;   // ya está
                var b = await h.GetByteArrayAsync(Base + n);
                var viejo = Path.Combine(Rutas.GuiasIncluidas, n);
                if (Fallo(b, huella, File.Exists(viejo) ? File.ReadAllBytes(viejo) : null) is { } porque) { Registro.Escribir($"Datos nuevos: {n} {porque}; se usan los de antes"); return null; }
                bajados[n] = b;
            }
            // Primero los archivos y, al final, el índice: si se corta a medias, la huella no cuadra y se usan los incluidos
            Directory.CreateDirectory(Carpeta);
            foreach (var (n, b) in bajados) { var t = Path.Combine(Carpeta, n + ".tmp"); File.WriteAllBytes(t, b); File.Move(t, Path.Combine(Carpeta, n), true); }
            ArchivoSeguro.Escribir(Path.Combine(Carpeta, NombreIndice), JsonSerializer.Serialize(new IndiceDatos(Formato, remoto.Fecha, archivos)));
            return bajados.Count;
        }
        catch (Exception ex) { Registro.Escribir("Datos nuevos: " + ex.Message); return null; }
    }
}

/// <summary>3.8: ¿se actualizó GW2 desde la última vez? La versión la dice el propio juego.</summary>
public static class Parche
{
    /// <summary>Apunta la versión; true si es otra que la de la última vez (la primera no cuenta).</summary>
    public static bool Mira(Progreso a, uint build, DateTime ahora)
    {
        if (build == 0 || build == a.BuildJuego) return false;
        bool cambio = a.BuildJuego != 0;
        a.BuildJuego = build;
        if (cambio) a.ParcheVisto = ahora;
        a.Guardar();
        return cambio;
    }

    /// <summary>Qué puede estar viejo tras el parche, o null si no hubo (o los datos son de después).</summary>
    public static string? QueRevisar(Progreso a, string fechaDatos) =>
        a.ParcheVisto is not { } p || string.CompareOrdinal(fechaDatos, p.ToString("yyyy-MM-dd")) >= 0 ? null
            : $"Alfa Wars usa datos del {fechaDatos}. Pueden estar viejos: los vendedores por zona, lo que da cada ruta de farmeo, las misiones y mapas nuevos, y la escala del mapa. Tu cuenta, los precios y los puntos que ya tienes se leen del juego y siguen bien.";
}
