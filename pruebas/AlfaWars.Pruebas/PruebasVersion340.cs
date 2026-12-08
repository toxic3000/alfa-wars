using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Exploracion;
using Xunit;

namespace AlfaWars.Pruebas;

/// <summary>3.4: abrir sin esperas, «¿Qué hago ahora?» y las flechas hasta los eventos.</summary>
public class PruebasVersion340
{
    private static readonly DateTime T = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private static readonly MapaInfo Mapa = new(15, "Valle de la Reina", "Kryta", 1, 1, 4, 1, 15, "Public");

    private static Cita Cita(string grupo, string nombre, int enMinutos, int dura = 15)
    {
        var f = new Fase(1, nombre, nombre, null);
        var g = new Grupo(grupo, "Grupo", "Core Tyria", new() { [1] = f }, Array.Empty<(int, int)>(), Array.Empty<(int, int)>());
        return new(new Ocurrencia(g, f, T.AddMinutes(enMinutos), dura), 15, Mapa.Nombre, new Punto(TipoPunto.Destino, 1, nombre, 0, 0));
    }

    private static List<Idea> Ideas(int min, Cita[]? ev = null, string[]? fav = null, RutaPosible[]? rutas = null, Tarea[]? tareas = null) =>
        QueHago.Ideas(min, T, ev ?? Array.Empty<Cita>(), fav ?? Array.Empty<string>(), null, "", rutas ?? Array.Empty<RutaPosible>(), tareas ?? Array.Empty<Tarea>());

    [Fact]
    public void Enciclopedia_incluida_se_lee_entera()
    {
        // Sin ella (quien compila del repositorio) la app la descarga al abrir, como antes
        if (typeof(Catalogo).Assembly.GetManifestResourceInfo(Catalogo.RecursoIncluida) is null) return;
        var c = Catalogo.CargarIncluida();
        Assert.NotNull(c);
        Assert.True(c!.Objetos.Count > 70_000);
        Assert.True(c.Logros.Count > 8_000);
        Assert.NotNull(c.Buscar(19721));   // pegote de ectoplasma
    }

    [Fact]
    public void Que_hago_nada_pasa_del_tiempo_que_tienes()
    {
        var rutas = new[] { new RutaPosible(TipoRuta.Heroe, Mapa, 9, true), new RutaPosible(TipoRuta.Todo, Mapa, 60, true) };
        foreach (var min in QueHago.Tiempos)
        {
            var l = Ideas(min, new[] { Cita("core-wb", "The Shatterer", 8), Cita("hot-ab", "Octovine", 2, 60) }, rutas: rutas);
            Assert.NotEmpty(l);
            Assert.All(l, i => Assert.True(i.Minutos <= min, $"{i.Titulo}: {i.Minutos} de {min}"));
        }
    }

    [Fact]
    public void Que_hago_un_jefe_lejano_no_es_ahora() =>
        Assert.Empty(Ideas(60, new[] { Cita("core-wb", "The Shatterer", 20) }));

    [Fact]
    public void Que_hago_el_favorito_va_antes_que_otro_jefe() =>
        Assert.Equal("evento:core-hwb:1", Ideas(30, new[] { Cita("core-wb", "The Shatterer", 3), Cita("core-hwb", "Tequatl", 6) }, new[] { "core-hwb:1" })[0].Clave);

    [Fact]
    public void Que_hago_primero_recoger_un_premio_que_ya_es_tuyo()
    {
        var premio = new Tarea("🎁", "Reclama el premio", "", Destino.Hoy, 4) { Accion = "hoy:x", Minutos = 1, Clave = "boveda-diaria-premio" };
        var l = Ideas(15, new[] { Cita("core-wb", "The Shatterer", 3) }, new[] { "core-wb:1" }, tareas: new[] { premio });
        Assert.Equal("plan:boveda-diaria-premio", l[0].Clave);
        Assert.False(l[0].ConFlechas);
    }

    [Fact]
    public void Que_hago_los_puntos_de_heroe_segun_el_rato()
    {
        var r = new[] { new RutaPosible(TipoRuta.Heroe, Mapa, 9, true) };
        Assert.Equal("Consigue 3 puntos de héroe", Ideas(15, rutas: r)[0].Titulo);
        Assert.Equal("Consigue 9 puntos de héroe", Ideas(60, rutas: r)[0].Titulo);
        Assert.Equal("Consigue 1 punto de héroe", Ideas(60, rutas: new[] { new RutaPosible(TipoRuta.Heroe, Mapa, 1, true) })[0].Titulo);
    }

    [Fact]
    public void Que_hago_otra_idea_da_la_vuelta()
    {
        var l = Ideas(60, rutas: new[] { new RutaPosible(TipoRuta.Heroe, Mapa, 9, true), new RutaPosible(TipoRuta.Dominio, Mapa, 2, true) });
        Assert.Equal(2, l.Count);
        Assert.Equal(l[1], QueHago.Siguiente(l, l[0].Clave));
        Assert.Equal(l[0], QueHago.Siguiente(l, l[1].Clave));
        Assert.Equal(l[0], QueHago.Actual(l, "ya no está"));
        Assert.Null(QueHago.Siguiente(new(), null));
    }

    [Fact]
    public void Proponer_solo_si_da_tiempo_a_llegar()
    {
        var sin = Array.Empty<string>();
        Assert.NotNull(EventosGuia.ParaProponer(new[] { Cita("core-wb", "x", 6) }, sin, T));
        Assert.Null(EventosGuia.ParaProponer(new[] { Cita("core-wb", "x", 2) }, sin, T));
        Assert.Null(EventosGuia.ParaProponer(new[] { Cita("core-wb", "x", 20) }, sin, T));
        Assert.Null(EventosGuia.ParaProponer(new[] { Cita("hot-ab", "x", 6) }, sin, T));                    // sin favoritos, solo jefes
        Assert.Null(EventosGuia.ParaProponer(new[] { Cita("core-wb", "x", 6) }, new[] { "otro:1" }, T));    // con favoritos, solo esos
        Assert.NotNull(EventosGuia.ParaProponer(new[] { Cita("hot-ab", "x", 6) }, new[] { "hot-ab:1" }, T));
    }

    [Fact]
    public void Reloj_del_evento()
    {
        Assert.Equal("⏰ Empieza en 4 min", EventosGuia.Reloj(T.AddMinutes(3.5), T));
        Assert.Equal("⏰ Empieza en 1 min", EventosGuia.Reloj(T.AddSeconds(5), T));
        Assert.Equal("⏰ ¡Ya empezó!", EventosGuia.Reloj(T, T));
    }

    [Fact]
    public void Todos_los_jefes_del_mundo_tienen_sitio()
    {
        var jefes = Calendario.Grupos.Where(g => g.Id is "core-wb" or "core-hwb").SelectMany(g => g.Fases.Values.Select(f => new Ocurrencia(g, f, T, 15))).ToList();
        Assert.True(jefes.Count >= 13);
        Assert.All(jefes, o =>
        {
            var s = EventosGuia.Sitio(o);
            Assert.True(s is not null, o.Fase.Nombre + " sin sitio");
            var m = DatosMapas.Mapas[s!.Value.mapa];
            Assert.InRange(s.Value.punto.X, m.X0, m.X1);
            Assert.InRange(s.Value.punto.Y, m.Y0, m.Y1);
        });
    }
}
