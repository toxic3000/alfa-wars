using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Datos;

/// <summary>3.8: lo que hiciste en una partida (desde que abres GW2 hasta que lo cierras). Solo en tu PC, sin nombres.</summary>
public sealed class Partida
{
    public DateTime Inicio { get; set; }          // UTC
    public DateTime UltimaVez { get; set; }       // UTC: la última lectura del juego
    public DateTime? Fin { get; set; }
    public int Puntos { get; set; }               // distintos por los que pasaste o marcaste
    public List<string> Mapas { get; set; } = new();
    public List<string> Eventos { get; set; } = new();
    public long? Oro0 { get; set; }
    public long? Oro1 { get; set; }
    public Dictionary<string, double> Metas0 { get; set; } = new();
    public Dictionary<string, double> Metas1 { get; set; } = new();
    /// <summary>3.9: de qué cuenta es el «antes» (si cambias de clave, el oro de otra cuenta no se compara). Solo en tu PC.</summary>
    public string Cuenta { get; set; } = "";
    public bool Completa { get; set; }            // ya se leyó la cuenta después de cerrar
    public bool Vista { get; set; }               // «✕» en la tarjeta
    [System.Text.Json.Serialization.JsonIgnore] public TimeSpan Duracion => (Fin ?? UltimaVez) - Inicio;
}

/// <summary>3.8: lleva la cuenta de la partida y, al cerrar el juego, deja el resumen en Inicio.</summary>
public static class Partidas
{
    private static readonly TimeSpan Hueco = TimeSpan.FromMinutes(5), Minima = TimeSpan.FromMinutes(5), Tarde = TimeSpan.FromMinutes(5);

    /// <summary>La partida en marcha, o null.</summary>
    public static Partida? Actual(Progreso a) => a.UltimaPartida is { Fin: null } p ? p : null;

    /// <summary>En cada lectura con el juego abierto. Un corte de menos de 5 minutos (cambiar de personaje, reiniciar) es la misma partida.</summary>
    public static Partida Jugando(Progreso a, DateTime ahora)
    {
        var p = a.UltimaPartida;
        if (p is null || ahora - p.UltimaVez > Hueco || p.UltimaVez > ahora.AddMinutes(1))
        {
            if (p is { Fin: not null }) Archivar(a, p, ahora);   // 3.9: la anterior, al historial de tu semana
            a.UltimaPartida = p = new Partida { Inicio = ahora };
        }
        p.Fin = null; p.Completa = false; p.Vista = false; p.UltimaVez = ahora;
        return p;
    }

    /// <summary>Sin el juego: a los 5 minutos se cierra. Devuelve true si acaba de cerrarse y hay algo que contar.</summary>
    public static bool SinJuego(Progreso a, DateTime ahora)
    {
        if (Actual(a) is not { } p || ahora - p.UltimaVez < Hueco) return false;
        p.Fin = p.UltimaVez;
        if (p.Duracion < Minima) { a.UltimaPartida = null; a.Guardar(); return false; }
        a.Guardar();
        return true;
    }

    /// <summary>Con cada lectura de la cuenta: la primera de la partida es el «antes»; la primera pasados 5 min del final, el «después».</summary>
    public static bool Cuenta(Progreso a, DatosCuenta c, IReadOnlyDictionary<string, double> metas)
    {
        if (a.UltimaPartida is not { } p || p.Completa || c.Guardada || c.Errores.Count > 0 && !c.Completada) return false;
        if (p.Oro0 is null)
        {
            if (p.Fin is not null) { p.Completa = true; a.Guardar(); return true; }   // no hubo con qué comparar
            p.Oro0 = c.Oro; p.Metas0 = new(metas); p.Cuenta = Huella(c.Cuenta);
            CerrarArchivada(a, c, metas);   // 4.0
            a.Guardar(); return false;
        }
        if (p.Fin is not { } fin || c.Fecha.ToUniversalTime() < fin + Tarde) return false;
        // 3.9: otra cuenta: no hay con qué comparar el oro ni las metas
        if (p.Cuenta.Length > 0 && c.Cuenta.Length > 0 && Huella(c.Cuenta) != p.Cuenta) { p.Oro0 = null; p.Metas0 = new(); p.Completa = true; a.Guardar(); return true; }
        p.Oro1 = c.Oro; p.Metas1 = new(metas); p.Completa = true; a.Guardar();
        return true;
    }

    /// <summary>3.9: no se guarda el nombre de la cuenta, solo una huella para saber si es la misma.</summary>
    internal static string Huella(string cuenta) => cuenta.Length == 0 ? "" :
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(cuenta)))[..12];

    // ---- 3.9: tu semana ----
    public const int DiasHistorial = 35, MaxHistorial = 120;

    /// <summary>Guarda una partida terminada en el historial (las de más de 35 días se olvidan).</summary>
    public static void Archivar(Progreso a, Partida p, DateTime ahora)
    {
        if (p.Fin is null || p.Duracion < Minima || a.Partidas.Any(x => x.Inicio == p.Inicio)) return;
        a.Partidas.Add(p);
        a.Partidas.RemoveAll(x => ahora - x.Inicio > TimeSpan.FromDays(DiasHistorial));
        if (a.Partidas.Count > MaxHistorial) a.Partidas.RemoveRange(0, a.Partidas.Count - MaxHistorial);
    }

    /// <summary>
    /// 4.0: si volviste a jugar antes de que se leyera el oro de la partida anterior, esta primera lectura vale como su «después»
    /// (entre medias no jugaste). Antes esa partida pasaba al historial sin oro y «Tu semana» lo contaba de menos.
    /// </summary>
    private static void CerrarArchivada(Progreso a, DatosCuenta c, IReadOnlyDictionary<string, double> metas)
    {
        if (a.Partidas.Count == 0 || a.Partidas[^1] is not { Completa: false, Oro0: not null, Oro1: null, Fin: { } fin } p) return;
        if (c.Fecha.ToUniversalTime() < fin + Tarde) return;
        if (p.Cuenta.Length > 0 && c.Cuenta.Length > 0 && Huella(c.Cuenta) != p.Cuenta) { p.Completa = true; return; }
        p.Oro1 = c.Oro; p.Metas1 = new(metas); p.Completa = true;
    }

    /// <summary>Las partidas terminadas desde esa fecha, la última incluida.</summary>
    public static List<Partida> Desde(Progreso a, DateTime desde)
    {
        var l = a.Partidas.Where(p => p.Inicio >= desde).ToList();
        if (a.UltimaPartida is { Fin: not null } u && u.Inicio >= desde && l.All(p => p.Inicio != u.Inicio)) l.Add(u);
        return l.OrderBy(p => p.Inicio).ToList();
    }

    /// <summary>Lo de tu semana: horas, oro, metas, mapas y qué partida pagó mejor. Lo que no se sabe, no se dice.</summary>
    public static List<string> Semana(Progreso a, DateTime ahora)
    {
        var l = Desde(a, ahora.AddDays(-7));
        var r = new List<string>();
        if (l.Count == 0) return r;
        var horas = TimeSpan.FromTicks(l.Sum(p => p.Duracion.Ticks));
        r.Add($"🕒 {l.Count} {(l.Count == 1 ? "partida" : "partidas")} · {Horas(horas)} jugando");
        var conOro = l.Where(p => p.Oro0 is not null && p.Oro1 is not null).ToList();
        if (conOro.Count > 0)
        {
            long oro = conOro.Sum(p => p.Oro1!.Value - p.Oro0!.Value);
            r.Add($"💰 Oro en la cartera: {(oro >= 0 ? "+" : "−")}{Objetivos.GeneradorRuta.Moneda(Math.Abs(oro))}" + (conOro.Count < l.Count ? $" (de {conOro.Count} de {l.Count} partidas)" : ""));
            var mejor = conOro.Where(p => p.Duracion.TotalMinutes >= 20).MaxBy(p => (p.Oro1!.Value - p.Oro0!.Value) / p.Duracion.TotalHours);
            if (mejor is not null && mejor.Oro1 > mejor.Oro0)
                r.Add($"🏆 La que mejor pagó: {Objetivos.GeneradorRuta.Moneda((long)((mejor.Oro1!.Value - mejor.Oro0!.Value) / mejor.Duracion.TotalHours))} por hora, el {mejor.Inicio.ToLocalTime():dddd d}"
                    + (mejor.Mapas.Count > 0 ? " en " + Lista(mejor.Mapas) : ""));
        }
        // Lo que avanzó cada meta en la semana: del primer «antes» al último «después»
        var metas = new Dictionary<string, (double antes, double despues)>();
        foreach (var p in l)
            foreach (var (n, d) in p.Metas1)
                if (p.Metas0.TryGetValue(n, out var an)) metas[n] = metas.TryGetValue(n, out var ya) ? (ya.antes, d) : (an, d);
        foreach (var (n, (an, d)) in metas.Where(x => x.Value.despues - x.Value.antes >= 0.001).OrderByDescending(x => x.Value.despues - x.Value.antes).Take(3))
            r.Add($"🎯 {n}: del {an * 100:0.#} % al {d * 100:0.#} %");
        int puntos = l.Sum(p => p.Puntos);
        if (puntos > 0) r.Add($"🧭 {puntos} {(puntos == 1 ? "punto" : "puntos")} de mapa");
        var eventos = l.SelectMany(p => p.Eventos).GroupBy(e => e).OrderByDescending(g => g.Count()).Take(3).ToList();
        if (eventos.Count > 0) r.Add("⚔ " + string.Join(", ", eventos.Select(g => g.Count() > 1 ? $"{g.Key} ×{g.Count()}" : g.Key)));
        return r;
    }

    private static string Horas(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes:00} min" : $"{t.Minutes} min";

    /// <summary>La tarjeta: frases cortas con lo que pasó de verdad (lo que no se sabe, no se dice).</summary>
    public static List<string> Resumen(Partida p)
    {
        var l = new List<string>();
        if (p.Puntos > 0) l.Add($"🧭 Pasaste por {p.Puntos} {(p.Puntos == 1 ? "punto" : "puntos")}" + (p.Mapas.Count > 0 ? " en " + Lista(p.Mapas) : ""));
        if (p.Eventos.Count > 0) l.Add("⚔ Fuiste a " + Lista(p.Eventos));
        if (p.Oro0 is long o0 && p.Oro1 is long o1 && o1 != o0) l.Add($"💰 Oro en la cartera: {(o1 > o0 ? "+" : "−")}{Objetivos.GeneradorRuta.Moneda(Math.Abs(o1 - o0))}");
        foreach (var (n, despues) in p.Metas1)
            if (p.Metas0.TryGetValue(n, out var antes) && despues - antes >= 0.001) l.Add($"🎯 {n}: del {antes * 100:0.#} % al {despues * 100:0.#} %");
        if (l.Count == 0) l.Add(p.Completa ? "Sin cambios que Alfa Wars pueda ver: ni puntos, ni eventos, ni oro, ni metas." : "Nada apuntado todavía.");
        if (!p.Completa && p.Oro0 is not null) l.Add("⏳ El oro y tus metas salen en unos minutos: la API de GW2 tarda en verlos.");
        return l;
    }

    private static string Lista(List<string> l) => l.Count <= 3 ? string.Join(", ", l) : string.Join(", ", l.Take(3)) + $" y {l.Count - 3} más";
}
