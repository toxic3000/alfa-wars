using System.Windows.Media;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.6: el tema claro y los colores con significado sobre fondo claro.</summary>
public class PruebasClaro086
{
    private static readonly TemaColor Claro = Temas.Todos.Single(t => t.Claro);
    private static Color[] Fondos => new[] { Temas.ColorDe(Claro.Fondo), Temas.ColorDe(Claro.Fondo2), Temas.ColorDe(Claro.Tarjeta) };

    [Theory]
    [InlineData("#8BE04E")]   // hecho
    [InlineData("#E0B04B")]   // oro
    [InlineData("#E0674B")]   // aviso
    [InlineData("#B57BFF")]   // legendario / forja
    [InlineData("#62A4DA")]   // receta
    [InlineData("#FFA405")]   // comerciable
    [InlineData("#4BC0C0")]
    [InlineData("#FFFFFF")]   // incluso el blanco
    public void Los_colores_con_significado_se_leen_sobre_fondo_claro(string hex)
    {
        var c = Temas.Legible(Temas.ColorDe(hex), Fondos);
        foreach (var f in Fondos) Assert.True(Temas.Contraste(c, f) >= 4.5, $"{hex} → {c}");
    }

    [Fact]
    public void Un_color_que_ya_se_lee_no_se_toca() =>
        Assert.Equal(Temas.ColorDe("#1A1A1A"), Temas.Legible(Temas.ColorDe("#1A1A1A"), Fondos));

    [Fact]
    public void Oscurecer_mantiene_el_tono()
    {
        // El verde sigue siendo verde (más canal verde que rojo y azul), no un gris
        var c = Temas.Legible(Temas.ColorDe("#8BE04E"), Fondos);
        Assert.True(c.G > c.R && c.G > c.B, c.ToString());
    }

    [Fact]
    public void El_oro_y_el_rojo_del_tema_claro_se_leen()
    {
        var v = Temas.Valores(Claro, null);
        foreach (var k in new[] { "Oro", "Rojo" })
            foreach (var f in Fondos) Assert.True(Temas.Contraste(((SolidColorBrush)v[k]).Color, f) >= 4.5, k);
    }

    [Fact]
    public void En_los_temas_oscuros_el_oro_y_el_rojo_son_los_de_siempre()
    {
        var v = Temas.Valores(Temas.Todos[0], null);
        Assert.Equal(Temas.ColorDe("#E0B04B"), ((SolidColorBrush)v["Oro"]).Color);
        Assert.Equal(Temas.ColorDe("#E0674B"), ((SolidColorBrush)v["Rojo"]).Color);
    }
}
