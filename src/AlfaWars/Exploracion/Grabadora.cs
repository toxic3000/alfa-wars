using System.IO;
using System.Text.Json;
using AlfaWars.Guias;
using AlfaWars.Juego;

namespace AlfaWars.Exploracion;

/// <summary>Un momento de la partida: dónde estabas, hacia dónde mirabas y qué decía la flecha. Sin nombres de personaje ni de cuenta, ni chat.</summary>
public sealed record Muestra(int T, uint M, float X, float Y, float H, float MX, float MZ, byte Montura, bool Combate, bool MapaAbierto,
    string Estado = "", string Punto = "", string Donde = "", float PX = 0, float PY = 0, double Metros = 0, double Angulo = 0, string? Nota = null);

/// <summary>3.8: graba por dónde fuiste y lo que decían las flechas, en tu PC, para repetirlo sin abrir el juego.</summary>
public sealed class Grabadora
{
    private static readonly TimeSpan Cada = TimeSpan.FromMilliseconds(500), Maximo = TimeSpan.FromHours(2);
    private const int Guardadas = 10;
    public static string Carpeta => Path.Combine(Rutas.Datos, "partidas");

    private StreamWriter? _f;
    private DateTime _inicio, _ultima;
    public bool Grabando => _f is not null;
    public string? Archivo { get; private set; }

    public void Empezar(DateTime ahora)
    {
        if (Grabando) return;
        Directory.CreateDirectory(Carpeta);
        foreach (var vieja in Lista().Skip(Guardadas - 1)) try { File.Delete(vieja); } catch { }
        Archivo = Path.Combine(Carpeta, $"partida-{ahora.ToLocalTime():yyyyMMdd-HHmmss}.jsonl");
        _f = new StreamWriter(Archivo, false, new System.Text.UTF8Encoding(false)) { AutoFlush = false };
        _inicio = ahora; _ultima = DateTime.MinValue;
    }

    /// <summary>Se llama en cada lectura del juego; guarda dos por segundo. A las 2 horas para sola (devuelve false).</summary>
    public bool Apuntar(EstadoJugador j, PasoGuia? paso, Punto? p, DateTime ahora, string? nota = null)
    {
        if (_f is null) return false;
        if (nota is null && ahora - _ultima < Cada) return true;
        if (ahora - _inicio > Maximo) { Parar(); return false; }
        _ultima = ahora;
        try { _f.WriteLine(JsonSerializer.Serialize(De(j, paso, p, (int)(ahora - _inicio).TotalMilliseconds, nota))); }
        catch (IOException ex) { Api.Registro.Escribir("Grabar partida: " + ex.Message); Parar(); return false; }
        return true;
    }

    internal static Muestra De(EstadoJugador j, PasoGuia? paso, Punto? p, int t, string? nota = null) =>
        new(t, j.MapaId, j.ContX, j.ContY, j.Y, j.MiraX, j.MiraZ, j.Montura, j.EnCombate, j.MapaAbierto,
            paso?.Estado.ToString() ?? "", p?.Clave ?? "", paso?.Donde ?? "", p?.X ?? 0, p?.Y ?? 0, Math.Round(paso?.Metros ?? 0, 1), Math.Round(paso?.Angulo ?? 0, 1), nota);

    public void Parar() { var f = _f; _f = null; try { f?.Dispose(); } catch (IOException) { } }

    /// <summary>Las grabadas, la más nueva primero.</summary>
    public static List<string> Lista() => Directory.Exists(Carpeta) ? Directory.GetFiles(Carpeta, "partida-*.jsonl").OrderByDescending(f => f, StringComparer.Ordinal).ToList() : new();

    /// <summary>Lee una grabación; las líneas cortadas (se fue la luz) se saltan.</summary>
    public static List<Muestra> Leer(IEnumerable<string> lineas)
    {
        var r = new List<Muestra>();
        foreach (var l in lineas)
            try { if (l.Length > 0 && JsonSerializer.Deserialize<Muestra>(l) is { } m) r.Add(m); } catch (JsonException) { }
        return r;
    }

    /// <summary>El jugador de ese momento, para volver a pasarlo por el mismo código que en el juego.</summary>
    public static EstadoJugador Jugador(Muestra m) => new(1, m.M, 0, m.H, 0, m.MX, m.MZ, "", 0, m.Combate, m.MapaAbierto, m.X, m.Y, 5, m.Montura);

    /// <summary>Lo que se ve al repetirla: cuánto duró, los 👎, dónde te atascaste y dónde la flecha de ahora apuntaría a otro sitio que entonces.</summary>
    public static Repaso Repasar(IReadOnlyList<Muestra> l)
    {
        var atasco = new Atasco(); var t0 = DateTime.UnixEpoch;
        var momentos = new List<(int t, string que)>(); int distintas = 0, conFlecha = 0; double andado = 0; string antes = "";
        for (int i = 0; i < l.Count; i++)
        {
            var m = l[i];
            if (m.Nota is { } n) momentos.Add((m.T, n));
            if (i > 0 && l[i - 1].M == m.M) { var d = Math.Sqrt(Math.Pow(m.X - l[i - 1].X, 2) + Math.Pow(m.Y - l[i - 1].Y, 2)) * EstadoJugador.MetrosPorUnidad; if (d < 100) andado += d; }
            if (m.Estado != nameof(EstadoGuia.Ir) || m.Punto.Length == 0) continue;
            conFlecha++;
            var (metros, ang) = Mapas.Rumbo(Jugador(m), new Punto(TipoPunto.Destino, 0, "", m.PX, m.PY));
            double dif = Math.Abs(ang - m.Angulo); if (dif > 180) dif = 360 - dif;
            if (dif > 5 || Math.Abs(metros - m.Metros) > 5) distintas++;
            if (antes != m.Punto) { antes = m.Punto; momentos.Add((m.T, "➤ " + m.Donde)); }
            if (atasco.Mira(m.Punto, m.Metros, m.X, m.Y, t0.AddMilliseconds(m.T), m.Combate || m.MapaAbierto)) momentos.Add((m.T, "⚠ Atascado cerca de " + m.Donde));
        }
        return new(l.Count == 0 ? TimeSpan.Zero : TimeSpan.FromMilliseconds(l[^1].T), andado, conFlecha, distintas, momentos.OrderBy(x => x.t).ToList());
    }
}

/// <param name="Distintas">Momentos en que la flecha de esta versión no apunta como apuntó al grabar.</param>
public sealed record Repaso(TimeSpan Duracion, double Metros, int ConFlecha, int Distintas, List<(int t, string que)> Momentos);
