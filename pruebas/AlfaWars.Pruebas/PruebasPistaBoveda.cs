using AlfaWars.Api;
using AlfaWars.Comercio;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.6.1: lo que tu ruta compra en el Bazar y podrías sacar de la tienda de la Bóveda.</summary>
public class PruebasPistaBoveda
{
    private static DatosCuenta Cuenta(int aclamacion, params OfertaBoveda[] tienda) => new()
    {
        Cuenta = "Prueba.1234",
        Cartera = new() { (63, aclamacion) },
        TiendaBoveda = tienda.ToList(),
    };

    [Fact]
    public void Con_450_de_aclamacion_salen_50_monedas_misticas()
    {
        var c = Cuenta(450, new OfertaBoveda(19976, 1, "Normal", 9, 0, 60));
        var p = Assert.Single(TiendaBoveda.Ahorro(c, new[] { (19976, 51, 22000) }));
        Assert.Equal(50, p.Unidades);
        Assert.Equal(450, p.Aclamacion);
        Assert.Equal(50L * 22000, p.Ahorro);
    }

    [Fact]
    public void No_pasa_de_lo_que_te_queda_por_comprar_ni_de_lo_que_te_falta()
    {
        var c = Cuenta(10_000, new OfertaBoveda(19976, 1, "Normal", 9, 55, 60));   // ya compraste 55 de 60
        Assert.Equal(5, Assert.Single(TiendaBoveda.Ahorro(c, new[] { (19976, 51, 22000) })).Unidades);
        var c2 = Cuenta(10_000, new OfertaBoveda(19976, 1, "Normal", 9, 0, 60));
        Assert.Equal(3, Assert.Single(TiendaBoveda.Ahorro(c2, new[] { (19976, 3, 22000) })).Unidades);
    }

    [Fact]
    public void Primero_lo_que_mas_ahorra_por_punto()
    {
        var c = Cuenta(100,
            new OfertaBoveda(1, 1, "Normal", 100, 0, 5),    // 100 puntos → 1 objeto de 500 c (5 c por punto)
            new OfertaBoveda(2, 1, "Normal", 50, 0, 5));    // 50 puntos → 1 objeto de 5.000 c (100 c por punto)
        var p = TiendaBoveda.Ahorro(c, new[] { (1, 1, 500), (2, 2, 5000) });
        Assert.Equal(new[] { 2 }, p.Select(x => x.Id));
        Assert.Equal(2, p[0].Unidades);
    }

    [Fact]
    public void Sin_aclamacion_no_hay_pista()
    {
        var c = Cuenta(5, new OfertaBoveda(19976, 1, "Normal", 9, 0, 60));
        Assert.Empty(TiendaBoveda.Ahorro(c, new[] { (19976, 51, 22000) }));
    }
}
