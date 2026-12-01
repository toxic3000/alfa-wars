using AlfaWars.Api;

namespace AlfaWars.Datos;

/// <summary>A qué parte de Alfa Wars lleva cada cosa del plan.</summary>
public enum Destino { Clave, Enciclopedia, Objetivos, Hoy, Eventos, Oro, Logros }

/// <summary>
/// Una cosa que puedes hacer ahora, dicha en una frase, con a dónde ir para hacerla.
/// 1.6: Accion lleva justo a esa cosa (el logro, el evento, la tarjeta de Hoy…; los mismos comandos que Ctrl+K), Minutos es lo que
/// tarda más o menos y Clave sirve para quitarla con «Hoy no» hasta el reinicio.
/// </summary>
public sealed record Tarea(string Icono, string Titulo, string Detalle, Destino Ir, int Prioridad)
{
    public string? Accion { get; init; }
    public int Minutos { get; init; } = 10;
    public string? Clave { get; init; }
}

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
    Boveda? BovedaEspecial = null)
{
    // 1.6
    public int? ObjetivoId { get; init; }
    public int? LogroCasi { get; init; }
    public (string nombre, string? mapa, TimeSpan falta)? Favorito { get; init; }
    public List<string> Rutina { get; init; } = new();
    public List<string> Pendientes { get; init; } = new();
    /// <summary>Días mínimos que piden tus objetivos por lo que se fabrica 1 vez al día, y qué es.</summary>
    public int DiasObjetivos { get; init; }
    /// <summary>2.1: puntos de maestría sin gastar que ya te llegan para un nivel: la región (con su nombre), los puntos y para qué.</summary>
    public (string region, int sinGastar, string pista, string nivel, int puntos)? Maestria { get; init; }
    /// <summary>2.2: una legendaria que solo pide compras y para la que ya te llega el oro: su id, su nombre y lo que cuesta (cobre).</summary>
    public (int id, string nombre, long oro)? Legendaria { get; init; }
    /// <summary>2.3: el logro que da un punto de maestría y tienes más cerca: su id, nombre, lo que llevas y la región (con su nombre).</summary>
    public (int id, string nombre, int hechos, int total, string region)? LogroMaestria { get; init; }
    /// <summary>2.4: los personajes que cumplen años hoy (nombre tal como se enseña, y los años).</summary>
    public List<(string nombre, int anos, string real)> Cumpleanos { get; init; } = new();
    /// <summary>2.9: un metaevento que da algo que le falta a tu objetivo y empieza pronto (o está en marcha).</summary>
    public (string evento, string mapa, string objeto, int faltan, string objetivo, TimeSpan falta)? MetaObjetivo { get; init; }
    public string? PorQueDias { get; init; }
}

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

    /// <summary>
    /// 1.6: de las cosas del plan (ya ordenadas por prioridad), las que caben en «minutos» (0 = sin límite), hasta «maximo».
    /// La primera entra siempre, aunque sola ya pase del tiempo (es lo más urgente).
    /// </summary>
    public static List<Tarea> Elegir(List<Tarea> tareas, int maximo, int minutos)
    {
        var orden = tareas.OrderBy(t => t.Prioridad).ToList();
        if (minutos <= 0) return orden.Take(maximo).ToList();
        var r = new List<Tarea>();
        int usados = 0;
        foreach (var t in orden)
        {
            if (r.Count >= maximo) break;
            if (r.Count > 0 && usados + t.Minutos > minutos) continue;
            r.Add(t); usados += t.Minutos;
        }
        return r;
    }

    public static List<Tarea> Calcular(DatosPlan d, int maximo = 5)
    {
        var r = new List<Tarea>();
        if (!d.HayEnciclopedia)
            r.Add(new("⬇", "Descarga la enciclopedia", "Todos los objetos, recetas y colecciones del juego. Una sola vez, unos 3 minutos.", Destino.Enciclopedia, 0) { Minutos = 3 });
        if (!d.HayClave)
            r.Add(new("🔑", "Conecta tu cuenta con una clave de API", "Así Alfa Wars sabe lo que tienes, lo que ya hiciste hoy y cuánto oro te falta.", Destino.Clave, 1) { Minutos = 3 });

        if (d.Jefe is { } j && j.falta <= TimeSpan.FromMinutes(60))
        {
            var cuando = j.falta <= TimeSpan.Zero ? "ya ha empezado" : j.falta < TimeSpan.FromMinutes(1) ? "empieza ya" : $"empieza en {(int)Math.Ceiling(j.falta.TotalMinutes)} min";
            r.Add(new("⚔", $"{j.nombre} {cuando}", (j.mapa is { Length: > 0 } m ? m + " · " : "") + "aún no lo has hecho hoy", Destino.Eventos,
                j.falta <= TimeSpan.FromMinutes(15) ? 2 : 6) { Accion = "evento:" + j.nombre, Minutos = 15, Clave = "jefe:" + j.nombre });
        }

        // 1.6: tus eventos favoritos de la próxima hora
        if (d.Favorito is { } f && f.nombre != d.Jefe?.nombre)
            r.Add(new("★", $"{f.nombre} empieza en {Math.Max(1, (int)Math.Ceiling(f.falta.TotalMinutes))} min", (f.mapa is { Length: > 0 } fm ? fm + " · " : "") + "es uno de tus favoritos",
                Destino.Eventos, f.falta <= TimeSpan.FromMinutes(15) ? 2 : 5) { Accion = "evento:" + f.nombre, Minutos = 15, Clave = "favorito:" + f.nombre });

        // 2.9: un metaevento que da algo que le falta a tu objetivo (si es tu favorito, ya sale arriba)
        if (d.MetaObjetivo is { } mo && mo.evento != d.Favorito?.nombre)
        {
            int min = mo.falta > TimeSpan.Zero ? Math.Max(1, (int)Math.Ceiling(mo.falta.TotalMinutes)) : 0;   // revisión: como los favoritos
            r.Add(new("🗺", min > 0 ? $"{mo.evento} empieza en {min} min" : $"{mo.evento} está en marcha",
                $"{mo.mapa} · para «{mo.objetivo}» te faltan {mo.faltan:N0} × {mo.objeto}", Destino.Eventos, min <= 15 ? 2 : 5)
                { Accion = "evento:" + mo.evento, Minutos = 20, Clave = "metaobj:" + mo.evento });
        }

        if (d.SiguientePaso is { Length: > 0 } paso)
            r.Add(new("🎯", paso, d.Objetivo is { Length: > 0 } o ? $"Siguiente paso de tu objetivo «{o}»" : "Siguiente paso de tu objetivo", Destino.Objetivos, 3)
                { Accion = d.ObjetivoId is int oid ? "objetivo:" + oid : null, Minutos = 15, Clave = "paso:" + (d.ObjetivoId?.ToString() ?? paso) });   // el texto cambia con las cantidades

        if (d.BovedaDiaria is { } b)
        {
            var pendientes = b.Tareas.Where(t => t.Actual < t.Total).ToList();
            if (b.MetaActual >= b.MetaTotal && !b.MetaReclamada)
                r.Add(new("🎁", "Reclama el premio de la Bóveda del Brujo diaria", "Ya hiciste las tareas: el cofre te espera en el juego (panel de la Bóveda).", Destino.Hoy, 4)
                    { Accion = "hoy:BÓVEDA DEL BRUJO · DIARIA", Minutos = 1, Clave = "boveda-diaria-premio" });
            else if (b.MetaActual < b.MetaTotal && pendientes.Count > 0)
            {
                int faltan = b.MetaTotal - b.MetaActual;
                // 0.9.3: si el día se acaba pronto, sube y lo dice (luego se pierde)
                bool prisa = d.FaltaDiario is { } fd && fd <= TimeSpan.FromHours(3);
                r.Add(new("✦", $"Bóveda del Brujo diaria: te {(faltan == 1 ? "falta 1 tarea" : $"faltan {faltan} tareas")}" + (prisa ? $" · el día acaba en {Duracion(d.FaltaDiario!.Value)}" : ""),
                    string.Join(" · ", pendientes.Take(2).Select(t => $"{t.Titulo} ({t.Actual}/{t.Total})")), Destino.Hoy, prisa ? 2 : 4)
                    { Accion = "hoy:BÓVEDA DEL BRUJO · DIARIA", Minutos = 5 * faltan, Clave = "boveda-diaria" });
            }
        }

        // 0.9.3: la semanal, solo cuando queda poco (o si ya puedes reclamarla): el resto de la semana no hace falta recordarla
        if (d.BovedaSemanal is { } s)
        {
            if (s.MetaActual >= s.MetaTotal && !s.MetaReclamada)
                r.Add(new("🎁", "Reclama el premio de la Bóveda del Brujo semanal", "Ya hiciste las tareas de la semana: el cofre te espera en el juego.", Destino.Hoy, 4)
                    { Accion = "hoy:BÓVEDA DEL BRUJO · SEMANAL", Minutos = 1, Clave = "boveda-semanal-premio" });
            else if (s.MetaActual < s.MetaTotal && d.FaltaSemanal is { } fs && fs <= TimeSpan.FromHours(24))
            {
                int faltan = s.MetaTotal - s.MetaActual;
                r.Add(new("✦", $"Bóveda semanal: te {(faltan == 1 ? "falta 1 tarea" : $"faltan {faltan} tareas")} · la semana acaba en {Duracion(fs)}",
                    string.Join(" · ", s.Tareas.Where(t => t.Actual < t.Total).Take(2).Select(t => $"{t.Titulo} ({t.Actual}/{t.Total})")), Destino.Hoy, 3)
                    { Accion = "hoy:BÓVEDA DEL BRUJO · SEMANAL", Minutos = 10 * faltan, Clave = "boveda-semanal" });
            }
        }

        // 0.9.4: la especial (de temporada), la última: no caduca cada semana. Las más avanzadas primero
        if (d.BovedaEspecial is { } e && e.Tareas.Where(t => !t.Reclamada && t.Actual < t.Total).ToList() is { Count: > 0 } quedan)
        {
            int aclamacion = quedan.Sum(t => t.Aclamacion);
            r.Add(new("✦", $"Bóveda especial: {(quedan.Count == 1 ? "te queda 1 tarea" : $"te quedan {quedan.Count} tareas")} · {aclamacion:N0} de aclamación",
                string.Join(" · ", quedan.OrderByDescending(t => t.Actual / (double)Math.Max(1, t.Total)).Take(2).Select(t => $"{t.Titulo} ({t.Actual}/{t.Total})")),
                Destino.Hoy, 8) { Accion = "hoy:BÓVEDA DEL BRUJO · ESPECIAL", Minutos = 30, Clave = "boveda-especial" });
        }

        if (d.CasiColeccion is { } c && c.total > 0)
            r.Add(new("🏆", $"Te falta poco: «{c.nombre}»", $"Llevas {c.hechos} de {c.total}", Destino.Logros, 5)
                { Accion = d.LogroCasi is int lid ? "logro:" + lid : null, Minutos = 20, Clave = "casi:" + c.nombre });

        // 1.6: si tus objetivos piden lo que se fabrica 1 vez al día, sube (cada día sin hacerlo es un día más de espera)
        if (d.ArtesaniaPendiente > 0)
            r.Add(new("⚒", $"Artesanía diaria: {(d.ArtesaniaPendiente == 1 ? "1 material" : $"{d.ArtesaniaPendiente} materiales")} por fabricar",
                d.DiasObjetivos > 1 && d.PorQueDias is { } pq ? $"Tus objetivos piden {pq}: te quedan al menos {d.DiasObjetivos} días de fabricarlo" : "Cada uno se puede fabricar una vez al día: míralos en Hoy.",
                Destino.Hoy, d.DiasObjetivos > 1 ? 4 : 7) { Accion = "hoy:ARTESANÍA DIARIA", Minutos = 5, Clave = "artesania" });

        // 1.6: tu rutina y tus pendientes
        if (d.Rutina.Count > 0)
            r.Add(new("☀", d.Rutina.Count == 1 ? $"Tu rutina: {d.Rutina[0]}" : $"Tu rutina: te quedan {d.Rutina.Count}", string.Join(" · ", d.Rutina.Take(3)),
                Destino.Hoy, 6) { Accion = "hoy:RUTINA DIARIA", Minutos = 5 * d.Rutina.Count, Clave = "rutina" });
        if (d.Pendientes.Count > 0)
            r.Add(new("📝", d.Pendientes.Count == 1 ? $"Pendiente: {d.Pendientes[0]}" : $"Tienes {d.Pendientes.Count} pendientes", string.Join(" · ", d.Pendientes.Take(3)),
                Destino.Hoy, 7) { Accion = "hoy:MIS PENDIENTES", Minutos = 10, Clave = "pendientes" });

        // 2.1: puntos de maestría sin gastar que ya te llegan para algo (poco tiempo: se gastan en el panel de héroe)
        if (d.Maestria is { } mae)
            r.Add(new("🎓", $"Tienes {(mae.sinGastar == 1 ? "1 punto" : $"{mae.sinGastar} puntos")} de maestría sin gastar en {mae.region}",
                $"Te llegan para «{mae.pista}: {mae.nivel}» ({(mae.puntos == 1 ? "1 punto" : $"{mae.puntos} puntos")}), si tienes la experiencia. En el juego: panel de héroe (H) → Maestrías.",
                Destino.Hoy, 9) { Accion = "cuenta:MAESTRÍAS", Minutos = 2, Clave = "maestria:" + mae.region });

        // 2.4: cumpleaños: el regalo llega al entrar con ese personaje
        // (la clave, con el nombre de verdad, que no se enseña: así no vuelve al cambiar el modo retransmitir)
        foreach (var (nombre, anos, real) in d.Cumpleanos)   // 2.7: sin tope (el tope antes de «✕» escondía el cuarto)
            r.Add(new("🎂", $"Hoy es el cumpleaños de {nombre} ({(anos == 1 ? "1 año" : $"{anos} años")})",
                "Entra con ese personaje para recibir su regalo de cumpleaños (si hoy no puedes, le espera la próxima vez que entres con él).",
                Destino.Hoy, 5) { Accion = "personaje:" + real, Minutos = 2, Clave = "cumple:" + real });

        // 2.3: te falta poco para un logro que da un punto de maestría (si es el mismo que «Te falta poco», ya sale allí)
        if (d.LogroMaestria is { } lm && lm.id != d.LogroCasi)
            r.Add(new("🎓", $"Te falta poco para «{lm.nombre}»", $"Llevas {lm.hechos} de {lm.total} y da un punto de maestría en {lm.region}.",
                Destino.Logros, 8) { Accion = "logro:" + lm.id, Minutos = 20, Clave = "logromaestria:" + lm.id });

        // 2.2: con tu oro ya te llega para una legendaria (todo lo que le falta se compra)
        if (d.Legendaria is { } leg)
            r.Add(new("⚜", $"Con tu oro ya te llega para {leg.nombre}",
                $"Todo lo que le falta se compra (las monedas, con tu cartera): unos {Objetivos.GeneradorRuta.Moneda(leg.oro)} con lo más barato. En su ruta tienes la lista de compra.",
                Destino.Enciclopedia, 10) { Accion = "objeto:" + leg.id, Minutos = 20, Clave = "legendaria:" + leg.id });

        if (d.OroParaVender is long oro && oro >= 10_000)
            r.Add(new("💰", $"Tienes ~{Objetivos.GeneradorRuta.Moneda(oro)} en cosas que no necesitas", "Lo que no piden tus objetivos, a la mejor oferta del Bazar.", Destino.Oro, 9)
                { Accion = "oro:Vender", Minutos = 5, Clave = "vender" });

        // Sin objetivo y sin nada más que hacer: elegir uno (si hay otras cosas, ya lo dice la tarjeta de tu objetivo, justo encima)
        if (r.Count == 0 && d.HayEnciclopedia && d.Objetivo is null && d.SiguientePaso is null)
            r.Add(new("🎯", "Elige algo que quieras conseguir", "Busca un objeto en la Enciclopedia y pulsa «Seguir como objetivo»: Alfa Wars arma la ruta entera.", Destino.Enciclopedia, 8));

        return r.OrderBy(t => t.Prioridad).Take(maximo).ToList();
    }
}
