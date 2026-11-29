using AlfaWars.Comercio;
using static AlfaWars.Pruebas.Catalogos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.5.8: el coste de fabricar con intermedios y con órdenes de compra.</summary>
public class PruebasFabricar
{
    private static PrecioBazar P(int id, int compra, int venta) => new(id, compra, venta, 1000, 1000, DateTime.Now);

    [Fact]
    public void Si_el_lingote_sale_mas_barato_fabricado_se_fabrica()
    {
        var cat = Nuevo();
        // Lingote: 100 en el Bazar; con 2 minerales a 30 = 60
        var precios = new Dictionary<int, PrecioBazar> { [Lingote] = P(Lingote, 90, 100), [Mineral] = P(Mineral, 25, 30) };
        var c = new CosteFabricar(cat, precios, _ => true);
        Assert.Equal(60, c.Coste(Lingote, false));
        Assert.Contains("Lingote", c.Fabricados(Lingote));
    }

    [Fact]
    public void Si_comprarlo_hecho_es_mas_barato_se_compra()
    {
        var cat = Nuevo();
        var precios = new Dictionary<int, PrecioBazar> { [Lingote] = P(Lingote, 40, 50), [Mineral] = P(Mineral, 25, 30) };
        var c = new CosteFabricar(cat, precios, _ => true);
        Assert.Equal(50, c.Coste(Lingote, false));
        Assert.Empty(c.Fabricados(Lingote));
    }

    [Fact]
    public void Con_ordenes_de_compra_cuesta_un_cobre_sobre_la_mejor_compra()
    {
        var cat = Nuevo();
        var precios = new Dictionary<int, PrecioBazar> { [Lingote] = P(Lingote, 40, 50) };
        var c = new CosteFabricar(cat, precios, r => r.Salida != Lingote);
        Assert.Equal(41, c.Coste(Lingote, true));
        Assert.Equal(50, c.Coste(Lingote, false));
    }

    [Fact]
    public void Una_receta_que_no_puedes_hacer_no_cuenta()
    {
        var cat = Nuevo();
        var precios = new Dictionary<int, PrecioBazar> { [Lingote] = P(Lingote, 90, 100), [Mineral] = P(Mineral, 25, 30) };
        var c = new CosteFabricar(cat, precios, r => r.Salida != Lingote);
        Assert.Equal(100, c.Coste(Lingote, false));
    }

    [Fact]
    public void Las_recetas_que_dan_varios_reparten_el_coste()
    {
        var cat = Nuevo();
        // Mango: 1 lingote (fabricado a 60) da 5 mangos → 12 cada uno
        var precios = new Dictionary<int, PrecioBazar> { [Lingote] = P(Lingote, 90, 100), [Mineral] = P(Mineral, 25, 30), [Mango] = P(Mango, 80, 90) };
        var c = new CosteFabricar(cat, precios, _ => true);
        Assert.Equal(12, c.Coste(Mango, false));
    }

    [Fact]
    public void Un_ciclo_no_se_queda_colgado()
    {
        var cat = Nuevo();
        var precios = new Dictionary<int, PrecioBazar> { [Bucle] = P(Bucle, 5, 10) };
        Assert.Equal(10, new CosteFabricar(cat, precios, _ => true).Coste(Bucle, false));
    }
}
