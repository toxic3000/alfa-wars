using AlfaWars.Api;
using AlfaWars.Comercio;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.7.5: la aclamación de la Bóveda se reparte entre tus objetivos.</summary>
public class PruebasAclamacion075
{
    private static DatosCuenta Cuenta(int aclamacion, params OfertaBoveda[] tienda) => new()
    {
        Cuenta = "Prueba.1234", Cartera = new() { (63, aclamacion) }, TiendaBoveda = tienda.ToList(),
    };

    [Fact]
    public void El_segundo_objetivo_solo_cuenta_con_lo_que_deja_el_primero()
    {
        var c = Cuenta(450, new OfertaBoveda(19976, 1, "Normal", 9, 0, 100));
        int aclamacion = TiendaBoveda.Aclamacion(c);
        var usadas = new Dictionary<OfertaBoveda, int>();
        var primero = Assert.Single(TiendaBoveda.Ahorro(c, new[] { (19976, 21, 22000) }, ref aclamacion, usadas));
        var segundo = Assert.Single(TiendaBoveda.Ahorro(c, new[] { (19976, 51, 22000) }, ref aclamacion, usadas));
        Assert.Equal(189, primero.Aclamacion);
        Assert.Equal(261, segundo.Aclamacion);       // antes, 450 otra vez
        Assert.Equal(29, segundo.Unidades);
        Assert.Equal(0, aclamacion);
    }

    [Fact]
    public void Tambien_se_reparte_lo_que_queda_de_cada_oferta()
    {
        var c = Cuenta(10_000, new OfertaBoveda(19976, 1, "Normal", 9, 50, 60));   // quedan 10
        int aclamacion = TiendaBoveda.Aclamacion(c);
        var usadas = new Dictionary<OfertaBoveda, int>();
        Assert.Equal(8, Assert.Single(TiendaBoveda.Ahorro(c, new[] { (19976, 8, 22000) }, ref aclamacion, usadas)).Unidades);
        Assert.Equal(2, Assert.Single(TiendaBoveda.Ahorro(c, new[] { (19976, 8, 22000) }, ref aclamacion, usadas)).Unidades);
        Assert.Empty(TiendaBoveda.Ahorro(c, new[] { (19976, 8, 22000) }, ref aclamacion, usadas));
    }
}
