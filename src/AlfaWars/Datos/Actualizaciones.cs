using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace AlfaWars.Datos;

/// <summary>Una versión publicada en GitHub: su número, su instalador y sus notas.</summary>
public sealed record NuevaVersion(Version Version, string Etiqueta, string Url, long Tamano, string Notas, string Sha256 = "");

/// <summary>
/// 3.2: ¿hay una versión nueva? Se mira la última publicada en GitHub (la de toxic3000/alfa-wars) y, si quieres, se descarga su
/// instalador y se instala encima sin preguntar nada más: conserva tus datos y tus opciones, y vuelve a abrir Alfa Wars. Antes había
/// que desinstalar a mano, ir a GitHub y descargarlo. Solo se acepta un instalador de las descargas de ese mismo repositorio.
/// </summary>
public static class Actualizaciones
{
    public const string Repositorio = "toxic3000/alfa-wars";
    private const string UrlApi = "https://api.github.com/repos/" + Repositorio + "/releases/latest";
    internal const string Descargas = "https://github.com/" + Repositorio + "/releases/download/";
    public const string Pagina = "https://github.com/" + Repositorio + "/releases/latest";

    public static Version Actual => typeof(App).Assembly.GetName().Version is { } v ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : new Version(0, 0, 0);

    /// <summary>
    /// Lee la respuesta de GitHub: la versión nueva si es mayor que <paramref name="actual"/> y trae el instalador. Las versiones de
    /// prueba (prerelease) y los borradores no cuentan.
    /// </summary>
    internal static NuevaVersion? Interpretar(string json, Version actual)
    {
        using var d = JsonDocument.Parse(json);
        var r = d.RootElement;
        if (r.TryGetProperty("draft", out var b) && b.ValueKind == JsonValueKind.True) return null;
        if (r.TryGetProperty("prerelease", out var p) && p.ValueKind == JsonValueKind.True) return null;
        var etiqueta = r.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
        if (!Version.TryParse(etiqueta.TrimStart('v', 'V'), out var v) || v <= actual) return null;
        if (!r.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
        foreach (var a in assets.EnumerateArray())
        {
            if (a.TryGetProperty("name", out var n) && n.GetString() == "Instalar-AlfaWars.exe"
                && a.TryGetProperty("browser_download_url", out var u) && u.GetString() is { } url && EsDescargaNuestra(url)
                && a.TryGetProperty("size", out var s) && s.TryGetInt64(out var tam) && tam > 1_000_000)
            {
                // GitHub da la huella sha256 de cada archivo («digest»): si viene, lo descargado tiene que coincidir byte a byte
                var huella = a.TryGetProperty("digest", out var dg) && dg.GetString() is { } dgs && dgs.StartsWith("sha256:") ? dgs[7..].ToLowerInvariant() : "";
                return new NuevaVersion(v, etiqueta, url, tam, r.TryGetProperty("body", out var bo) ? bo.GetString() ?? "" : "", huella);
            }
        }
        return null;
    }

    /// <summary>Solo las descargas de las versiones de nuestro repositorio, por HTTPS.</summary>
    internal static bool EsDescargaNuestra(string url) =>
        url.StartsWith(Descargas, StringComparison.Ordinal) && !url.Contains("..") && url.EndsWith("/Instalar-AlfaWars.exe", StringComparison.Ordinal);

    /// <summary>¿Toca mirar? Si lo tienes activado, como mucho cada 6 horas.</summary>
    internal static bool TocaBuscar(bool activado, DateTime ultima, DateTime ahora) => activado && (ahora - ultima > TimeSpan.FromHours(6) || ultima > ahora);

    private static HttpClient Cliente(TimeSpan espera)
    {
        var h = new HttpClient { Timeout = espera };
        h.DefaultRequestHeaders.UserAgent.ParseAdd($"AlfaWars/{App.VersionCorta} (herramienta de fans para GW2; github.com/{Repositorio})");
        return h;
    }

    /// <summary>La versión nueva, o null si no hay (o no se pudo mirar: sin conexión, GitHub no responde…).</summary>
    public static async Task<NuevaVersion?> Buscar()
    {
        try
        {
            using var h = Cliente(TimeSpan.FromSeconds(15));
            h.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return Interpretar(await h.GetStringAsync(UrlApi), Actual);
        }
        catch (Exception ex) { Anotar("No se pudo mirar si hay versión nueva: " + ex.Message); return null; }
    }

    private static void Anotar(string t) => global::AlfaWars.Api.Registro.Escribir(t);

    /// <summary>
    /// Descarga el instalador a la carpeta temporal y comprueba que es entero (el tamaño y la huella sha256 que dice GitHub) y un programa de Windows.
    /// </summary>
    public static async Task<string> Descargar(NuevaVersion v, IProgress<double> avance, CancellationToken cancelar = default)
    {
        if (!EsDescargaNuestra(v.Url)) throw new InvalidOperationException("la descarga no es de Alfa Wars");
        var carpeta = Path.Combine(Path.GetTempPath(), "AlfaWars-actualizar");
        Directory.CreateDirectory(carpeta);
        var destino = Path.Combine(carpeta, "Instalar-AlfaWars.exe");
        var parcial = destino + ".descargando";
        using (var h = Cliente(TimeSpan.FromMinutes(10)))
        using (var r = await h.GetAsync(v.Url, HttpCompletionOption.ResponseHeadersRead, cancelar))
        {
            r.EnsureSuccessStatusCode();
            await using var origen = await r.Content.ReadAsStreamAsync(cancelar);
            await using (var f = File.Create(parcial))
            {
                var buf = new byte[81920];
                long total = 0; int n;
                while ((n = await origen.ReadAsync(buf, cancelar)) > 0)
                {
                    await f.WriteAsync(buf.AsMemory(0, n), cancelar);
                    total += n;
                    avance.Report(Math.Min(1, total / (double)v.Tamano));
                }
            }
        }
        var info = new FileInfo(parcial);
        if (info.Length != v.Tamano) { File.Delete(parcial); throw new IOException($"la descarga se cortó ({info.Length / 1_048_576} de {v.Tamano / 1_048_576} MB)"); }
        using (var f = File.OpenRead(parcial)) { if (f.ReadByte() != 'M' || f.ReadByte() != 'Z') { f.Close(); File.Delete(parcial); throw new IOException("lo descargado no es un instalador"); } }
        if (v.Sha256.Length > 0)
        {
            string hecha;
            using (var f = File.OpenRead(parcial)) hecha = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(f, cancelar)).ToLowerInvariant();
            if (hecha != v.Sha256) { File.Delete(parcial); throw new IOException("lo descargado no coincide con la huella de GitHub"); }
        }
        File.Move(parcial, destino, true);
        return destino;
    }

    /// <summary>
    /// Instala encima, sin ventanas: el instalador pide a esta Alfa Wars que se cierre (así guarda lo pendiente), instala con tus
    /// opciones de siempre y la vuelve a abrir.
    /// </summary>
    public static Process Instalar(string instalador) =>
        Process.Start(new ProcessStartInfo(instalador, "/silencioso /abrir") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(instalador)! })
        ?? throw new InvalidOperationException("no se pudo abrir el instalador");
}
