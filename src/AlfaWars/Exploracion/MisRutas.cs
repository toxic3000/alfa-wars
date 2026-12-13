using System.IO;
using System.Text.Json;
using AlfaWars.Juego;

namespace AlfaWars.Exploracion;

/// <summary>3.9: una parada de una ruta tuya: el mapa y el sitio.</summary>
public sealed record ParadaMia(int Mapa, float X, float Y);

/// <summary>3.9: una ruta tuya, hecha de una partida grabada. Se queda en tu PC.</summary>
public sealed class RutaMia
{
    public string Nombre { get; set; } = "";
    public DateTime Fecha { get; set; }
    public List<ParadaMia> Paradas { get; set; } = new();
    public int Minutos { get; set; }
}

/// <summary>
/// 3.9: tus propias rutas. Grabas una vuelta (de farmeo, por ejemplo) y Alfa Wars la convierte en paradas con flechas, para repetirla.
/// Antes, un farmeo solo te llevaba al punto de partida; el resto lo tenías que saber tú.
/// </summary>
public static class MisRutas
{
    public const int Maximo = 20, MaxParadas = 60;
    /// <summary>Metros entre paradas, como poco (en rutas largas, más, para no pasar de 60 paradas).</summary>
    public const double Separacion = 150;
    private const double Salto = 100;   // más de esto entre dos muestras seguidas es un punto de ruta, no andar

    /// <summary>
    /// Las paradas de una grabación: el sitio de salida, uno cada 150 m de lo andado (más si es muy larga), donde apareces tras viajar
    /// a un punto de ruta y el final. Lo que se graba con el mapa abierto no cuenta.
    /// </summary>
    public static List<ParadaMia> Paradas(IReadOnlyList<Muestra> l, Func<uint, int?>? mapaDe = null)
    {
        mapaDe ??= id => Mapas.Buscar(id)?.Id;
        var buenas = l.Where(m => !m.MapaAbierto && mapaDe(m.M) is not null).ToList();
        if (buenas.Count == 0) return new();
        double total = 0;
        for (int i = 1; i < buenas.Count; i++) if (Paso(buenas[i - 1], buenas[i]) is double d) total += d;
        double cada = Math.Max(Separacion, total / (MaxParadas - 2));
        var r = new List<ParadaMia> { Parada(buenas[0]) };
        double desde = 0;
        for (int i = 1; i < buenas.Count; i++)
        {
            var m = buenas[i];
            if (Paso(buenas[i - 1], m) is not double d) { r.Add(Parada(m)); desde = 0; continue; }   // otro mapa o un viaje: aquí apareces
            desde += d;
            if (desde >= cada) { r.Add(Parada(m)); desde = 0; }
        }
        var fin = Parada(buenas[^1]);
        if (r[^1] != fin && (r[^1].Mapa != fin.Mapa || Viaje.Distancia(r[^1].X, r[^1].Y, fin.X, fin.Y) > 25)) r.Add(fin);
        return r;

        ParadaMia Parada(Muestra m) => new(mapaDe(m.M)!.Value, m.X, m.Y);
    }

    /// <summary>Lo andado entre dos muestras, o null si cambias de mapa o viajas.</summary>
    private static double? Paso(Muestra a, Muestra b)
    {
        if (a.M != b.M) return null;
        double d = Viaje.Distancia(a.X, a.Y, b.X, b.Y);
        return d > Salto ? null : d;
    }

    /// <summary>La ruta de una grabación, con nombre «Mapa · 14/12 21:30». Null si no hay por dónde.</summary>
    public static RutaMia? De(IReadOnlyList<Muestra> l, DateTime fecha, Func<uint, int?>? mapaDe = null)
    {
        var p = Paradas(l, mapaDe);
        if (p.Count < 2) return null;
        return new RutaMia { Nombre = $"{Mapas.Buscar((uint)p[0].Mapa)?.Nombre ?? "Ruta"} · {fecha:dd/MM HH:mm}", Fecha = fecha, Paradas = p, Minutos = Math.Max(1, (int)Math.Round(l[^1].T / 60000.0)) };
    }

    /// <summary>3.9: la ruta tuya más nueva que empieza a menos de 300 m de ese sitio (para un farmeo).</summary>
    public static RutaMia? Cerca(IEnumerable<RutaMia> lista, int mapa, float x, float y) =>
        lista.FirstOrDefault(r => r.Paradas.Count > 1 && r.Paradas[0].Mapa == mapa && Viaje.Distancia(r.Paradas[0].X, r.Paradas[0].Y, x, y) <= 300);

    // ---- 4.0: pasarle una ruta a tu gremio ----
    public const string Extension = ".alfaruta";
    private const string Formato = "alfawars-ruta";

    /// <summary>4.0: la ruta como archivo para pasarla (por Discord, por ejemplo): solo el nombre, los minutos y los sitios. Nada tuyo.</summary>
    public static string Exportar(RutaMia r) => JsonSerializer.Serialize(new
    {
        formato = Formato, version = 1, nombre = r.Nombre, minutos = r.Minutos,
        paradas = r.Paradas.Select(p => new object[] { p.Mapa, Math.Round(p.X, 1), Math.Round(p.Y, 1) }).ToList(),
    }, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    /// <summary>4.0: lee una ruta que te pasaron. Si no es una ruta de Alfa Wars o tiene algo raro, null y por qué.</summary>
    public static RutaMia? Importar(string texto, DateTime ahora, out string error)
    {
        error = "";
        try
        {
            using var doc = JsonDocument.Parse(texto, new JsonDocumentOptions { MaxDepth = 8 });
            var raiz = doc.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object || !raiz.TryGetProperty("formato", out var f) || f.ValueKind != JsonValueKind.String || f.GetString() != Formato)
            { error = "No es una ruta de Alfa Wars."; return null; }
            if (!raiz.TryGetProperty("paradas", out var ps) || ps.ValueKind != JsonValueKind.Array) { error = "La ruta no tiene paradas."; return null; }
            var paradas = new List<ParadaMia>();
            foreach (var x in ps.EnumerateArray())
            {
                if (x.ValueKind != JsonValueKind.Array || x.GetArrayLength() != 3 || x.EnumerateArray().Any(v => v.ValueKind != JsonValueKind.Number) || !x[0].TryGetInt32(out var m) || !x[1].TryGetDouble(out var px) || !x[2].TryGetDouble(out var py)
                    || m <= 0 || m > 100000 || !(px is >= 0 and <= 200000) || !(py is >= 0 and <= 200000)) { error = "Una parada de la ruta no se entiende."; return null; }
                paradas.Add(new ParadaMia(m, (float)px, (float)py));
            }
            if (paradas.Count < 2 || paradas.Count > MaxParadas) { error = $"Una ruta tiene de 2 a {MaxParadas} paradas; esta tiene {paradas.Count}."; return null; }
            var nombre = raiz.TryGetProperty("nombre", out var n) && n.ValueKind == JsonValueKind.String ? Limpio(n.GetString()!) : "";
            int minutos = raiz.TryGetProperty("minutos", out var mi) && mi.ValueKind == JsonValueKind.Number && mi.TryGetInt32(out var v) ? Math.Clamp(v, 1, 600) : 1;
            return new RutaMia { Nombre = nombre.Length > 0 ? nombre : $"Ruta importada · {ahora:dd/MM HH:mm}", Fecha = ahora, Paradas = paradas, Minutos = minutos };
        }
        catch (JsonException) { error = "El archivo no se puede leer: no es una ruta de Alfa Wars o está cortado."; return null; }
    }

    /// <summary>El nombre de una ruta de otro: sin saltos de línea ni caracteres raros, y corto.</summary>
    internal static string Limpio(string s)
    {
        var t = new string(s.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return t.Length > 60 ? t[..60].TrimEnd() : t;
    }

    /// <summary>Un nombre de archivo para la ruta («Mina de mithril.alfaruta»).</summary>
    public static string Archivo(RutaMia r)
    {
        var n = new string(r.Nombre.Select(c => Path.GetInvalidFileNameChars().Contains(c) || c == '·' ? ' ' : c).ToArray());
        n = string.Join(' ', n.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return (n.Length > 0 ? n : "ruta") + Extension;
    }

    /// <summary>Guarda una ruta (la más nueva primero; si ya hay 20, se va la más vieja).</summary>
    public static void Guardar(List<RutaMia> lista, RutaMia r)
    {
        lista.RemoveAll(x => x.Nombre == r.Nombre);
        lista.Insert(0, r);
        if (lista.Count > Maximo) lista.RemoveRange(Maximo, lista.Count - Maximo);
    }
}
