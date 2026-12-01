using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Guias;
using AlfaWars.Objetivos;

namespace AlfaWars.Interfaz;

/// <summary>
/// 1.6: junta lo que sabe Alfa Wars para «Tu plan de hoy» (Inicio) y para el panel del juego: la Bóveda, el próximo jefe y tus eventos
/// favoritos, tu objetivo, tu rutina y tus pendientes, la artesanía diaria (y si la piden tus objetivos), lo que puedes vender…
/// Antes esto vivía dentro de la ventana y el panel no podía enseñarlo.
/// </summary>
internal static class Planificador
{
    /// <summary>Materiales ascendidos que se fabrican 1 vez al día (id del API de la artesanía diaria, nombre).</summary>
    internal static readonly (string id, string nombre)[] ArtesaniaDiaria =
    {
        ("charged_quartz_crystal", "Cristal de cuarzo cargado"), ("glob_of_elder_spirit_residue", "Pegote de residuo de espíritu anciano"),
        ("lump_of_mithrilium", "Trozo de mitrilio"), ("spool_of_silk_weaving_thread", "Carrete de hilo de seda para tejer"),
        ("spool_of_thick_elonian_cord", "Carrete de cordel elonio grueso"),
    };

    private static Progreso A => Estado.Ajustes;
    /// <summary>2.7: los personajes que ya entraron hoy en su cumpleaños (día UTC, nombre).</summary>
    private static readonly HashSet<(string, string)> _regaloRecibido = new();

    /// <summary>El día del plan (cambia con el reinicio diario, 00:00 UTC): lo que quitas con «Hoy no» vuelve al día siguiente.</summary>
    internal static string Dia(DateTime utc) => utc.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Los datos del plan con lo que hay ahora. «faltanNombres»: el próximo jefe aún no tiene el nombre de su mapa.</summary>
    /// <param name="soloCalculadas">El panel: solo las rutas que ya están calculadas (calcularlas congela un momento el panel encima del juego).</param>
    internal static (DatosPlan datos, bool faltanNombres) Datos(long? vender, bool soloCalculadas = false)
    {
        var c = Estado.Cuenta; var cat = Estado.Catalogo;
        var ahora = DateTime.UtcNow;
        string? objetivo = null, paso = null; int? objetivoId = null;
        int diasObjetivos = 0; string? porQue = null;
        NodoRuta? Ruta(int id) => soloCalculadas && !Estado.RutaEnCache(id) ? null : Estado.Ruta(id);
        if (A.ObjetivoMostrado is int oid && Ruta(oid) is { Hecho: false } ruta)
        {
            objetivo = ruta.Nombre; objetivoId = oid;
            paso = GeneradorRuta.Pasos(ruta).FirstOrDefault()?.Texto;
        }
        // Lo que tus objetivos piden fabricar 1 vez al día (lo que pone plazo a tus legendarias)
        foreach (var id in A.Objetivos)
            if (Ruta(id) is { Hecho: false } r && GeneradorRuta.Plazos(r) is { dias: > 0 } p && p.dias > diasObjetivos) { diasObjetivos = p.dias; porQue = p.porQue; }
        (string, string?, TimeSpan)? jefe = null;
        bool faltan = false;
        if (c is not null && c.PermisosClave.Contains("progression") && Calendario.Tren(ahora, 1).FirstOrDefault() is { } o)
        {
            jefe = (Calendario.Nombre(o.Fase, A.NombresEnIngles), Calendario.Lugar(o.Fase.Chat)?.mapa, o.InicioUtc - ahora);
            faltan = jefe.Value.Item2 is null && o.Fase.Chat is not null;
        }
        // Tus eventos favoritos que empiezan en la próxima hora (y que no hiciste hoy)
        (string, string?, TimeSpan)? favorito = null;
        if (Calendario.Proximos(ahora, 2).Where(x => A.EventosFavoritos.Contains(x.Clave) && x.InicioUtc > ahora && x.InicioUtc - ahora <= TimeSpan.FromMinutes(60) && !Calendario.Hecho(x))
                .OrderBy(x => x.InicioUtc).FirstOrDefault() is { } fav)
        {
            favorito = (Calendario.Nombre(fav.Fase, A.NombresEnIngles), Calendario.Lugar(fav.Fase.Chat)?.mapa, fav.InicioUtc - ahora);
            faltan |= favorito.Value.Item2 is null && fav.Fase.Chat is not null;
        }
        int artesania = c is not null && c.PermisosClave.Contains("progression") && c.Personajes.Any(p => p.Disciplinas.Any(d => d.Nivel >= 400))
            ? ArtesaniaDiaria.Count(a => !c.ArtesaniaHoy.Any(x => x.Equals(a.id.Replace('_', ' '), StringComparison.OrdinalIgnoreCase))) : 0;
        (int, string, int, int)? casi = null;
        if (c is not null && cat is not null)
            casi = cat.Logros.Where(l => !l.Diario && !l.Repetible && l.Nombre.Length > 0
                    && !c.LogrosHechos.Contains(l.Id) && c.AvanceLogros.TryGetValue(l.Id, out var a) && a.total > 1 && a.hechos * 4 >= a.total * 3 && PuntosLogro.ParaCasi(cat, l))
                .Select(l => (l, a: c.AvanceLogros[l.Id])).OrderByDescending(x => x.a.hechos / (double)x.a.total).ThenBy(x => x.a.total - x.a.hechos)
                .Select(x => ((int, string, int, int)?)(x.l.Id, x.l.Nombre, x.a.hechos, x.a.total)).FirstOrDefault();
        // La rutina (se desmarca sola con el reinicio) y tus pendientes
        bool otroDia = A.RutinaDia != VentanaAlfa.DiaRutina(ahora);   // aún sin desmarcar (lo hace la tarjeta de Hoy, que lo guarda)
        var rutina = A.Rutina.Where(r => otroDia || !r.Hecho).Select(r => r.Texto).ToList();
        var pendientes = A.Pendientes.Where(p => !p.Hecho).Select(p => p.Texto).ToList();
        var (faltaDia, faltaSemana) = Estado.Reinicios();
        // 2.1: maestrías: con lo último leído (el plan no espera a la API); si aún no, se pide para la próxima vez
        (string, int, string, string, int)? maestria = null;
        if (c is not null && c.PermisosClave.Contains("progression"))
        {
            if (AlfaWars.Datos.Maestrias.Ultimo(c.Cuenta) is { } maes && AlfaWars.Datos.Maestrias.ParaElPlan(maes) is { } mp)
                maestria = (VentanaAlfa.NombreRegion(mp.region.Region), mp.region.SinGastar, mp.siguiente.Pista.Nombre, mp.siguiente.Nivel.Nombre, mp.siguiente.Nivel.Puntos);
            _ = Api.ClienteGw2.ResumenMaestrias(c);   // siempre (va guardado): si gastaste los puntos, el plan se entera en la próxima vuelta
        }
        // 2.9: un metaevento de la próxima hora que da algo que les falta a tus objetivos
        (string, string, string, int, string, TimeSpan)? metaObjetivo = null;
        if (cat is not null)
        {
            var prox = Calendario.Proximos(ahora, 2);
            foreach (var objId in A.Objetivos.Where(o => !A.Conseguidos.Contains(o)))
                if (Ruta(objId) is { } rutaObj && AlfaWars.Datos.MetasDeMapa.Proximo(AlfaWars.Datos.MetasDeMapa.DeRuta(rutaObj), ahora, TimeSpan.FromMinutes(60), prox, Calendario.Hecho) is { } mp
                    && (metaObjetivo is null || mp.o.InicioUtc - ahora < metaObjetivo.Value.Item6))
                    metaObjetivo = (Calendario.Nombre(mp.o.Fase, A.NombresEnIngles), mp.mapa, mp.nodo.Nombre, mp.faltan, rutaObj.Nombre, mp.o.InicioUtc - ahora);
        }
        // 2.4: los personajes que cumplen años hoy
        // (con el día UTC, como el resto del plan y su «hoy no»)
        // 2.7: el que estás jugando ya recibió su regalo: fuera (y no vuelve hoy aunque cambies de personaje)
        if (Estado.Jugador?.Personaje is { Length: > 0 } jugando && c?.Personajes.Any(p => p.Nombre == jugando && AlfaWars.Personajes.Cumpleanos.EsHoy(p.Creado, DateTime.UtcNow)) == true)
            _regaloRecibido.Add((Dia(DateTime.UtcNow), jugando));
        var cumples = c is null ? new List<(string, int, string)>() : c.Personajes.Where(p => AlfaWars.Personajes.Cumpleanos.EsHoy(p.Creado, DateTime.UtcNow)
                && !_regaloRecibido.Contains((Dia(DateTime.UtcNow), p.Nombre)))
            .Select(p => (AlfaWars.Datos.Privacidad.Texto(p.Nombre), AlfaWars.Personajes.Cumpleanos.Proximo(p.Creado.ToUniversalTime(), DateTime.UtcNow.Date).anos, p.Nombre)).ToList();
        // 2.3: el logro que da un punto de maestría y tienes más cerca (en una región que aún no terminaste)
        (int, string, int, int, string)? logroMaestria = null;
        if (c is not null && cat is not null && c.PermisosClave.Contains("progression")
            && AlfaWars.Datos.Maestrias.CasiParaElPlan(AlfaWars.Datos.Maestrias.LogrosDePuntos(cat, c.LogrosHechos, c.AvanceLogros), AlfaWars.Datos.Maestrias.Ultimo(c.Cuenta)) is { } lm)
            logroMaestria = (lm.logro.Logro.Id, lm.logro.Logro.Nombre, lm.logro.Hechos, lm.logro.Total, VentanaAlfa.NombreRegion(lm.region));
        // 2.2: una legendaria que ya te puedes comprar entera (con lo calculado; si aún no, se calcula para la próxima vuelta)
        (int, string, long)? legendaria = null;
        if (c is not null && !c.SinCartera)
        {
            if (VentanaAlfa.CercanasYa(c) is { } cercanas && AlfaWars.Datos.Armeria.ParaElPlan(cercanas, c.Oro, A.Objetivos) is { } lp)
                legendaria = (lp.Pieza.Id, lp.Pieza.Nombre, lp.Oro);
            if (!soloCalculadas) VentanaAlfa.PrepararCercanas(c);   // el panel encima del juego no calcula
        }
        return (new DatosPlan(c is not null, cat is not null, objetivo, paso, c?.BovedaDiaria, jefe, artesania, casi is { } k ? (k.Item2, k.Item3, k.Item4) : null, vender,
            c?.BovedaSemanal, faltaDia, faltaSemana, c?.BovedaEspecial)
        {
            ObjetivoId = objetivoId, LogroCasi = casi?.Item1, Favorito = favorito, Rutina = rutina, Pendientes = pendientes,
            DiasObjetivos = diasObjetivos, PorQueDias = porQue, Maestria = maestria, Legendaria = legendaria, LogroMaestria = logroMaestria, Cumpleanos = cumples, MetaObjetivo = metaObjetivo,
        }, faltan);
    }

    /// <summary>El plan: sin lo que quitaste hoy y, si elegiste cuánto tiempo tienes, lo que cabe.</summary>
    internal static List<Tarea> Tareas(long? vender, int maximo, out bool faltanNombres, out int quitadas, bool soloCalculadas = false)
    {
        var (d, f) = Datos(vender, soloCalculadas);
        faltanNombres = f;
        var hoy = Dia(DateTime.UtcNow);
        // Lo quitado otro día ya no cuenta (y se limpia)
        foreach (var k in A.PlanHoyNo.Where(x => x.Value != hoy).Select(x => x.Key).ToList()) A.PlanHoyNo.Remove(k);
        var fuera = A.PlanHoyNo.Keys.ToHashSet();
        var todas = PlanDeHoy.Calcular(d, 50);
        quitadas = todas.Count(t => t.Clave is { } c && fuera.Contains(c));
        return PlanDeHoy.Elegir(todas.Where(t => t.Clave is null || !fuera.Contains(t.Clave)).ToList(), maximo, A.PlanMinutos);
    }
}
