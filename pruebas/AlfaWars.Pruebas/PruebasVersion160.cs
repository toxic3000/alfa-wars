using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 1.6: el plan con lo que cabe en tu tiempo, lo tuyo dentro y cada cosa con su destino.</summary>
public class PruebasVersion160
{
    private static Tarea T(string t, int prioridad, int minutos) => new("•", t, "", Destino.Hoy, prioridad) { Minutos = minutos };

    [Fact]
    public void Con_poco_tiempo_elige_lo_que_cabe_por_orden()
    {
        var tareas = new List<Tarea> { T("c", 3, 20), T("a", 1, 15), T("b", 2, 30), T("d", 4, 10) };
        Assert.Equal(new[] { "a", "b", "c", "d" }, PlanDeHoy.Elegir(tareas, 10, 0).Select(t => t.Titulo));   // sin límite: todo por orden
        Assert.Equal(new[] { "a", "c" }, PlanDeHoy.Elegir(tareas, 10, 40).Select(t => t.Titulo));            // la de 30 no cabe tras la de 15, la de 10 ya no
        Assert.Equal(new[] { "a" }, PlanDeHoy.Elegir(new List<Tarea> { T("a", 1, 90) }, 10, 30).Select(t => t.Titulo));   // la primera entra siempre
        Assert.Equal(2, PlanDeHoy.Elegir(tareas, 2, 0).Count);
    }

    [Fact]
    public void Tu_rutina_tus_pendientes_y_tus_favoritos_entran_en_el_plan()
    {
        var d = new DatosPlan(true, true)
        {
            Rutina = new() { "Alt en Gyala", "Nodos" }, Pendientes = new() { "Comprar ectos" },
            Favorito = ("Tequatl", "Costa de Sparkfly", TimeSpan.FromMinutes(10)),
        };
        var plan = PlanDeHoy.Calcular(d, 10);
        Assert.Contains(plan, t => t.Titulo == "Tu rutina: te quedan 2" && t.Accion == "hoy:RUTINA DIARIA" && t.Minutos == 10);
        Assert.Contains(plan, t => t.Titulo == "Pendiente: Comprar ectos" && t.Clave == "pendientes");
        var fav = Assert.Single(plan, t => t.Clave == "favorito:Tequatl");
        Assert.Equal("evento:Tequatl", fav.Accion);
        Assert.Equal(2, fav.Prioridad);   // en menos de 15 min: arriba
    }

    [Fact]
    public void La_artesania_sube_si_la_piden_tus_objetivos_y_cada_cosa_va_a_su_sitio()
    {
        var sin = PlanDeHoy.Calcular(new DatosPlan(true, true, ArtesaniaPendiente: 2), 10).Single(t => t.Clave == "artesania");
        var con = PlanDeHoy.Calcular(new DatosPlan(true, true, ArtesaniaPendiente: 2) { DiasObjetivos = 5, PorQueDias = "Trozo de mitrilio" }, 10).Single(t => t.Clave == "artesania");
        Assert.True(con.Prioridad < sin.Prioridad);
        Assert.Contains("5 días", con.Detalle);
        var casi = PlanDeHoy.Calcular(new DatosPlan(true, true, CasiColeccion: ("Colección X", 9, 10)) { LogroCasi = 1234 }, 10).Single(t => t.Clave is not null && t.Clave.StartsWith("casi:"));
        Assert.Equal("logro:1234", casi.Accion);
        var b = new Boveda(1, 4, false, new() { new TareaBoveda("x", "PvE", 0, 1, 10, false) });
        Assert.Equal("hoy:BÓVEDA DEL BRUJO · DIARIA", PlanDeHoy.Calcular(new DatosPlan(true, true, BovedaDiaria: b), 10).Single(t => t.Clave == "boveda-diaria").Accion);
    }
}
