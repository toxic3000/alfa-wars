using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.7.3: singular y plural.</summary>
public class PruebasPlural073
{
    [Theory]
    [InlineData(0, "0 pasos")]
    [InlineData(1, "1 paso")]
    [InlineData(2, "2 pasos")]
    [InlineData(1_500, "1,500 pasos")]
    public void El_numero_lleva_la_palabra_en_singular_o_plural(long n, string esperado) =>
        Assert.Equal(esperado, Textos.N(n, "paso", "pasos").Replace('.', ','));

    [Fact]
    public void Palabras_con_plural_irregular() =>
        Assert.Equal(new[] { "1 vez", "3 veces", "1 orden", "2 órdenes" },
            new[] { Textos.N(1, "vez", "veces"), Textos.N(3, "vez", "veces"), Textos.N(1, "orden", "órdenes"), Textos.N(2, "orden", "órdenes") });
}
