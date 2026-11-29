using AlfaWars.Comercio;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.5.7: revender en el Bazar.</summary>
public class PruebasRevender
{
    private static PrecioBazar P(int id, int compra, int venta, int demanda = 5000, int oferta = 5000) => new(id, compra, venta, demanda, oferta, DateTime.Now);

    [Fact]
    public void Compra_un_cobre_mas_y_vende_un_cobre_menos_sin_el_15()
    {
        var r = Reventas.Evaluar(P(1, 1000, 1200))!;
        Assert.Equal(1001, r.Pagar);
        Assert.Equal(1199, r.Poner);
        Assert.Equal((int)Math.Floor(1199 * 0.85) - 1001, r.Beneficio);   // 18 c
    }

    [Fact]
    public void No_cuenta_con_vender_a_mas_de_un_25_por_ciento_sobre_la_compra()
    {
        var r = Reventas.Evaluar(P(1, 1000, 5000))!;
        Assert.Equal(1250, r.Poner);
        Assert.True(r.Roi < 0.07);
    }

    [Fact]
    public void Sin_horquilla_suficiente_no_hay_reventa()
    {
        Assert.Null(Reventas.Evaluar(P(1, 1000, 1100)));   // tras el 15 % se pierde
        Assert.Null(Reventas.Evaluar(P(1, 0, 1100)));
        Assert.Null(Reventas.Evaluar(P(1, 1000, 0)));
    }

    [Fact]
    public void El_plan_no_se_pasa_del_presupuesto_ni_pone_mas_de_un_20_por_ciento_en_uno()
    {
        var c = Enumerable.Range(1, 30).Select(i => Reventas.Evaluar(P(i, 100 * i, 125 * i))!).ToList();
        var plan = Reventas.Plan(c, 100_000);
        Assert.NotEmpty(plan);
        Assert.True(plan.Sum(r => r.Inversion) <= 100_000);
        Assert.All(plan, r => Assert.True(r.Inversion <= 20_000));
    }

    [Fact]
    public void El_plan_salta_lo_que_no_cabe_y_sigue_con_lo_barato()
    {
        var caro = Reventas.Evaluar(P(1, 1_000_000, 1_250_000))!;
        var barato = Reventas.Evaluar(P(2, 1000, 1250, 2000, 2000))!;
        var plan = Reventas.Plan(new[] { caro, barato }, 50_000);
        Assert.Equal(new[] { 2 }, plan.Select(r => r.Id));
    }

    [Fact]
    public void El_plan_deja_fuera_mercados_flojos_y_lo_que_no_se_vendio()
    {
        var flojo = Reventas.Evaluar(P(1, 1000, 1250, 100, 100))!;
        var parado = Reventas.Evaluar(P(2, 1000, 1250))! with { Vendidos = 0 };
        var vivo = Reventas.Evaluar(P(3, 1000, 1250))! with { Vendidos = 4 };
        var plan = Reventas.Plan(new[] { flojo, parado, vivo }, 100_000);
        Assert.Equal(new[] { 3 }, plan.Select(r => r.Id));
        Assert.Equal(4, plan[0].Cantidad);   // no pide más de lo que se vio venderse
    }

    [Fact]
    public void Tus_reventas_cuentan_solo_las_unidades_que_casan()
    {
        var h = new List<Transaccion>
        {
            new(7, 100, 10, DateTime.Now, true),    // compras 10 a 1 p
            new(7, 200, 4, DateTime.Now, false),    // vendes 4 a 2 p
            new(8, 500, 3, DateTime.Now, true),     // solo comprado
        };
        var r = Assert.Single(Reventas.Hechas(h));
        Assert.Equal(4, r.Unidades);
        Assert.Equal(400, r.Gastado);
        Assert.Equal(680, r.Cobrado);
        Assert.Equal(280, r.Beneficio);
    }

    [Fact]
    public void Los_precios_guardados_ocupan_poco_y_se_leen_igual()
    {
        var fecha = new DateTime(2026, 11, 29, 3, 30, 0, DateTimeKind.Local);
        var l = new List<PrecioBazar> { new(19721, 5, 7, 100, 200, fecha), new(24, 0, 0, 0, 0, fecha) };
        var t = Bazar.EscribirCompacto(l);
        Assert.Equal(l, Bazar.LeerCompacto(t));
        Assert.True(t.Length < System.Text.Json.JsonSerializer.Serialize(l).Length / 3);
        // El formato de la 0.5.6 también se lee
        Assert.Equal(l, Bazar.LeerCompacto(System.Text.Json.JsonSerializer.Serialize(l)));
    }
}
