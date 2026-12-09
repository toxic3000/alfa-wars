using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Exploracion;
using AlfaWars.Guias;
using AlfaWars.Interfaz;
using Xunit;

namespace AlfaWars.Pruebas;

/// <summary>3.5: menos cosas y que no moleste: grupos, avisos con presupuesto, atajos, «¿Qué hago ahora?» que aprende y el plan de sesión.</summary>
public class PruebasVersion350
{
    private static readonly DateTime T = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
    private static readonly MapaInfo Mapa = new(15, "Valle de la Reina", "Kryta", 1, 1, 4, 1, 15, "Public");

    private static Cita Cita(string grupo, string nombre, int enMinutos, int dura = 15)
    {
        var f = new Fase(1, nombre, nombre, null);
        var g = new Grupo(grupo, "Grupo", "Core Tyria", new() { [1] = f }, Array.Empty<(int, int)>(), Array.Empty<(int, int)>());
        return new(new Ocurrencia(g, f, T.AddMinutes(enMinutos), dura), 15, Mapa.Nombre, new Punto(TipoPunto.Destino, 1, nombre, 0, 0));
    }

    private static List<Idea> Ideas(int min, Cita[]? ev = null, RutaPosible[]? rutas = null, Dictionary<string, int>? elegidas = null, Dictionary<string, int>? saltadas = null) =>
        QueHago.Ideas(min, T, ev ?? Array.Empty<Cita>(), Array.Empty<string>(), null, "", rutas ?? Array.Empty<RutaPosible>(), Array.Empty<Tarea>(), null, elegidas, saltadas);

    [Fact]
    public void Siete_grupos_con_todas_las_pestanas_una_vez()
    {
        Assert.Equal(7, VentanaAlfa.GruposDef.Length);
        var todas = VentanaAlfa.GruposDef.SelectMany(g => g.Pestanas).ToList();
        Assert.Equal(12, todas.Count);
        Assert.Equal(todas.Count, todas.Distinct().Count());
        Assert.Equal("Metas", VentanaAlfa.GrupoDe("Guias").Nombre);
        Assert.Equal("Ahora", VentanaAlfa.GrupoDe("Inicio").Nombre);
    }

    [Fact]
    public void Propuestas_como_mucho_tres_por_partida()
    {
        var a = new Progreso();
        Assert.True(Panel.QuedanPropuestas(a, 0, T));
        Assert.True(Panel.QuedanPropuestas(a, 2, T));
        Assert.False(Panel.QuedanPropuestas(a, 3, T));
    }

    [Fact]
    public void Dos_ignoradas_seguidas_y_hasta_manana()
    {
        var a = new Progreso { PropuestasDia = T.ToString("yyyy-MM-dd"), PropuestasIgnoradas = 2 };
        Assert.False(Panel.QuedanPropuestas(a, 0, T));
        Assert.True(Panel.QuedanPropuestas(a, 0, T.AddDays(1)));   // otro día, se vuelve a proponer
    }

    [Fact]
    public void En_silencio_nada_se_propone() =>
        Assert.False(Panel.QuedanPropuestas(new Progreso { Silencio = true }, 0, T));

    [Fact]
    public void Atajos_basicos_solo_A_O_y_C()
    {
        Assert.True(Panel.AtajoBasico("A"));
        Assert.True(Panel.AtajoBasico("O"));
        Assert.True(Panel.AtajoBasico("C"));
        foreach (var t in new[] { "→", "←", "H", "J", "R", "G", "T", "E" }) Assert.False(Panel.AtajoBasico(t));
    }

    [Fact]
    public void Que_hago_aprende_lo_que_eliges()
    {
        var rutas = new[] { new RutaPosible(TipoRuta.Heroe, Mapa, 9, false), new RutaPosible(TipoRuta.Dominio, Mapa, 9, false) };
        Assert.Equal("ruta:Heroe:15", Ideas(30, rutas: rutas)[0].Clave);
        // Siempre eliges dominio y saltas héroe: dominio pasa delante
        var l = Ideas(30, rutas: rutas, elegidas: new() { ["ruta:Dominio"] = 6 }, saltadas: new() { ["ruta:Heroe"] = 6 });
        Assert.Equal("ruta:Dominio:15", l[0].Clave);
    }

    [Fact]
    public void Que_hago_lo_aprendido_tiene_limite()
    {
        Assert.Equal(12, QueHago.Gusto("x", new Dictionary<string, int> { ["x"] = 100_000 }, null));
        Assert.Equal(-12, QueHago.Gusto("x", null, new Dictionary<string, int> { ["x"] = 100_000 }));
        Assert.Equal(0, QueHago.Gusto("x", null, null));
    }

    [Fact]
    public void Plan_de_una_hora_cabe_y_no_repite_tipo()
    {
        var rutas = new[] { new RutaPosible(TipoRuta.Heroe, Mapa, 9, true), new RutaPosible(TipoRuta.Todo, Mapa, 60, false) };
        var ideas = Ideas(60, new[] { Cita("core-wb", "The Shatterer", 5) }, rutas);
        var plan = QueHago.Plan(ideas, 60);
        Assert.InRange(plan.Count, 2, 3);
        Assert.True(plan.Sum(i => i.Minutos) <= 60);
        Assert.Equal(plan.Count, plan.Select(i => QueHago.Tipo(i).Split(':')[0]).Distinct().Count());
        Assert.NotNull(plan[0].Evento);   // lo que tiene hora, primero
    }

    [Fact]
    public void Tipo_de_idea()
    {
        var i = new Idea("ruta:Heroe:15", "", "", "", "", 5, 1);
        Assert.Equal("ruta:Heroe", QueHago.Tipo(i));
        Assert.Equal("evento", QueHago.Tipo(new Idea("evento:core-wb:1", "", "", "", "", 5, 1)));
    }

    [Fact]
    public void Usos_resumen_lo_que_mas_y_lo_que_nunca()
    {
        var (mas, nunca) = Usos.Resumen(new Dictionary<string, int> { ["a"] = 3, ["b"] = 9 }, new[] { "a", "b", "c" });
        Assert.Equal("b", mas[0].que);
        Assert.Equal(new[] { "c" }, nunca);
    }

    [Fact]
    public void Salud_ensena_lo_que_usas_y_las_flechas()
    {
        var a = new Progreso { Usos = new() { ["pestaña: Oro"] = 4 }, FlechasMal = new() { "2026-12-09 12:00|Valle|Vista|20 m|apuntaba 90°|estabas en 1,2" } };
        var l = Salud.LoTuyo(a, 120, true);
        Assert.Contains(l, p => p.Titulo.Contains("pestaña: Oro (4)"));
        Assert.Contains(l, p => !p.Bien && p.Titulo.Contains("flecha"));
        Assert.Contains(l, p => p.Bien && p.Titulo.StartsWith("Memoria: 120 MB"));
        Assert.Contains(Salud.LoTuyo(a, 300, true, 90), p => p.Bien && p.Titulo == "Memoria con la ventana cerrada: 90 MB");
        Assert.Contains(Salud.LoTuyo(a, 300, true, 210), p => !p.Bien && p.Titulo.StartsWith("Memoria con la ventana cerrada: 210 MB"));
    }

    [Fact]
    public void Ajustes_nuevos_por_defecto()
    {
        var a = new Progreso();
        Assert.False(a.Silencio);
        Assert.False(a.AtajosTodos);
        Assert.False(a.LoboPresentado);
        Assert.False(a.CalibrarPreguntado);
        Assert.Empty(a.SinConfirmar);
    }
}
