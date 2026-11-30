using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.6: lo que se vio al revisar la primera vez que alguien abre Alfa Wars.</summary>
public class PruebasPrimeraVez096
{
    [Theory]
    [InlineData("<c=@reminder>Puedes conseguir experiencia derrotando enemigos.</c>", "Puedes conseguir experiencia derrotando enemigos.")]
    [InlineData("Primera línea<br>Segunda", "Primera línea\nSegunda")]
    [InlineData("Una<BR/>dos <c=@flavor>tres</c>", "Una\ndos tres")]
    [InlineData("Sin marcas", "Sin marcas")]
    [InlineData(null, "")]
    public void El_texto_del_juego_sin_sus_marcas(string? entrada, string esperado) => Assert.Equal(esperado, Catalogo.SinMarcas(entrada));
}
