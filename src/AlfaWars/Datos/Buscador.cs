using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Datos;

/// <summary>Un resultado: el objeto y, si se encontró por su nombre en inglés, ese nombre.</summary>
public sealed record Hallazgo(Objeto Objeto, string? Ingles, int Puntos);

/// <summary>
/// Buscador de la enciclopedia. Entiende:
/// palabras en cualquier orden («espada amanecer»), sin tildes ni mayúsculas, nombres en inglés («Glob of Ectoplasm»),
/// códigos de chat del juego («[&amp;AgH1WQAA]»), números de objeto («19721») y erratas («amaneser» → «amanecer»).
/// El índice solo existe mientras la ventana está abierta: el panel del juego no lo carga.
/// </summary>
public sealed class Buscador
{
    private readonly Catalogo _cat;
    private readonly Objeto[] _objetos;
    private readonly string[] _es;
    private readonly string?[] _en;
    private readonly IReadOnlyDictionary<int, string>? _ingles;
    private HashSet<string>? _vocabulario;
    private string[] _vocabularioOrdenado = Array.Empty<string>();
    private Dictionary<int, string[]> _porLargo = new();

    public Buscador(Catalogo cat, IReadOnlyDictionary<int, string>? ingles = null)
    {
        _cat = cat;
        _ingles = ingles;
        _objetos = cat.Objetos.Where(o => o.Nombre.Length > 0).ToArray();
        _es = new string[_objetos.Length];
        _en = new string?[_objetos.Length];
        for (int i = 0; i < _objetos.Length; i++)
        {
            _es[i] = Normalizar(_objetos[i].Nombre);
            if (ingles?.GetValueOrDefault(_objetos[i].Id) is { Length: > 0 } en)
            {
                var n = Normalizar(en);
                _en[i] = n == _es[i] ? null : n;    // si es igual que en español no hace falta guardarlo dos veces
            }
        }
        // El vocabulario para corregir erratas se prepara aquí (el buscador se crea en segundo plano). Antes se montaba con la
        // primera errata, en el hilo de la ventana, y cada palabra desconocida recorría todo el vocabulario (~50.000 palabras)
        _vocabulario = _es.Concat(_en.Where(e => e is not null)!).SelectMany(s => s!.Split(' ')).Where(w => w.Length >= 3).ToHashSet();
        _vocabularioOrdenado = _vocabulario.Order(StringComparer.Ordinal).ToArray();
        _porLargo = _vocabulario.GroupBy(w => w.Length).ToDictionary(g => g.Key, g => g.ToArray());
    }

    /// <summary>¿Alguna palabra del vocabulario empieza así? (búsqueda binaria en la lista ordenada)</summary>
    private bool HayPrefijo(string w)
    {
        int i = Array.BinarySearch(_vocabularioOrdenado, w, StringComparer.Ordinal);
        if (i >= 0) return true;
        i = ~i;
        return i < _vocabularioOrdenado.Length && _vocabularioOrdenado[i].StartsWith(w, StringComparison.Ordinal);
    }

    public bool ConIngles => _ingles is { Count: > 0 };

    /// <summary>Nombre en inglés de un objeto (si ya se descargaron).</summary>
    public string? Ingles(int id) => _ingles?.GetValueOrDefault(id);

    /// <summary>Minúsculas, sin tildes y con los signos convertidos en espacios: «Amanecer, volumen 1» → «amanecer volumen 1».</summary>
    public static string Normalizar(string s)
    {
        var d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        bool espacio = true;
        foreach (var ch in d)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.NonSpacingMark) continue;
            // El apóstrofo no separa palabras: «Zojja's» → «zojjas» (antes «zojja s», y «zojjas» no encontraba nada)
            if (ch is '\'' or '’' or '´') continue;
            if (char.IsLetterOrDigit(ch)) { sb.Append(char.ToLowerInvariant(ch)); espacio = false; }
            else if (!espacio) { sb.Append(' '); espacio = true; }
        }
        if (sb.Length > 0 && sb[^1] == ' ') sb.Length--;
        return sb.ToString();
    }

    private static readonly HashSet<string> Enlace = new() { "de", "del", "la", "el", "los", "las", "y", "a", "of", "the", "an", "and" };

    /// <summary>Id del objeto de un código de chat del juego ([&amp;Ag…]): 0x02, cantidad, id en 3 bytes.</summary>
    public static int? IdDeChat(string texto)
    {
        var t = texto.Trim();
        if (!t.StartsWith("[&") || !t.EndsWith(']')) return null;
        try
        {
            var b = Convert.FromBase64String(t[2..^1]);
            return b.Length >= 5 && b[0] == 0x02 ? b[2] | b[3] << 8 | b[4] << 16 : null;
        }
        catch (FormatException) { return null; }
    }

    /// <summary>Busca. Devuelve los resultados ordenados y, si no había nada, la búsqueda corregida que se usó.</summary>
    /// <param name="preferido">1.5: a igualdad de coincidencia, esto va antes (favoritos, lo que sigues, lo que tienes).</param>
    public (List<Hallazgo> resultados, string? corregida) Buscar(string texto, Func<Objeto, bool>? filtro = null, int maximo = 400, Func<Objeto, bool>? preferido = null)
    {
        filtro ??= _ => true;
        texto = texto.Trim();
        if (texto.Length == 0) return (new(), null);

        // Código de chat o número de objeto: el objeto exacto primero
        var r = new List<Hallazgo>();
        // 0.9.13: de un texto pegado con un enlace dentro, el enlace
        if (System.Text.RegularExpressions.Regex.Match(texto, @"\[&[A-Za-z0-9+/=]+\]") is { Success: true } enlace) texto = enlace.Value;
        int? id = IdDeChat(texto) ?? (int.TryParse(texto, System.Globalization.NumberStyles.None, null, out var n) && n > 0 ? n : null);   // sin signo: «+5» no
        if (id is int x && _cat.Buscar(x) is { } exacto && filtro(exacto)) r.Add(new Hallazgo(exacto, _ingles?.GetValueOrDefault(x), -1));
        // 0.9.13: cualquier enlace de chat acaba aquí: uno de receta, aspecto o punto de ruta no se busca como si fuera un nombre (salían erratas sin sentido)
        if (texto.StartsWith("[&") && texto.EndsWith(']')) return (r, null);

        var q = Normalizar(texto);
        // Un párrafo pegado no congela la ventana: se busca con las primeras 8 palabras
        var partes = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length > 8) q = string.Join(' ', partes.Take(8));
        // «moneda de mística» o «glob of ecto»: las palabras de enlace no son obligatorias (si queda alguna otra)
        var utiles = q.Split(' ').Where(w => !Enlace.Contains(w)).ToList();
        if (utiles.Count > 0 && utiles.Count < q.Split(' ').Length)
        {
            var sinEnlace = string.Join(' ', utiles);
            var conEnlace = Coincidencias(q, filtro, maximo, preferido).ToList();
            if (conEnlace.Count == 0) q = sinEnlace;
            else
            {
                // 0.9.13: primero lo que lleva también la palabra de enlace, y después el resto (antes, si algo la llevaba, «Moneda mística»
                // desaparecía por no tener «de»: «de» aparece dentro de casi cualquier palabra)
                r.AddRange(conEnlace.Where(h => h.Objeto.Id != id));
                var ya = r.Select(h => h.Objeto.Id).ToHashSet();
                r.AddRange(Coincidencias(sinEnlace, filtro, maximo, preferido).Where(h => !ya.Contains(h.Objeto.Id)));
                return (r.Take(maximo).ToList(), null);
            }
        }
        r.AddRange(Coincidencias(q, filtro, maximo, preferido).Where(h => h.Objeto.Id != id));
        if (r.Count > 0 || q.Length < 4) return (r.Take(maximo).ToList(), null);

        // Nada: probar corrigiendo erratas palabra por palabra
        var corregida = Corregir(q);
        if (corregida is null || corregida == q) return (r, null);
        return (Coincidencias(corregida, filtro, maximo, preferido).ToList(), corregida);
    }

    private IEnumerable<Hallazgo> Coincidencias(string q, Func<Objeto, bool> filtro, int maximo, Func<Objeto, bool>? pref = null)
    {
        var palabras = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (palabras.Length == 0) yield break;
        var lista = new List<Hallazgo>();
        for (int i = 0; i < _objetos.Length; i++)
        {
            int p = Puntuar(_es[i], q, palabras);
            string? en = null;
            if (_en[i] is { } ingles)
            {
                int pe = Puntuar(ingles, q, palabras);
                if (pe >= 0 && (p < 0 || pe < p)) { p = pe + 1; en = _ingles![_objetos[i].Id]; }   // en inglés, un pelín detrás
            }
            if (p >= 0 && filtro(_objetos[i])) lista.Add(new Hallazgo(_objetos[i], en, p));
        }
        foreach (var h in lista.OrderBy(h => h.Puntos).ThenByDescending(h => pref?.Invoke(h.Objeto) == true).ThenByDescending(h => Rango(h.Objeto.Rareza)).ThenBy(h => h.Objeto.Nombre.Length).ThenBy(h => h.Objeto.Id).Take(maximo))
            yield return h;
    }

    /// <summary>
    /// Puntos (menos es mejor, −1 si no coincide): 0 nombre exacto · 2 empieza igual · 3 todas las palabras como palabras enteras
    /// · 4 todas al principio de una palabra · 6 todas dentro del nombre (en cualquier orden).
    /// El 3 hace que «infusion +1» dé antes la «Infusión de +1…» que la «… de natación +12».
    /// </summary>
    internal static int Puntuar(string nombre, string q, string[] palabras)
    {
        if (nombre == q) return 0;
        if (nombre.StartsWith(q, StringComparison.Ordinal)) return 2;
        bool inicios = true, enteras = true;
        foreach (var w in palabras)
        {
            int i = nombre.IndexOf(w, StringComparison.Ordinal);
            if (i < 0) return -1;
            if (!(i == 0 || nombre[i - 1] == ' ') && !EmpiezaPalabra(nombre, w)) inicios = false;
            if (!PalabraEntera(nombre, w)) enteras = false;
        }
        return inicios ? (enteras ? 3 : 4) : 6;
    }

    /// <summary>Si «w» aparece como palabra completa (con espacio o el borde a los dos lados).</summary>
    internal static bool PalabraEntera(string nombre, string w)
    {
        for (int i = nombre.IndexOf(w, StringComparison.Ordinal); i >= 0; i = nombre.IndexOf(w, i + 1, StringComparison.Ordinal))
        {
            int fin = i + w.Length;
            if ((i == 0 || nombre[i - 1] == ' ') && (fin == nombre.Length || nombre[fin] == ' ')) return true;
        }
        return false;
    }

    private static bool EmpiezaPalabra(string nombre, string w) =>
        nombre.StartsWith(w, StringComparison.Ordinal) || nombre.Contains(" " + w, StringComparison.Ordinal);

    private static int Rango(string rareza) => rareza switch
    {
        "Legendary" => 7, "Ascended" => 6, "Exotic" => 5, "Rare" => 4, "Masterwork" => 3, "Fine" => 2, "Basic" => 1, _ => 0,
    };

    /// <summary>Corrige cada palabra de 4+ letras que no exista por la más parecida (1 cambio; 2 si es larga).</summary>
    internal string? Corregir(string q)
    {
        var vocabulario = _vocabulario!;
        bool cambio = false;
        var r = q.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w =>
        {
            if (w.Length < 4 || vocabulario.Contains(w) || HayPrefijo(w)) return w;
            int max = w.Length >= 8 ? 2 : 1;
            var mejor = Enumerable.Range(w.Length - max, 2 * max + 1).SelectMany(n => _porLargo.GetValueOrDefault(n) ?? Array.Empty<string>())
                .Select(v => (v, d: Distancia(w, v, max))).Where(x => x.d <= max)
                .OrderBy(x => x.d).ThenBy(x => x.v.Length == w.Length ? 0 : 1).ThenBy(x => x.v, StringComparer.Ordinal).FirstOrDefault();
            if (mejor.v is null) return w;
            cambio = true;
            return mejor.v;
        }).ToList();
        return cambio ? string.Join(' ', r) : null;
    }

    /// <summary>Distancia de edición (Levenshtein) con corte: si pasa de «max» devuelve max+1.</summary>
    internal static int Distancia(string a, string b, int max)
    {
        var prev = new int[b.Length + 1];
        var cur = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) prev[j] = j;
        for (int i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            int minFila = cur[0];
            for (int j = 1; j <= b.Length; j++)
            {
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                minFila = Math.Min(minFila, cur[j]);
            }
            if (minFila > max) return max + 1;
            (prev, cur) = (cur, prev);
        }
        return prev[b.Length];
    }
}

/// <summary>
/// Nombres en inglés de todos los objetos, para poder buscar como en la wiki, Reddit o los vídeos («Glob of Ectoplasm», «Dawn»).
/// Se descargan una vez en segundo plano y se renuevan con la enciclopedia (cada semana). Solo se cargan en memoria al buscar.
/// </summary>
public static class NombresIngles
{
    private static string Ruta => Path.Combine(Rutas.Datos, "nombres-en.json.gz");
    private static bool _descargando;

    public static bool Hay => File.Exists(Ruta);
    public static DateTime Fecha => File.Exists(Ruta) ? File.GetLastWriteTime(Ruta) : DateTime.MinValue;

    public static Dictionary<int, string>? Cargar()
    {
        try
        {
            if (!File.Exists(Ruta)) return null;
            using var f = File.OpenRead(Ruta);
            using var gz = new GZipStream(f, CompressionMode.Decompress);
            return JsonSerializer.Deserialize<Dictionary<int, string>>(gz);
        }
        catch (Exception ex) { Registro.Escribir("nombres-en: " + ex.Message); return null; }
    }

    /// <summary>Si se están descargando ahora (para no decir «se están descargando» cuando no).</summary>
    public static bool Descargando => _descargando;

    /// <summary>Descarga si no hay o si son más viejos que la enciclopedia. Devuelve true si descargó.</summary>
    public static async Task<bool> ActualizarSiHaceFalta(DateTime fechaEnciclopedia)
    {
        if (_descargando || (Hay && Fecha >= fechaEnciclopedia.AddDays(-1))) return false;
        _descargando = true;
        try
        {
            var nombres = await Catalogo.NombresEn();
            var tmp = Ruta + ".tmp";
            await using (var f = File.Create(tmp))
            await using (var gz = new GZipStream(f, CompressionLevel.Optimal))
                await JsonSerializer.SerializeAsync(gz, nombres);
            File.Move(tmp, Ruta, true);
            return true;
        }
        catch (Exception ex) { Registro.Escribir("Descargar nombres en inglés: " + ex.Message); return false; }
        finally { _descargando = false; }
    }
}
