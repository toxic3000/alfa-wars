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
        if (p is null || ahora - p.UltimaVez > Hueco || p.UltimaVez > ahora.AddMinutes(1)) a.UltimaPartida = p = new Partida { Inicio = ahora };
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
            p.Oro0 = c.Oro; p.Metas0 = new(metas); a.Guardar(); return false;
        }
        if (p.Fin is not { } fin || c.Fecha.ToUniversalTime() < fin + Tarde) return false;
        p.Oro1 = c.Oro; p.Metas1 = new(metas); p.Completa = true; a.Guardar();
        return true;
    }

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
