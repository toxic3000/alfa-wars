using AlfaWars.Api;
using AlfaWars.Comercio;
using AlfaWars.Datos;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.4: Bóveda especial, cambio del valor de tu cuenta y la semanal en el panel del juego.</summary>
public class PruebasBoveda094
{
    private static TareaBoveda T(string n, int a, int t, int ac = 10, bool r = false) => new(n, "PvE", a, t, ac, r);

    [Fact]
    public void La_especial_sale_al_final_con_lo_que_queda()
    {
        var esp = new Boveda(1, 4, true, new() { T("Hecha", 5, 5, 50, true), T("Casi", 9, 10, 30), T("A medias", 1, 4, 20), T("Sin empezar", 0, 3, 40) });
        var r = PlanDeHoy.Calcular(new DatosPlan(true, true, "X", "Paso", BovedaEspecial: esp));
        var e = r.Last();
        Assert.Equal("Bóveda especial: te quedan 3 tareas · 90 de aclamación", e.Titulo);
        Assert.Equal("Casi (9/10) · A medias (1/4)", e.Detalle);     // las más avanzadas primero
        Assert.Equal(Destino.Hoy, e.Ir);
    }

    [Fact]
    public void Sin_temporada_especial_no_sale()
    {
        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true, "X", BovedaEspecial: new Boveda(0, 0, true, new()))), t => t.Titulo.Contains("especial"));
        var todas = new Boveda(2, 2, true, new() { T("a", 1, 1, r: true), T("b", 3, 3) });
        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true, "X", BovedaEspecial: todas)), t => t.Titulo.Contains("especial"));
    }

    [Fact]
    public void Cambio_del_valor_desde_ayer_o_desde_el_ultimo_dia()
    {
        var hoy = new DateTime(2026, 11, 29, 21, 0, 0);
        var serie = new SortedDictionary<string, long> { ["2026-11-20"] = 5_000_000, ["2026-11-28"] = 10_000_000, ["2026-11-29"] = 10_120_000 };
        var m = serie.Keys.ToDictionary(k => k, _ => Historial.MetodoActual);
        Assert.Equal((120_000L, 1), Historial.Cambio(serie, m, hoy));
        serie.Remove("2026-11-28");
        Assert.Equal((5_120_000L, 9), Historial.Cambio(serie, m, hoy));
        Assert.Null(Historial.Cambio(new() { ["2026-11-29"] = 1 }, m, hoy));                  // un solo día: no hay con qué comparar
        Assert.Null(Historial.Cambio(new() { ["2026-11-28"] = 1 }, m, hoy));                  // hoy aún no se apuntó
    }

    [Fact]
    public void No_se_compara_con_dias_contados_de_otra_forma()
    {
        // Tu caso: el 28 se contó con lo ligado como vendible (antes de la 0.8.8): el «−148 o» no era oro perdido
        var hoy = new DateTime(2026, 11, 29, 22, 0, 0);
        var serie = new SortedDictionary<string, long> { ["2026-11-28"] = 15_574_943, ["2026-11-29"] = 14_088_385 };
        Assert.Null(Historial.Cambio(serie, new Dictionary<string, int> { ["2026-11-29"] = Historial.MetodoActual }, hoy));
        serie["2026-11-27"] = 13_900_000;
        Assert.Equal((188_385L, 2), Historial.Cambio(serie, new Dictionary<string, int> { ["2026-11-27"] = Historial.MetodoActual, ["2026-11-29"] = Historial.MetodoActual }, hoy));
    }

    [Fact]
    public void Texto_del_cambio()
    {
        Assert.Equal(" · +12 o desde ayer", VentanaAlfa.TextoCambio((120_000, 1)));
        Assert.Equal(" · −3 o 50 p en 3 días", VentanaAlfa.TextoCambio((-35_000, 3)));
        Assert.Equal("", VentanaAlfa.TextoCambio(null));
    }

    [Fact]
    public void La_semanal_en_el_panel_dice_cuanto_queda_si_es_menos_de_un_dia()
    {
        var t = new List<TareaBoveda>();
        Assert.Equal("✦ Bóveda: semanal 5/8 (acaba en 3 h 10 min)", Panel.TextoBoveda(null, new Boveda(5, 8, false, t), TimeSpan.FromMinutes(190)));
        Assert.Equal("✦ Bóveda: semanal 5/8", Panel.TextoBoveda(null, new Boveda(5, 8, false, t), TimeSpan.FromDays(2)));
        Assert.Equal("✦ Bóveda: semanal ✔", Panel.TextoBoveda(null, new Boveda(8, 8, true, t), TimeSpan.FromMinutes(30)));
    }
}
