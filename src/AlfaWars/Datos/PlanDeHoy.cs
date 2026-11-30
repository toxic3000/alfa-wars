using AlfaWars.Api;

namespace AlfaWars.Datos;

/// <summary>A qué parte de Alfa Wars lleva cada cosa del plan.</summary>
public enum Destino { Clave, Enciclopedia, Objetivos, Hoy, Eventos, Oro, Logros }

/// <summary>Una cosa que puedes hacer ahora, dicha en una frase, con a dónde ir para hacerla.</summary>
public sealed record Tarea(string Icono, string Titulo, string Detalle, Destino Ir, int Prioridad);

/// <summary>Lo que hace falta saber para armar el plan (todo opcional: con lo que haya, se arma lo que se pueda).</summary>
public sealed record DatosPlan(
    bool HayClave,
    bool HayEnciclopedia,
    string? Objetivo = null,
    string? SiguientePaso = null,
    Boveda? BovedaDiaria = null,
    (string nombre, string? mapa, TimeSpan falta)? Jefe = null,
    int ArtesaniaPendiente = 0,
    (string nombre, int hechos, int total)? CasiColeccion = null,
    long? OroParaVender = null,
    Boveda? BovedaSemanal = null,
    TimeSpan? FaltaDiario = null,
    TimeSpan? FaltaSemanal = null,
    Boveda? BovedaEspecial = null);

/// <summary>
/// «Tu plan de hoy» (Inicio): lo más útil que puedes hacer ahora, ordenado. Pensado para quien empieza (no sabe por dónde seguir)
/// y para quien juega mucho (lo tiene todo de un vistazo sin entrar en cada pestaña).
/// </summary>
public static class PlanDeHoy
{
    /// <summary>«2 h 10 min», «45 min», «1 min».</summary>
    public static string Duracion(TimeSpan t)
    {
        int min = Math.Max(1, (int)Math.Ceiling(t.TotalMinutes));
        return min < 60 ? $"{min} min" : min % 60 == 0 ? $"{min / 60} h" : $"{min / 60} h {min % 60} min";
    }

    public static List<Tarea> Calcular(DatosPlan d, int maximo = 5)
    {
        var r = new List<Tarea>();
        if (!d.HayEnciclopedia)
            r.Add(new("⬇", "Descarga la enciclopedia", "Todos los objetos, recetas y colecciones del juego. Una sola vez, unos 3 minutos.", Destino.Enciclopedia, 0));
        if (!d.HayClave)
            r.Add(new("🔑", "Conecta tu cuenta con una clave de API", "Así Alfa Wars sabe lo que tienes, lo que ya hiciste hoy y cuánto oro te falta.", Destino.Clave, 1));

        if (d.Jefe is { } j && j.falta <= TimeSpan.FromMinutes(60))
        {
            var cuando = j.falta <= TimeSpan.Zero ? "ya ha empezado" : j.falta < TimeSpan.FromMinutes(1) ? "empieza ya" : $"empieza en {(int)Math.Ceiling(j.falta.TotalMinutes)} min";
            r.Add(new("⚔", $"{j.nombre} {cuando}", (j.mapa is { Length: > 0 } m ? m + " · " : "") + "aún no lo has hecho hoy", Destino.Eventos,
                j.falta <= TimeSpan.FromMinutes(15) ? 2 : 6));
        }

        if (d.SiguientePaso is { Length: > 0 } paso)
            r.Add(new("🎯", paso, d.Objetivo is { Length: > 0 } o ? $"Siguiente paso de tu objetivo «{o}»" : "Siguiente paso de tu objetivo", Destino.Objetivos, 3));

        if (d.BovedaDiaria is { } b)
        {
            var pendientes = b.Tareas.Where(t => t.Actual < t.Total).ToList();
            if (b.MetaActual >= b.MetaTotal && !b.MetaReclamada)
                r.Add(new("🎁", "Reclama el premio de la Bóveda del Brujo diaria", "Ya hiciste las tareas: el cofre te espera en el juego (panel de la Bóveda).", Destino.Hoy, 4));
            else if (b.MetaActual < b.MetaTotal && pendientes.Count > 0)
            {
                int faltan = b.MetaTotal - b.MetaActual;
                // 0.9.3: si el día se acaba pronto, sube y lo dice (luego se pierde)
                bool prisa = d.FaltaDiario is { } fd && fd <= TimeSpan.FromHours(3);
                r.Add(new("✦", $"Bóveda del Brujo diaria: te {(faltan == 1 ? "falta 1 tarea" : $"faltan {faltan} tareas")}" + (prisa ? $" · el día acaba en {Duracion(d.FaltaDiario!.Value)}" : ""),
                    string.Join(" · ", pendientes.Take(2).Select(t => $"{t.Titulo} ({t.Actual}/{t.Total})")), Destino.Hoy, prisa ? 2 : 4));
            }
        }

        // 0.9.3: la semanal, solo cuando queda poco (o si ya puedes reclamarla): el resto de la semana no hace falta recordarla
        if (d.BovedaSemanal is { } s)
        {
            if (s.MetaActual >= s.MetaTotal && !s.MetaReclamada)
                r.Add(new("🎁", "Reclama el premio de la Bóveda del Brujo semanal", "Ya hiciste las tareas de la semana: el cofre te espera en el juego.", Destino.Hoy, 4));
            else if (s.MetaActual < s.MetaTotal && d.FaltaSemanal is { } fs && fs <= TimeSpan.FromHours(24))
            {
                int faltan = s.MetaTotal - s.MetaActual;
                r.Add(new("✦", $"Bóveda semanal: te {(faltan == 1 ? "falta 1 tarea" : $"faltan {faltan} tareas")} · la semana acaba en {Duracion(fs)}",
                    string.Join(" · ", s.Tareas.Where(t => t.Actual < t.Total).Take(2).Select(t => $"{t.Titulo} ({t.Actual}/{t.Total})")), Destino.Hoy, 3));
            }
        }

        // 0.9.4: la especial (de temporada), la última: no caduca cada semana. Las más avanzadas primero
        if (d.BovedaEspecial is { } e && e.Tareas.Where(t => !t.Reclamada && t.Actual < t.Total).ToList() is { Count: > 0 } quedan)
        {
            int aclamacion = quedan.Sum(t => t.Aclamacion);
            r.Add(new("✦", $"Bóveda especial: {(quedan.Count == 1 ? "te queda 1 tarea" : $"te quedan {quedan.Count} tareas")} · {aclamacion:N0} de aclamación",
                string.Join(" · ", quedan.OrderByDescending(t => t.Actual / (double)Math.Max(1, t.Total)).Take(2).Select(t => $"{t.Titulo} ({t.Actual}/{t.Total})")),
                Destino.Hoy, 8));
        }

        if (d.CasiColeccion is { } c && c.total > 0)
            r.Add(new("🏆", $"Te falta poco: «{c.nombre}»", $"Llevas {c.hechos} de {c.total}", Destino.Logros, 5));

        if (d.ArtesaniaPendiente > 0)
            r.Add(new("⚒", $"Artesanía diaria: {(d.ArtesaniaPendiente == 1 ? "1 material" : $"{d.ArtesaniaPendiente} materiales")} por fabricar",
                "Cada uno se puede fabricar una vez al día: míralos en Hoy.", Destino.Hoy, 7));

        if (d.OroParaVender is long oro && oro >= 10_000)
            r.Add(new("💰", $"Tienes ~{Objetivos.GeneradorRuta.Moneda(oro)} en cosas que no necesitas", "Lo que no piden tus objetivos, a la mejor oferta del Bazar.", Destino.Oro, 9));

        // Sin objetivo y sin nada más que hacer: elegir uno (si hay otras cosas, ya lo dice la tarjeta de tu objetivo, justo encima)
        if (r.Count == 0 && d.HayEnciclopedia && d.Objetivo is null && d.SiguientePaso is null)
            r.Add(new("🎯", "Elige algo que quieras conseguir", "Busca un objeto en la Enciclopedia y pulsa «Seguir como objetivo»: Alfa Wars arma la ruta entera.", Destino.Enciclopedia, 8));

        return r.OrderBy(t => t.Prioridad).Take(maximo).ToList();
    }
}
