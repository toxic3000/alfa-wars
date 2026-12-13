using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Comercio;
using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Exploracion;
using AlfaWars.Guias;
using AlfaWars.Interfaz;
using AlfaWars.Juego;
using AlfaWars.Objetivos;
using Fase = AlfaWars.Eventos.Fase;
using Xunit;

namespace AlfaWars.Pruebas;

/// <summary>3.8: más precisa, comprobable en el juego y con mejor experiencia.</summary>
public class PruebasVersion380
{
    private static readonly DateTime T = new(2026, 12, 12, 20, 0, 0, DateTimeKind.Utc);
    private static EstadoJugador J(float x, float y, float alto = 0, uint mapa = 15, uint build = 0, byte montura = 0) =>
        new(1, mapa, 0, alto, 0, 0, 1, "Prueba", 1, false, false, x, y, 5, montura, Build: build);
    private static MapaInfo M(int id, int region) => new(id, "Mapa " + id, "Región", 1, 1, region, 1, 80, "Public");

    // ---------------- 2: expansiones ----------------

    [Theory]
    [InlineData(12, new[] { "HeartOfThorns" }, false)]
    [InlineData(12, new[] { "PathOfFire" }, true)]
    [InlineData(10, new[] { "PathOfFire" }, true)]      // Path of Fire incluye Heart of Thorns
    [InlineData(37, new[] { "PathOfFire" }, false)]
    [InlineData(37, new string[0], true)]               // no se sabe: no se esconde
    [InlineData(4, new[] { "HeartOfThorns" }, true)]    // juego básico
    public void No_se_manda_a_un_mapa_de_una_expansion_que_no_tienes(int region, string[] tuyas, bool entra) =>
        Assert.Equal(entra, Expansion.Tienes(Expansion.De(M(9999, region)), tuyas));

    // ---------------- 3: altura ----------------

    [Theory]
    [InlineData(0f, 30f, 40, "▲ 30 m más arriba")]
    [InlineData(50f, 30f, 40, "▼ 20 m más abajo")]
    [InlineData(0f, 3f, 10, "")]
    [InlineData(0f, 12f, 300, "")]                      // de lejos, una cuesta no dice nada
    public void La_flecha_dice_si_esta_mas_arriba_o_mas_abajo(float yo, float punto, double metros, string sale) => Assert.Equal(sale, Alturas.Texto(yo, punto, metros));

    [Fact]
    public void Sin_altura_sabida_solo_avisa_estando_encima()
    {
        Assert.Contains("otro piso", Alturas.Texto(0, null, 5));
        Assert.Equal("", Alturas.Texto(0, null, 60));
    }

    [Fact]
    public void La_altura_se_aprende_andando_y_no_volando()
    {
        Alturas.Olvidar();
        var p = new Punto(TipoPunto.Interes, 4242, "Cueva", 0, 0);
        Alturas.Anotar(15, p, 90, montura: 8);
        Assert.Null(Alturas.De(15, p));
        Alturas.Anotar(15, p, -12.34f, montura: 0);
        Assert.Equal(-12.3f, Alturas.De(15, p)!.Value, 1);
        Assert.Equal(7, Alturas.De(15, p with { Altura = 7 }));   // la oficial manda
    }

    // ---------------- 4: sitios de eventos ----------------

    private static Ocurrencia O(string grupo, string nombre) =>
        new(new Grupo(grupo, "Grupo", "Core Tyria", new() { [1] = new Fase(1, nombre, nombre, null) }, Array.Empty<(int, int)>(), Array.Empty<(int, int)>()), new Fase(1, nombre, nombre, "[&BLQAAAA=]"), T, 15);

    [Fact]
    public void El_sitio_que_fijas_tu_manda_sobre_el_oficial()
    {
        var o = O("core-wb", "The Shatterer");
        var oficial = EventosGuia.Sitio(o);
        Assert.NotNull(oficial); Assert.NotNull(oficial!.Value.punto.Altura);
        try
        {
            EventosGuia.Fijar(EventosGuia.ClaveSitio(o), oficial.Value.mapa, J(123, 456, 78));
            var mio = EventosGuia.Sitio(o)!.Value.punto;
            Assert.Equal((123f, 456f, 78f), (mio.X, mio.Y, mio.Altura!.Value));
        }
        finally { Estado.Ajustes.SitiosEventos.Clear(); }
    }

    [Fact]
    public void Todos_los_sitios_oficiales_son_de_un_evento_del_calendario()
    {
        using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Rutas.GuiasIncluidas, "eventos-sitios.json")));
        var claves = d.RootElement.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.Array).Select(p => p.Name).ToList();
        Assert.True(claves.Count >= 24, $"{claves.Count} sitios");
        var hay = Calendario.Proximos(T, 24).Select(EventosGuia.ClaveSitio).ToHashSet();
        Assert.Empty(claves.Where(c => !hay.Contains(c)));
    }

    // ---------------- 5, 6 y 18: ¿qué hago ahora? ----------------

    private static Cita Cita(string nombre, int en, int dura, int mapa) => new(O("core-wb", nombre) with { InicioUtc = T.AddMinutes(en), Minutos = dura }, mapa, "Mapa", new Punto(TipoPunto.Destino, 1, nombre, 0, 0));
    private static List<Idea> Ideas(Cita[] ev, Func<int, double>? viaje = null, RutaPosible[]? rutas = null, Dictionary<string, Medida>? t = null, Dictionary<string, DateTime>? no = null) =>
        QueHago.Ideas(30, T, ev, Array.Empty<string>(), null, "", rutas ?? Array.Empty<RutaPosible>(), Array.Empty<Tarea>(), viaje: viaje, tiempos: t, noInteresa: no);

    [Fact]
    public void Un_evento_que_acaba_antes_de_que_llegues_no_se_propone()
    {
        var ev = new[] { Cita("Cerca", -5, 8, 1), Cita("Lejos", -5, 8, 2) };
        var i = Ideas(ev, m => m == 2 ? 4 : 0);
        Assert.Contains(i, x => x.Titulo == "Cerca");
        Assert.DoesNotContain(i, x => x.Titulo == "Lejos");
    }

    [Fact]
    public void Gana_el_evento_al_que_si_llegas_a_tiempo()
    {
        var i = Ideas(new[] { Cita("Ya empezado", 0, 15, 2), Cita("En cinco", 5, 15, 2) }, _ => 4);
        Assert.Equal("En cinco", i[0].Titulo);
    }

    [Fact]
    public void Los_minutos_pasan_a_ser_los_tuyos_a_la_tercera_medida()
    {
        var t = new Dictionary<string, Medida>(); var r = new[] { new RutaPosible(TipoRuta.Todo, M(1, 4), 6, true) };
        for (int n = 0; n < 2; n++) Tiempos.Anotar(t, "ruta:Todo", 4, 8);
        Assert.False(Ideas(Array.Empty<Cita>(), rutas: r, t: t)[0].Medido);
        Tiempos.Anotar(t, "ruta:Todo", 4, 8);
        var i = Ideas(Array.Empty<Cita>(), rutas: r, t: t)[0];
        Assert.True(i.Medido); Assert.Equal(24, i.Minutos); Assert.Contains("tu media", i.Cuanto);
    }

    [Fact]
    public void El_cronometro_no_cuenta_el_primer_punto_ni_las_pausas()
    {
        var t = new Dictionary<string, Medida>(); var c = new Cronometro(t);
        Assert.False(c.Punto("1|Todo", "ruta:Todo", T));
        Assert.True(c.Punto("1|Todo", "ruta:Todo", T.AddMinutes(2)));
        Assert.False(c.Punto("1|Todo", "ruta:Todo", T.AddMinutes(32)));   // media hora: te fuiste a cenar
        c.Pausa();
        Assert.False(c.Punto("1|Todo", "ruta:Todo", T.AddMinutes(33)));
        Assert.Equal((1, 2.0), (t["ruta:Todo"].Veces, t["ruta:Todo"].Media));
    }

    [Fact]
    public void No_me_interesa_dura_treinta_dias()
    {
        var ev = new[] { Cita("Jefe", 2, 15, 1) };
        var clave = QueHago.ClaveNo(Ideas(ev)[0]);
        Assert.Empty(Ideas(ev, no: new() { [clave] = T.AddDays(-29) }));
        Assert.Single(Ideas(ev, no: new() { [clave] = T.AddDays(-31) }));
    }

    [Fact]
    public void Los_gustos_viejos_pesan_cada_vez_menos()
    {
        var d = new Dictionary<string, int> { ["evento"] = 8, ["plan"] = 1 };
        Assert.Equal(T.AddDays(-5), QueHago.Envejecer(T.AddDays(-65), T, d));
        Assert.Equal(2, d["evento"]); Assert.False(d.ContainsKey("plan"));
    }

    // ---------------- 7: farmeo ----------------

    [Fact]
    public void Lo_comprado_en_el_bazar_no_es_farmeo()
    {
        var a = Farmeo.Calcular(inicio: 100, tienes: 350, faltaban: 500, vueltas: 2, estimado: 30, bazar: 200);
        Assert.Equal((50, 250, 25, true, 200), (a.Ganado, a.Faltan, a.PorVuelta, a.Medido, a.Comprado));
    }

    [Fact]
    public void Con_la_ultima_vuelta_sin_verse_se_usa_la_media_de_antes()
    {
        var a = Farmeo.Calcular(100, 150, 500, 2, 30, esperando: true, anterior: 50);
        Assert.Equal(50, a.PorVuelta);
        Assert.False(Farmeo.Calcular(100, 100, 500, 1, 30, esperando: true).Medido);
    }

    [Fact]
    public void Las_compras_cuentan_desde_que_empiezas()
    {
        var h = new[] { new Transaccion(7, 1, 10, T.AddHours(-2), true), new Transaccion(7, 1, 20, T.AddHours(1), true), new Transaccion(8, 1, 99, T.AddHours(1), true) };
        var o = new[] { new Orden(7, 1, 5, T.AddHours(1), false), new Orden(7, 1, 50, T.AddHours(-3), false) };
        Assert.Equal(15, Farmeo.PorElBazar(7, T, h, o));
    }

    // ---------------- 8 y 9: oro ----------------

    [Fact]
    public void El_oro_por_hora_sale_a_los_quince_minutos()
    {
        Balance B(int min) => new(TimeSpan.FromMinutes(min), 10000, 0, 0, new(), new());
        Assert.Null(B(14).PorHora); Assert.Equal(40000, B(15).PorHora);
    }

    [Theory]
    [InlineData(4, null)]
    [InlineData(6, true)]
    [InlineData(20, false)]
    public void La_sesion_se_cierra_con_la_lectura_que_ya_lo_ve(int min, bool? vale) => Assert.Equal(vale, Sesiones.EsLaFinal(T, T.AddMinutes(min)));

    [Fact]
    public void Si_sigues_jugando_la_sesion_terminada_no_se_corrige()
    {
        Assert.True(Sesiones.SiguioJugando(T, T.AddMinutes(5), jugando: true));
        Assert.False(Sesiones.SiguioJugando(T, T.AddMinutes(5), jugando: false));
        Assert.False(Sesiones.SiguioJugando(T, T.AddMinutes(1), jugando: true));
    }

    [Fact]
    public void Una_venta_grande_recorre_las_ofertas()
    {
        var o = new List<(int, int)> { (100, 10), (50, 90), (10, 1000) };
        Assert.Equal((850, 10), Bazar.VenderYa(o, 10));
        Assert.Equal(100, Bazar.VenderYa(o, 100).vendidos);
        Assert.InRange(Bazar.VenderYa(o, 100).neto, 4670, 4675);   // (1000 + 4500) × 0,85
        Assert.Equal(1100, Bazar.VenderYa(o, 5000).vendidos);      // no hay quien compre más
    }

    // ---------------- 10: origen ----------------

    [Fact]
    public void Cada_origen_tiene_su_explicacion()
    {
        var todos = Enum.GetValues<Origen>();
        Assert.Equal(todos.Length, todos.Select(o => MarcaOrigen.De(o).nombre).Distinct().Count());
        Assert.Contains("12/12 20:00", MarcaOrigen.Ayuda(Origen.Cuenta, T));
    }

    // ---------------- 11: grabar y repetir ----------------

    [Fact]
    public void Una_partida_se_graba_sin_nombre_y_se_repite_igual()
    {
        var g = new Grabadora(); var p = new Punto(TipoPunto.Vista, 5, "Mirador", 1000, 1000);
        g.Empezar(T);
        for (int i = 0; i < 20; i++)
        {
            var j = J(900 + i, 1000);
            var (metros, ang) = Mapas.Rumbo(j, p);
            g.Apuntar(j, new PasoGuia(EstadoGuia.Ir, "", p.Tipo, "Mirador", "", metros, ang, "", 0, null), p, T.AddSeconds(i));
        }
        var archivo = g.Archivo!; g.Parar();
        var texto = File.ReadAllText(archivo);
        Assert.DoesNotContain("Prueba", texto);   // el nombre del personaje
        var l = Grabadora.Leer(File.ReadAllLines(archivo).Append("{cortada"));
        Assert.Equal(20, l.Count);
        var r = Grabadora.Repasar(l);
        Assert.Equal((20, 0), (r.ConFlecha, r.Distintas));
        Assert.InRange(r.Metros, 11, 12);
        File.Delete(archivo);
    }

    [Fact]
    public void Repetir_ve_una_flecha_que_ya_no_apunta_igual()
    {
        var m = new Muestra(0, 15, 0, 0, 0, 0, 1, 0, false, false, "Ir", "1:1", "X", 100, 0, 61, 200);
        Assert.Equal(1, Grabadora.Repasar(new[] { m }).Distintas);
    }

    // ---------------- 12: prueba guiada ----------------

    [Fact]
    public void La_prueba_guiada_recuerda_lo_respondido_en_esta_version()
    {
        var a = new Progreso(); var p = PruebaGuiada.Siguiente(a, "3.8.0")!;
        PruebaGuiada.Responder(a, p, false, "3.8.0");
        Assert.NotEqual(p.Id, PruebaGuiada.Siguiente(a, "3.8.0")!.Id);
        Assert.Equal((0, 1), (PruebaGuiada.Cuenta(a, "3.8.0").bien, PruebaGuiada.Cuenta(a, "3.8.0").mal.Count));
        Assert.Equal(p.Id, PruebaGuiada.Siguiente(a, "3.9.0")!.Id);   // en otra versión, otra vez
        Assert.Equal(PruebaGuiada.Pasos.Length, PruebaGuiada.Pasos.Select(x => x.Id).Distinct().Count());
    }

    [Fact]
    public void El_paso_de_andar_se_marca_solo()
    {
        var auto = PruebaGuiada.Pasos.First(p => p.Id == "teclado").Auto!;
        var antes = new Comprobar(J(0, 0), null, false, true);
        Assert.False(auto(antes with { J = J(5, 0) }, antes));
        Assert.True(auto(antes with { J = J(40, 0) }, antes));
        Assert.False(auto(antes with { J = J(40, 0), Teclado = false }, antes));
    }

    // ---------------- 13: datos que se corrigen ----------------

    [Fact]
    public void El_indice_de_datos_esta_al_dia()
    {
        var i = DatosNuevos.Leer(File.ReadAllText(Path.Combine(Rutas.GuiasIncluidas, DatosNuevos.NombreIndice)))!;
        Assert.Equal(DatosNuevos.Permitidos.OrderBy(x => x), i.Archivos.Keys.OrderBy(x => x));
        foreach (var (n, h) in i.Archivos)
            Assert.True(DatosNuevos.Huella(File.ReadAllBytes(Path.Combine(Rutas.GuiasIncluidas, n))) == h, $"{n} cambió: pasa tools/indice_datos.py");
    }

    private sealed class Falso(Func<string, byte[]?> de) : HttpMessageHandler
    {
        public List<string> Pedidos { get; } = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
        {
            var n = r.RequestUri!.Segments[^1]; Pedidos.Add(n);
            return Task.FromResult(de(n) is { } b ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(b) } : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    [Fact]
    public async Task Los_datos_corregidos_se_comprueban_antes_de_usarse()
    {
        var incluido = File.ReadAllBytes(Path.Combine(Rutas.GuiasIncluidas, "farmeo.json"));
        var nuevo = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(incluido).TrimEnd() + "\n\n ");
        var indice = DatosNuevos.Leer(File.ReadAllText(Path.Combine(Rutas.GuiasIncluidas, DatosNuevos.NombreIndice)))!;
        byte[] Indice(string huella, string fecha) => JsonSerializer.SerializeToUtf8Bytes(new IndiceDatos(1, fecha, new(indice.Archivos) { ["farmeo.json"] = huella, ["../malo.json"] = "x" }));
        var carpeta = Path.Combine(Rutas.Datos, "datos-nuevos");
        try
        {
            // La huella no cuadra: no se usa
            Assert.Null(await DatosNuevos.Buscar(new Falso(n => n == DatosNuevos.NombreIndice ? Indice("0000", "2099-01-01") : nuevo)));
            DatosNuevos.Olvidar(); Assert.Null(DatosNuevos.Ruta("farmeo.json"));
            // Más viejo que el incluido: ni se baja
            Assert.Equal(0, await DatosNuevos.Buscar(new Falso(n => n == DatosNuevos.NombreIndice ? Indice(DatosNuevos.Huella(nuevo), "2020-01-01") : nuevo)));
            // Bueno: solo se baja lo que cambió
            var h = new Falso(n => n == DatosNuevos.NombreIndice ? Indice(DatosNuevos.Huella(nuevo), "2099-01-01") : nuevo);
            Assert.Equal(1, await DatosNuevos.Buscar(h));
            Assert.Equal(new[] { DatosNuevos.NombreIndice, "farmeo.json" }, h.Pedidos);
            DatosNuevos.Olvidar();
            Assert.Equal(Path.Combine(carpeta, "farmeo.json"), Rutas.Contenido("farmeo.json"));
            Assert.Equal(("2099-01-01", true), DatosNuevos.EnUso());
            // Alguien lo toca: vuelve el incluido
            File.AppendAllText(Path.Combine(carpeta, "farmeo.json"), "x"); DatosNuevos.Olvidar();
            Assert.Equal(Path.Combine(Rutas.GuiasIncluidas, "farmeo.json"), Rutas.Contenido("farmeo.json"));
        }
        finally { if (Directory.Exists(carpeta)) Directory.Delete(carpeta, true); DatosNuevos.Olvidar(); }
    }

    [Fact]
    public void Un_archivo_a_medias_o_de_otra_forma_no_vale()
    {
        byte[] B(string s) => Encoding.UTF8.GetBytes(s); string H(string s) => DatosNuevos.Huella(B(s));
        Assert.Null(DatosNuevos.Fallo(B("[1,2,3]"), H("[1,2,3]"), B("[1,2]")));
        Assert.Contains("medias", DatosNuevos.Fallo(B("[1]"), H("[1]"), B("[1,2,3]")));
        Assert.Contains("forma", DatosNuevos.Fallo(B("{}"), H("{}"), B("[1]")));
        Assert.Contains("leer", DatosNuevos.Fallo(B("[1"), H("[1"), B("[1]")));
        Assert.Equal(H("a\nb"), H("a\r\nb"));
    }

    // ---------------- 14: parche ----------------

    [Fact]
    public void Un_parche_avisa_una_vez()
    {
        var a = new Progreso();
        Assert.False(Parche.Mira(a, 0, T));       // el juego aún no lo dice
        Assert.False(Parche.Mira(a, 100, T));     // la primera vez no es un parche
        Assert.True(Parche.Mira(a, 101, T));
        Assert.False(Parche.Mira(a, 101, T.AddDays(1)));
        Assert.NotNull(Parche.QueRevisar(a, "2026-12-01"));
        Assert.Null(Parche.QueRevisar(a, "2026-12-13"));   // los datos ya son de después
    }

    // ---------------- 17: mientras esperas ----------------

    [Fact]
    public void Mientras_esperas_solo_lo_que_da_tiempo()
    {
        var cerca = new Punto(TipoPunto.Interes, 1, "Cerca", 100, 0); var lejos = new Punto(TipoPunto.Vista, 2, "Lejos", 5000, 0);
        Assert.Equal("Cerca", Espera.Mejor(J(0, 0), new[] { lejos, cerca }, 8)!.Value.punto.Nombre);
        Assert.Null(Espera.Mejor(J(0, 0), new[] { lejos }, 8));
        Assert.Null(Espera.Mejor(J(0, 0), new[] { cerca }, 4));
        Assert.True(Espera.Volver(480, 3)); Assert.False(Espera.Volver(480, 6));
    }

    // ---------------- 19: resumen de la partida ----------------

    [Fact]
    public void La_partida_se_cierra_y_cuenta_el_oro_con_la_lectura_de_despues()
    {
        var a = new Progreso();
        DatosCuenta C(long oro, DateTime utc) => new() { Cartera = { (1, (int)oro) }, Fecha = utc.ToLocalTime() };
        Partidas.Jugando(a, T);
        Partidas.Cuenta(a, C(1000, T), new Dictionary<string, double> { ["Meta"] = 0.5 });
        for (int m = 1; m <= 30; m++) Partidas.Jugando(a, T.AddMinutes(m));
        Assert.False(Partidas.SinJuego(a, T.AddMinutes(32)));    // un cambio de personaje no la corta
        Assert.True(Partidas.SinJuego(a, T.AddMinutes(36)));
        Assert.False(Partidas.Cuenta(a, C(1500, T.AddMinutes(32)), new Dictionary<string, double>()));   // la API aún no lo ve todo
        Assert.True(Partidas.Cuenta(a, C(3000, T.AddMinutes(36)), new Dictionary<string, double> { ["Meta"] = 0.6 }));
        var p = a.UltimaPartida!;
        Assert.Equal(TimeSpan.FromMinutes(30), p.Duracion);
        var r = string.Join("\n", Partidas.Resumen(p));
        Assert.Contains("+", r); Assert.Contains("del 50 % al 60 %", r);
    }

    [Fact]
    public void Abrir_y_cerrar_el_juego_no_deja_resumen()
    {
        var a = new Progreso();
        Partidas.Jugando(a, T); Partidas.Jugando(a, T.AddMinutes(2));
        Assert.False(Partidas.SinJuego(a, T.AddMinutes(10)));
        Assert.Null(a.UltimaPartida);
    }

    // ---------------- 20: ¿atascado? ----------------

    private static int Avisos(Func<int, (double metros, float x)> en, int segundos, bool pausa = false)
    {
        var a = new Atasco(); int n = 0;
        for (int s = 0; s <= segundos; s++) { var (m, x) = en(s); if (a.Mira("p", m, x, 0, T.AddSeconds(s), pausa)) n++; }
        return n;
    }

    [Fact]
    public void Atascado_se_avisa_una_vez_y_solo_si_te_mueves_sin_acercarte()
    {
        Assert.Equal(1, Avisos(s => (60 + s % 5, s % 20), 400));          // dando vueltas cerca
        Assert.Equal(0, Avisos(s => (60, 5), 400));                       // parado
        Assert.Equal(0, Avisos(s => (2000 - s * 3, s * 5), 400));         // avanzando
        Assert.Equal(0, Avisos(s => (60 + s % 5, s % 20), 400, pausa: true));
    }

    [Fact]
    public void El_otro_camino_no_es_el_punto_de_ruta_que_ya_te_propuso()
    {
        Punto W(int id, float x) => new(TipoPunto.PuntoRuta, id, "W" + id, x, 0, 0, "[&BLQAAAA=]");
        var ps = new[] { W(1, 10), W(2, 50), W(3, 500) }; var d = new Punto(TipoPunto.Vista, 9, "V", 0, 0);
        Assert.Equal("W2", Atasco.OtroPuntoDeRuta(ps, d, ps[0])!.Nombre);
        Assert.Equal("W2", Atasco.OtroPuntoDeRuta(ps, d, null)!.Nombre);
    }
}
