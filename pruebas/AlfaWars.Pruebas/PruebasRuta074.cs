using AlfaWars.Interfaz;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.7.4: pasos de la ruta más claros.</summary>
public class PruebasRuta074
{
    [Fact]
    public void Varios_dicen_el_total_y_el_precio_por_unidad() =>
        Assert.Equal("Bazar: 37 o 5 p (66 c c/u)", GeneradorRuta.TextoBazar(66, 5_614).Replace(".", ","));

    [Fact]
    public void Precio_por_unidad_con_plata() => Assert.Equal("Bazar: 3 o 70 p (6 p 61 c c/u)", GeneradorRuta.TextoBazar(661, 56));

    [Fact]
    public void Uno_solo_no_repite_el_precio() => Assert.Equal("Bazar: 6 p 61 c", GeneradorRuta.TextoBazar(661, 1));

    [Fact]
    public void Un_objetivo_conseguido_lo_dice() => Assert.StartsWith("🏆 ¡Ya lo tienes!", VentanaAlfa.TextoSinPasos(true, "Comprar"));

    [Theory]
    [InlineData("Comprar", "Nada que comprar en el Bazar")]
    [InlineData("Fabricar", "Nada que fabricar")]
    [InlineData(null, "No quedan pasos")]
    public void Un_filtro_sin_pasos_dice_por_que(string? filtro, string esperado) =>
        Assert.StartsWith(esperado, VentanaAlfa.TextoSinPasos(false, filtro));
}
