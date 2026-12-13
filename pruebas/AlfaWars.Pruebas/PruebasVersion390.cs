using System.IO;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Exploracion;
using AlfaWars.Guias;
using AlfaWars.Juego;
using AlfaWars.Objetivos;
using Fase = AlfaWars.Eventos.Fase;
using Xunit;

namespace AlfaWars.Pruebas;

/// <summary>3.9: el plan de una hora sale, «¿Qué hago ahora?» mira tu meta y lo que juegas, el viaje cuenta lo que andas, tus rutas y tu semana.</summary>
public class PruebasVersion390
{
    private static readonly DateTime T = new(2026, 12, 14, 20, 0, 0, DateTimeKind.Utc);
    private static readonly MapaInfo Mapa = new(15, "Valle de la Reina", "Kryta", 1, 1, 4, 1, 15, "Public");
    private static readonly MapaInfo Otro = new(28, "Llanuras de Ashford", "Ascalon", 1, 1, 4, 1, 15, "Public");

    private static Cita Cita(string grupo, string nombre, int enMinutos, int dura = 15)
    {
        var f = new Fase(1, nombre, nombre, null);
        var g = new Grupo(grupo, "Grupo", "Core Tyria", new() { [1] = f }, Array.Empty<(int, int)>(), Array.Empty<(int, int)>());
        return new(new Ocurrencia(g, f, T.AddMinutes(enMinutos), dura), 15, Mapa.Nombre, new Punto(TipoPunto.Destino, 1, nombre, 0, 0));
    }

    private static List<Idea> Ideas(int min, Cita[]? ev = null, RutaPosible[]? rutas = null, Mision? mision = null,
        Dictionary<string, ParaMeta>? meta = null, FarmeoPosible[]? farmeos = null, string[]? juegas = null, Func<Cita, double>? viajeEvento = null) =>
        QueHago.Ideas(min, T, ev ?? Array.Empty<Cita>(), Array.Empty<string>(), mision, "", rutas ?? Array.Empty<RutaPosible>(), Array.Empty<Tarea>(),
            metaEventos: meta, farmeos: farmeos, juegas: juegas, viajeEvento: viajeEvento);

    private static Mision Mision() => new(1, "Mi historia", 10, "Personal", "", 1, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<int>(), Array.Empty<Parada>());

    // ---------------- 1: el plan de una hora ----------------

    [Theory]
    [InlineData(12)]
    [InlineData(20)]
    [InlineData(9)]
    public void Con_una_ruta_larga_el_plan_de_una_hora_sale_con_mas_de_una_cosa(int quedan)
    {
        var ideas = Ideas(60, rutas: new[] { new RutaPosible(TipoRuta.Heroe, Mapa, quedan, true) }, mision: Mision());
        var plan = QueHago.Plan(ideas, 60);
        Assert.Equal(2, plan.Count);   // antes: la ruta llenaba la hora y el plan era una sola cosa (no salía)
        Assert.True(plan.Sum(i => i.Minutos) <= 60);
        Assert.NotNull(plan[0].Mision);
        var ruta = plan[1];
        Assert.True(ruta.Partes >= 1 && ruta.Partes <= quedan);
        Assert.Contains(ruta.Partes.ToString(), ruta.Titulo);   // el título dice los puntos de ese trozo
    }

    [Fact]
    public void El_plan_estira_la_ruta_con_lo_que_sobra()
    {
        var ideas = Ideas(60, new[] { Cita("core-wb", "The Shatterer", 5) }, new[] { new RutaPosible(TipoRuta.Heroe, Mapa, 20, true) });
        var plan = QueHago.Plan(ideas, 60);
        Assert.Equal(2, plan.Count);
        Assert.NotNull(plan[0].Evento);
        Assert.True(plan.Sum(i => i.Minutos) >= 50, $"El plan ocupa {plan.Sum(i => i.Minutos)} min de 60");
        Assert.True(plan.Sum(i => i.Minutos) <= 60);
    }

    [Fact]
    public void Con_partes_cambia_el_titulo_y_los_minutos()
    {
        var i = Ideas(60, rutas: new[] { new RutaPosible(TipoRuta.Todo, Mapa, 40, true) }).Single();
        var tres = QueHago.ConPartes(i, 3);
        Assert.Equal(3, tres.Partes);
        Assert.Contains("3 de los 40", tres.Porque);
        Assert.True(tres.Minutos < i.Minutos);
        Assert.Equal(40, QueHago.ConPartes(i, 99).Partes);   // no más de los que quedan
    }

    // ---------------- 2: tu meta ----------------

    [Fact]
    public void Un_evento_que_da_lo_que_le_falta_a_tu_meta_va_primero()
    {
        var jefe = Cita("core-wb", "Jefe X", 5);
        var meta = Cita("mapa-x", "Defensa del fuerte", 5);
        var sin = Ideas(30, new[] { jefe, meta });
        Assert.Equal("Jefe X", sin[0].Titulo);
        var con = Ideas(30, new[] { jefe, meta }, meta: new() { [meta.O.Clave] = new ParaMeta("Mi legendaria", "Trébol", 12) });
        Assert.Equal("Defensa del fuerte", con[0].Titulo);
        Assert.Contains("Mi legendaria", con[0].Porque);
        Assert.Contains("12 × Trébol", con[0].Porque);
    }

    private static FarmeoPosible Farmeo(bool enMarcha = false, int faltan = 50) =>
        new(19700, "Mineral de mithril", new Farmeo.Opcion(new Farmeo.Ruta("mithril", "Vuelta del mithril", 28, "[&BAAA]", 100, 200, 10, "minas"), 10), faltan, "Mi legendaria", enMarcha);

    [Fact]
    public void Farmear_lo_que_le_falta_a_tu_meta_es_una_idea_con_flechas()
    {
        var i = Ideas(30, farmeos: new[] { Farmeo() }).Single();
        Assert.True(i.ConFlechas);
        Assert.Equal(19700, i.Farmeo!.Value.objeto);
        Assert.Contains("Mi legendaria", i.Porque);
        Assert.True(i.Minutos <= 30);
        Assert.InRange(i.Partes, 1, 5);   // 50 que faltan, 10 por vuelta: 5 vueltas como mucho
    }

    [Fact]
    public void El_farmeo_que_ya_sigues_va_por_delante_de_una_ruta()
    {
        var l = Ideas(30, rutas: new[] { new RutaPosible(TipoRuta.Heroe, Mapa, 3, true) }, farmeos: new[] { Farmeo(enMarcha: true) });
        Assert.NotNull(l[0].Farmeo);
    }

    // ---------------- 3: lo que juegas ----------------

    [Fact]
    public void Sin_mundo_abierto_no_propone_jefes_ni_rutas_y_si_lo_que_juegas()
    {
        var ev = new[] { Cita("core-wb", "The Shatterer", 5) };
        var rutas = new[] { new RutaPosible(TipoRuta.Heroe, Mapa, 3, true) };
        var l = Ideas(30, ev, rutas, juegas: new[] { "mcm", "grupo" });
        Assert.DoesNotContain(l, i => i.Evento is not null || i.Ruta is not null);
        Assert.Contains(l, i => i.Accion == "hoy:MUNDO CONTRA MUNDO");
        Assert.Contains(l, i => i.Accion == "hoy:FRACTALES DE HOY");
        // lo que pide tu meta, sí
        var meta = Ideas(30, ev, rutas, meta: new() { [ev[0].O.Clave] = new ParaMeta("Meta", "Algo", 1) }, juegas: new[] { "mcm" });
        Assert.Contains(meta, i => i.Evento is not null);
        // sin contestar «¿Qué juegas?», todo vale
        Assert.Contains(Ideas(30, ev, rutas), i => i.Evento is not null);
    }

    // ---------------- 4: el viaje ----------------

    [Fact]
    public void En_el_mismo_mapa_el_viaje_es_lo_que_se_anda()
    {
        var j = new EstadoJugador(1, 15, 0, 0, 0, 0, 1, "Prueba", 1, false, false, 0, 0, 5, 0);
        double metros = 1200 / EstadoJugador.MetrosPorUnidad;
        Assert.InRange(Llegar.Minutos(j, 15, (float)metros, 0, null, 3, 400), 3.4, 3.6);   // 1200 m a 400 m/min, y medio minuto
        Assert.InRange(Llegar.Minutos(j, 15, 10, 0, null, 3, 400), 0.5, 0.6);
    }

    [Fact]
    public void A_otro_mapa_cuenta_lo_que_se_anda_desde_el_punto_de_ruta()
    {
        var j = new EstadoJugador(1, 15, 0, 0, 0, 0, 1, "Prueba", 1, false, false, 0, 0, 5, 0);
        float lejos = (float)(800 / EstadoJugador.MetrosPorUnidad);
        var puntos = new[] { new Punto(TipoPunto.PuntoRuta, 1, "WP", 0, 0), new Punto(TipoPunto.Vista, 2, "Vista", lejos, 0) };
        Assert.InRange(Llegar.Minutos(j, 28, lejos, 0, puntos, 3, 400), 4.9, 5.1);   // 3 de viaje y 800 m desde el WP
        Assert.InRange(Llegar.Minutos(null, 28, 0, 0, puntos, 3, 400), 5.9, 6.1);    // juego cerrado: +3
    }

    [Fact]
    public void Un_evento_lejos_del_punto_de_ruta_ya_no_se_propone_si_no_llegas()
    {
        var ev = Cita("mapa-x", "Defensa", 0, dura: 6);
        Assert.Single(Ideas(30, new[] { ev }, viajeEvento: _ => 1));
        Assert.Empty(Ideas(30, new[] { ev }, viajeEvento: _ => 6));   // se acaba antes de que llegues
    }

    [Fact]
    public void El_velocimetro_mide_moviendote_y_no_al_viajar()
    {
        var v = new Velocimetro();
        double? medida = null;
        float paso = (float)(5 / EstadoJugador.MetrosPorUnidad);   // 5 m cada medio segundo = 600 m/min
        for (int i = 0; i <= 41; i++) medida ??= v.Mira(15, i * paso, 0, false, T.AddMilliseconds(500 * i));
        Assert.NotNull(medida);
        Assert.InRange(medida!.Value, 580, 620);
        // un salto (punto de ruta) empieza de nuevo
        var w = new Velocimetro();
        double? otra = null;
        for (int i = 0; i <= 41; i++) otra ??= w.Mira(15, i == 20 ? 99999 : i * paso, 0, false, T.AddMilliseconds(500 * i));
        Assert.Null(otra);
        // en combate no cuenta
        var c = new Velocimetro();
        double? combate = null;
        for (int i = 0; i <= 41; i++) combate ??= c.Mira(15, i * paso, 0, true, T.AddMilliseconds(500 * i));
        Assert.Null(combate);
    }

    [Fact]
    public void Esperar_un_evento_usa_tu_velocidad()
    {
        Assert.True(Espera.Volver(1200, 4));          // a pie (240 m/min), 1200 m son 5 min: ya toca volver
        Assert.False(Espera.Volver(1200, 4, 600));    // en montura (600 m/min) son 2 min: aún no
    }

    // ---------------- 5: arreglos pequeños ----------------

    private static DatosCuenta C(long oro, DateTime utc, string cuenta = "Uno.1234") => new() { Cuenta = cuenta, Cartera = { (1, (int)oro) }, Fecha = utc.ToLocalTime() };

    [Fact]
    public void Con_otra_cuenta_el_oro_no_se_mezcla()
    {
        var a = new Progreso();
        Partidas.Jugando(a, T);
        Partidas.Cuenta(a, C(1000, T), new Dictionary<string, double>());
        for (int m = 1; m <= 30; m++) Partidas.Jugando(a, T.AddMinutes(m));
        Assert.True(Partidas.SinJuego(a, T.AddMinutes(36)));
        Assert.True(Partidas.Cuenta(a, C(90000, T.AddMinutes(36), "Otra.5678"), new Dictionary<string, double>()));
        Assert.DoesNotContain(Partidas.Resumen(a.UltimaPartida!), l => l.Contains("Oro"));
        Assert.DoesNotContain("Uno", a.UltimaPartida!.Cuenta);   // no se guarda el nombre de la cuenta
    }

    [Fact]
    public void La_mision_se_mide_hasta_que_sales_de_ella_y_no_hasta_que_lo_ve_la_api()
    {
        var t = new Dictionary<string, Medida>();
        var c = new Cronometro(t);
        c.Mapa(15, T);
        c.EmpiezaMision(7, T);
        c.Mapa(900, T.AddMinutes(1));    // entras en la instancia
        c.Mapa(15, T.AddMinutes(20));    // y sales al acabar
        Assert.True(c.MisionHecha(new HashSet<int> { 7 }, T.AddMinutes(26)));   // la API lo ve 6 min después
        Assert.InRange(t["mision"].Media, 19.9, 20.1);
    }

    [Fact]
    public void El_horario_de_eventos_mas_nuevo_gana()
    {
        var dir = Path.Combine(Path.GetTempPath(), "aw39-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string g = Path.Combine(dir, "g.json"), i = Path.Combine(dir, "i.json");
            File.WriteAllText(g, "{}"); File.WriteAllText(i, "{}");
            File.SetLastWriteTimeUtc(g, T.AddDays(-10)); File.SetLastWriteTimeUtc(i, T);
            Assert.Equal(i, Calendario.Orden(g, i)[0]);   // la app trae uno más nuevo que el guardado
            File.SetLastWriteTimeUtc(g, T.AddDays(1));
            Assert.Equal(g, Calendario.Orden(g, i)[0]);
        }
        finally { Directory.Delete(dir, true); }
    }

    // ---------------- 7: tus rutas ----------------

    private static Muestra Mu(int t, uint mapa, double metrosX, bool mapaAbierto = false) =>
        new(t, mapa, (float)(metrosX / EstadoJugador.MetrosPorUnidad), 0, 0, 0, 1, 0, false, mapaAbierto);

    [Fact]
    public void Una_grabacion_se_convierte_en_paradas()
    {
        // 1 km andando en el mapa 15 (5 m cada medio segundo), un viaje al 28 y 300 m allí
        var l = new List<Muestra>();
        for (int i = 0; i <= 200; i++) l.Add(Mu(i * 500, 15, i * 5));
        l.Add(Mu(101000, 28, 5000));
        for (int i = 1; i <= 60; i++) l.Add(Mu(101000 + i * 500, 28, 5000 + i * 5));
        var r = MisRutas.De(l, T, id => (int)id)!;
        Assert.Equal(15, r.Paradas[0].Mapa);
        Assert.Equal(28, r.Paradas[^1].Mapa);
        Assert.InRange(r.Paradas.Count(p => p.Mapa == 15), 6, 8);   // salida y una cada 150 m
        Assert.Contains(r.Paradas, p => p.Mapa == 28 && Math.Abs(p.X * EstadoJugador.MetrosPorUnidad - 5000) < 1);   // donde apareces
        Assert.Equal(2, r.Minutos);
    }

    [Fact]
    public void Una_ruta_larga_no_pasa_de_60_paradas_y_el_mapa_abierto_no_cuenta()
    {
        var l = new List<Muestra>();
        for (int i = 0; i <= 4000; i++) l.Add(Mu(i * 500, 15, i * 5, mapaAbierto: i % 3 == 0 && i > 0 && i < 4000));
        var p = MisRutas.Paradas(l, id => (int)id);
        Assert.InRange(p.Count, 50, MisRutas.MaxParadas);
        Assert.Null(MisRutas.De(new List<Muestra> { Mu(0, 15, 0) }, T, id => (int)id));   // sin recorrido, no hay ruta
    }

    [Fact]
    public void Se_guardan_veinte_rutas_como_mucho_y_el_farmeo_encuentra_la_tuya()
    {
        var lista = new List<RutaMia>();
        for (int i = 0; i < 25; i++) MisRutas.Guardar(lista, new RutaMia { Nombre = "R" + i, Paradas = { new(15, 0, 0), new(15, 100, 0) } });
        Assert.Equal(MisRutas.Maximo, lista.Count);
        Assert.Equal("R24", lista[0].Nombre);
        Assert.Equal("R24", MisRutas.Cerca(lista, 15, 50, 50)!.Nombre);
        Assert.Null(MisRutas.Cerca(lista, 15, 5000, 0));
        Assert.Null(MisRutas.Cerca(lista, 28, 0, 0));
    }

    // ---------------- 8: tu semana ----------------

    private static Partida P(DateTime inicio, int minutos, long? oro0 = null, long? oro1 = null, params string[] mapas) => new()
    {
        Inicio = inicio, UltimaVez = inicio.AddMinutes(minutos), Fin = inicio.AddMinutes(minutos), Oro0 = oro0, Oro1 = oro1, Completa = true, Mapas = mapas.ToList(), Puntos = 3,
    };

    [Fact]
    public void Las_partidas_se_guardan_y_las_viejas_se_olvidan()
    {
        var a = new Progreso();
        Partidas.Archivar(a, P(T.AddDays(-40), 60), T);
        Partidas.Archivar(a, P(T.AddDays(-2), 60), T);
        Partidas.Archivar(a, P(T.AddDays(-2), 60), T);   // la misma, una vez
        Partidas.Archivar(a, P(T.AddDays(-1), 2), T);    // muy corta
        Assert.Single(a.Partidas);
        // al empezar otra, la anterior pasa al historial
        a.UltimaPartida = P(T.AddDays(-1), 90);
        Partidas.Jugando(a, T);
        Assert.Equal(2, a.Partidas.Count);
    }

    [Fact]
    public void Tu_semana_suma_horas_oro_y_dice_la_que_mejor_pago()
    {
        var a = new Progreso();
        Partidas.Archivar(a, P(T.AddDays(-9), 600, 0, 9_000_000), T);   // fuera de la semana
        Partidas.Archivar(a, P(T.AddDays(-3), 120, 10_000, 30_000, "Valle de la Reina"), T);
        Partidas.Archivar(a, P(T.AddDays(-2), 60, 30_000, 70_000, "Bosque de Caledon"), T);
        a.UltimaPartida = P(T.AddDays(-1), 30);
        var s = string.Join("\n", Partidas.Semana(a, T));
        Assert.Contains("3 partidas · 3 h 30 min", s);
        Assert.Contains("+" + GeneradorRuta.Moneda(60_000), s);   // 2 + 4 de oro (la de hace 9 días no cuenta)
        Assert.Contains("de 2 de 3 partidas", s);      // la última no tiene oro
        Assert.Contains("Bosque de Caledon", s);       // 40 en una hora paga mejor que 20 en dos
        Assert.Contains("9 puntos", s);
    }

    [Fact]
    public void Sin_partidas_no_hay_semana() => Assert.Empty(Partidas.Semana(new Progreso(), T));
}
