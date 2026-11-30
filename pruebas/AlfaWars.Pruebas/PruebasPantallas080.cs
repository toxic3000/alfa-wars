using AlfaWars.Datos;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.0: ventana pequeña y texto grande, errores claros y el buscador.</summary>
public class PruebasPantallas080
{
    [Theory]
    [InlineData(1000, 5, 170, 5)]     // cabe todo
    [InlineData(770, 5, 170, 4)]      // ventana mínima con el texto al 130 %: una columna menos
    [InlineData(500, 4, 170, 2)]
    [InlineData(100, 4, 170, 1)]      // nunca menos de una
    [InlineData(double.PositiveInfinity, 3, 230, 3)]
    public void La_rejilla_quita_columnas_cuando_no_caben(double ancho, int maximo, double minimo, int esperado) =>
        Assert.Equal(esperado, RejillaAdaptable.ColumnasPara(ancho, maximo, minimo));

    [Fact]
    public void Los_errores_se_dicen_para_personas()
    {
        Assert.StartsWith("sin conexión", Textos.Error(new System.Net.Http.HttpRequestException("No se puede establecer una conexión…")));
        Assert.Contains("clave de API", Textos.Error(new InvalidOperationException("API de GW2 (401): Invalid access token")));
        Assert.Contains("mantenimiento", Textos.Error(new InvalidOperationException("API de GW2 (503): API not active")));
        Assert.Equal("Windows no deja escribir en esa carpeta", Textos.Error(new UnauthorizedAccessException("Access to the path 'C:\\x' is denied.")));
        Assert.Equal("el archivo está en uso por otro programa", Textos.Error(new System.IO.IOException("The process cannot access the file")));
    }

    [Theory]
    [InlineData("API de GW2 (503): API not active", "mantenimiento")]
    [InlineData("API de GW2 (401): Invalid access token", "la clave ya no vale")]
    [InlineData("API de GW2 (429): too many requests", "demasiadas consultas")]
    public void El_panel_dice_el_error_de_la_api_en_una_linea(string mensaje, string esperado)
    {
        var t = Panel.TextoErrorApi(new InvalidOperationException(mensaje));
        Assert.StartsWith("API: ", t);
        Assert.Contains(esperado, t);
        Assert.DoesNotContain("not active", t);
    }

    [Fact]
    public void Sin_conexion_el_panel_no_ensena_el_mensaje_de_windows() =>
        Assert.DoesNotContain("denegó", Panel.TextoErrorApi(new System.Net.Http.HttpRequestException("el equipo de destino denegó expresamente dicha conexión")));

    [Theory]
    [InlineData("infusion de +1 de resistencia a la agonia", "infusion +1", 3)]
    [InlineData("infusion de velocidad de natacion +12", "infusion +1", 4)]
    [InlineData("lingote de oricalco", "oricalco lingote", 3)]
    public void Las_palabras_enteras_van_antes_que_los_comienzos(string nombre, string q, int esperado) =>
        Assert.Equal(esperado, Buscador.Puntuar(nombre, q, q.Split(' ')));
}
