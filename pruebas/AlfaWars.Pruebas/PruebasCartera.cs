using System.IO;
using AlfaWars.Comercio;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.5.9: tu cartera en oro con las tiendas que vienen con la app.</summary>
public class PruebasCartera
{
    private static PrecioBazar P(int id, int compra, int venta, int demanda = 5000) => new(id, compra, venta, demanda, 5000, DateTime.Now);

    [Fact]
    public void Lee_las_tiendas_incluidas()
    {
        var l = TiendasMonedas.Leer("{\"45\":[[100,250,5000,1],[101,10,0,5]]}");
        Assert.Equal(2, l.Count);
        Assert.Equal(new TiendasMonedas.Oferta(45, 101, 10, 0, 5), l[1]);
    }

    [Fact]
    public void El_oro_del_vendedor_se_descuenta_y_se_vende_sin_el_15()
    {
        // 250 monedas + 50 p por un objeto que te compran a 2 o: (17000 − 5000) / 250 = 48 c por moneda
        var o = Analisis.OpcionesMoneda(new[] { new TiendasMonedas.Oferta(45, 100, 250, 5000, 1) },
            new Dictionary<int, PrecioBazar> { [100] = P(100, 20000, 22000) }, _ => "X");
        Assert.Equal(48, Assert.Single(o).CobrePorUnidad, 3);
    }

    [Fact]
    public void Si_da_varios_se_cuentan_todos()
    {
        var o = Analisis.OpcionesMoneda(new[] { new TiendasMonedas.Oferta(3, 100, 1, 0, 5) },
            new Dictionary<int, PrecioBazar> { [100] = P(100, 1000, 1100) }, _ => "X");
        Assert.Equal(4250, Assert.Single(o).CobrePorUnidad, 3);
    }

    [Fact]
    public void Sin_mercado_o_si_pierdes_oro_no_es_una_opcion()
    {
        var ofertas = new[]
        {
            new TiendasMonedas.Oferta(45, 1, 10, 0, 1),        // poca demanda
            new TiendasMonedas.Oferta(45, 2, 10, 0, 1),        // la venta dobla la compra
            new TiendasMonedas.Oferta(45, 3, 10, 100000, 1),   // el oro del vendedor se come lo que te pagan
            new TiendasMonedas.Oferta(45, 4, 10, 0, 1),        // buena
        };
        var precios = new Dictionary<int, PrecioBazar> { [1] = P(1, 1000, 1100, 50), [2] = P(2, 1000, 3000), [3] = P(3, 1000, 1100), [4] = P(4, 1000, 1100) };
        Assert.Equal(new[] { 4 }, Analisis.OpcionesMoneda(ofertas, precios, _ => "").Select(x => x.Id));
    }

    [Fact]
    public void No_se_propone_vender_mas_de_1_de_cada_10_que_se_piden()
    {
        var c = new Conversion(1, "X", 10, 0, 1, 50, Demanda: 200);
        Assert.Equal(20, c.Compras(100_000));   // con 100.000 monedas darían para 10.000 compras, pero se piden 200
        Assert.Equal(3, c.Compras(35));         // con 35 monedas, 3 compras
    }

    [Fact]
    public void Las_tiendas_vienen_con_la_app()
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "contenido", "tiendas-monedas.json");
        Assert.True(File.Exists(ruta));
        var l = TiendasMonedas.Leer(File.ReadAllText(ruta));
        Assert.True(l.Count > 1000);
        Assert.Contains(l, o => o.Moneda == 63);   // reconocimiento astral
    }

    [Fact]
    public void Se_propone_la_mejor_que_puedes_pagar()
    {
        var cara = new Conversion(1, "Tónico", 500, 0, 1, 2600, 5000);
        var barata = new Conversion(2, "Piedra", 10, 0, 1, 1000, 5000);
        var m = new ValorMoneda(28, "Magnetita", "", 164, 1000, "Piedra") { Opciones = new[] { cara, barata } };
        Assert.Equal(2, m.Mejor!.Id);
        Assert.Equal(1, (m with { Tienes = 600 }).Mejor!.Id);
    }

    [Fact]
    public void El_oro_convertible_respeta_lo_que_tienes_y_lo_que_se_pide()
    {
        // 1.000 monedas, 10 por compra a 50 c por moneda; se piden 300 → como mucho 30 compras = 300 monedas = 150 p
        var m = new ValorMoneda(2, "Karma", "", 1000, 50, "X") { Opciones = new[] { new Conversion(1, "X", 10, 0, 1, 50, 300) } };
        Assert.Equal(15_000, Analisis.Convertible(m));
        Assert.Equal(0, Analisis.Convertible(m with { Tienes = 5 }));   // no llega para una compra
    }
}
