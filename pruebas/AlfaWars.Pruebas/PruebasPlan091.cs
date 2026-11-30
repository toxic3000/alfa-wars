using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.1: «Tu plan de hoy» en Inicio.</summary>
public class PruebasPlan091
{
    [Fact]
    public void Sin_nada_lo_primero_es_descargar_y_conectar()
    {
        var r = PlanDeHoy.Calcular(new DatosPlan(false, false));
        Assert.Equal(new[] { Destino.Enciclopedia, Destino.Clave }, r.Select(t => t.Ir));
    }

    [Fact]
    public void Con_todo_listo_y_nada_pendiente_no_hay_tareas()
    {
        Assert.Empty(PlanDeHoy.Calcular(new DatosPlan(true, true, Objetivo: "Crepúsculo")));
    }

    [Fact]
    public void Sin_objetivo_propone_elegir_uno()
    {
        var r = PlanDeHoy.Calcular(new DatosPlan(true, true));
        Assert.Contains(r, t => t.Titulo.StartsWith("Elige") && t.Ir == Destino.Enciclopedia);
        // Con otras cosas que hacer no se repite (ya lo dice la tarjeta de tu objetivo)
        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true, ArtesaniaPendiente: 2)), t => t.Titulo.StartsWith("Elige"));
    }

    [Fact]
    public void El_jefe_cercano_va_primero_y_el_lejano_no_sale()
    {
        var cerca = PlanDeHoy.Calcular(new DatosPlan(true, true, "X", "Compra 10 lingotes", Jefe: ("Tequatl", "Costa de la Pena", TimeSpan.FromMinutes(9.2))));
        Assert.Equal(Destino.Eventos, cerca[0].Ir);
        Assert.Contains("empieza en 10 min", cerca[0].Titulo);
        Assert.Contains("Costa de la Pena", cerca[0].Detalle);

        var mediaHora = PlanDeHoy.Calcular(new DatosPlan(true, true, "X", "Compra 10 lingotes", Jefe: ("Tequatl", null, TimeSpan.FromMinutes(40))));
        Assert.Equal(Destino.Objetivos, mediaHora[0].Ir);      // a 40 min, el objetivo va antes

        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true, Jefe: ("Tequatl", null, TimeSpan.FromMinutes(90)))), t => t.Ir == Destino.Eventos);
        Assert.Contains("ya ha empezado", PlanDeHoy.Calcular(new DatosPlan(true, true, Jefe: ("Tequatl", null, TimeSpan.FromMinutes(-2))))[0].Titulo);
    }

    [Fact]
    public void Boveda_dice_cuantas_faltan_o_que_reclames()
    {
        var tareas = new List<TareaBoveda> { new("Mata 10 enemigos", "", 3, 10, 10, false), new("Haz un evento", "", 1, 1, 10, true), new("Recoge 5 plantas", "", 0, 5, 10, false) };
        var falta = PlanDeHoy.Calcular(new DatosPlan(true, true, "X", BovedaDiaria: new Boveda(1, 3, false, tareas)));
        var b = falta.Single(t => t.Ir == Destino.Hoy);
        Assert.Contains("faltan 2 tareas", b.Titulo);
        Assert.Contains("Mata 10 enemigos (3/10)", b.Detalle);
        Assert.DoesNotContain("Haz un evento", b.Detalle);

        var lista = PlanDeHoy.Calcular(new DatosPlan(true, true, BovedaDiaria: new Boveda(3, 3, false, tareas)));
        Assert.Contains(lista, t => t.Titulo.StartsWith("Reclama"));
        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true, BovedaDiaria: new Boveda(3, 3, true, tareas))), t => t.Ir == Destino.Hoy);
    }

    [Fact]
    public void Oro_solo_desde_una_moneda_de_oro()
    {
        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true, "X", OroParaVender: 9_999)), t => t.Ir == Destino.Oro);
        Assert.Contains(PlanDeHoy.Calcular(new DatosPlan(true, true, "X", OroParaVender: 25_000)), t => t.Ir == Destino.Oro);
    }

    [Fact]
    public void Como_mucho_cinco_y_en_orden()
    {
        var r = PlanDeHoy.Calcular(new DatosPlan(false, false, "X", "Paso", new Boveda(0, 3, false, new() { new("T", "", 0, 1, 1, false) }),
            ("Jefe", null, TimeSpan.FromMinutes(5)), 3, ("Colección", 9, 10), 50_000));
        Assert.Equal(5, r.Count);
        Assert.Equal(r.OrderBy(t => t.Prioridad).Select(t => t.Titulo), r.Select(t => t.Titulo));
        Assert.Contains("1 material", PlanDeHoy.Calcular(new DatosPlan(true, true, "X", ArtesaniaPendiente: 1))[0].Titulo);
    }
}
