using AlfaWars.Comercio;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.3.8: el oro que de verdad se paga en el Bazar.</summary>
public class PruebasOro
{
    private static PrecioBazar P(int compra, int venta, int demanda = 1000) => new(1, compra, venta, demanda, 1000, DateTime.Now);

    [Fact]
    public void En_un_mercado_sano_se_cuenta_la_venta_mas_barata()
    {
        var p = P(1711, 1845);   // pegote de ectoplasma: un 8 % de distancia
        Assert.False(p.HorquillaAncha);
        Assert.Equal(1845, p.VentaRealista);
        Assert.Equal(p.NetoVenta(10), p.NetoRealista(10));
    }

    [Fact]
    public void Si_se_pide_mucho_mas_de_lo_que_se_compra_se_cuenta_como_mucho_un_25_por_ciento_mas()
    {
        // Cetro de destructor: se compra a 20 o y el más barato se pide a 40 o
        var p = P(200_500, 399_994);
        Assert.True(p.HorquillaAncha);
        Assert.Equal(250_625, p.VentaRealista);
        Assert.Equal((long)Math.Floor(250_625 * 0.85), p.NetoRealista(1));
        Assert.True(p.NetoRealista(1) < p.NetoVenta(1));
    }

    [Fact]
    public void Sin_nadie_vendiendo_cuenta_la_mejor_compra()
    {
        var p = P(5000, 0);
        Assert.Equal(5000, p.VentaRealista);
        Assert.Equal(4250, p.NetoRealista(1));
    }

    [Fact]
    public void Sin_nadie_comprando_cuenta_la_venta()
    {
        var p = P(0, 8000);
        Assert.False(p.HorquillaAncha);
        Assert.Equal(8000, p.VentaRealista);
    }

    [Fact]
    public void El_valor_a_la_venta_del_inventario_usa_el_precio_realista()
    {
        var o = new Objeto(1, "Medialuna", "Weapon", "Exotic", 80, "", false);
        var v = new ValorObjeto(o, 1, P(693_740, 1_189_899, 87), "Banco ×1");
        Assert.Equal((long)Math.Floor(Math.Floor(693_740 * 1.25) * 0.85), v.Venta);
        Assert.True(v.Venta > v.Rapido);
    }

    [Fact]
    public void Una_receta_con_beneficio_de_papel_lo_pierde()
    {
        // Se compra a 20 o, se pide a 40 o y cuesta 17 o fabricarlo: el beneficio realista es pequeño, no de 17 o
        var p = P(200_500, 399_994);
        var r = new Rentable(new Receta(1, 1, 1, new[] { "Huntsman" }, 400, Array.Empty<Ingrediente>()), new Objeto(1, "Cetro", "Weapon", "Exotic", 80, "", false),
            Coste: 173_800, NetoVenta: p.NetoRealista(1), NetoRapido: p.NetoRapido(1), Puedes: 0, Disciplina: "", PocaDemanda: false,
            NetoListado: p.NetoVenta(1), HorquillaAncha: p.HorquillaAncha);
        Assert.InRange(r.Beneficio, 1, 40_000);
        Assert.True(r.NetoListado - r.Coste > 150_000);
        Assert.True(r.BeneficioRapido < 0);
    }
}
