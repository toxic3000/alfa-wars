using System.Globalization;
using System.IO;
using AlfaWars.Eventos;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.6.6: repaso de todas las pestañas antes de la 1.0.</summary>
public class PruebasRepaso066
{
    [Fact]
    public void Un_objeto_sin_nivel_no_dice_Nv_0()
    {
        var c = new TextoNivel();
        Assert.Equal("", c.Convert(0, typeof(string), null!, CultureInfo.InvariantCulture));
        Assert.Equal(" · nivel 80", c.Convert(80, typeof(string), null!, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("Invasions", "Invasiones")]
    [InlineData("World bosses", "Jefes del mundo")]
    [InlineData("Hard world bosses", "Jefes del mundo difíciles")]
    [InlineData("Ley-Line Anomaly", "Anomalía de líneas ley")]
    [InlineData("Day and night", "Día y noche")]
    [InlineData("NA PvP Tournaments", "Torneos PvP (Norteamérica)")]
    public void Los_grupos_de_eventos_que_no_son_mapas_salen_en_espanol(string ingles, string es) => Assert.Equal(es, Calendario.Nombre(ingles));

    [Fact]
    public void La_tabla_de_nombres_sigue_siendo_json_valido_y_sin_duplicados()
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "contenido", "eventos-es.json");
        var texto = File.ReadAllText(ruta);
        var tabla = Calendario.LeerTablaEs(texto);
        Assert.True(tabla.Count > 100);
        // Cada clave aparece una sola vez en el archivo (un duplicado se perdería en silencio)
        foreach (var k in new[] { "Invasions", "World bosses", "Day and night" })
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(texto, $"\"{System.Text.RegularExpressions.Regex.Escape(k)}\":"));
    }
}
