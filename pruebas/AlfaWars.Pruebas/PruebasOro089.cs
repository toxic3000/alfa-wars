using AlfaWars.Comercio;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.9: el capital de la reventa incluye lo que cuesta publicar.</summary>
public class PruebasOro089
{
    [Fact]
    public void El_capital_de_una_reventa_incluye_el_5_por_ciento_de_publicar()
    {
        var p = new PrecioBazar(7, 1000, 1300, 5000, 5000, DateTime.Now);
        var r = new Reventa(p, 1001, 1240, 50, 10);
        Assert.Equal(1001 + 62, r.CapitalPorUnidad);
        Assert.Equal(10_630, r.Inversion);
    }

    [Fact]
    public void Publicar_cuesta_al_menos_1_c() => Assert.Equal(3, new Reventa(new PrecioBazar(7, 1, 3, 100, 100, DateTime.Now), 2, 3, 0, 1).CapitalPorUnidad);
}
