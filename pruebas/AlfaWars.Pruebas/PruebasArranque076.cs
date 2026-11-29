using AlfaWars.Api;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.7.6: la copia de los personajes para arrancar antes, y eventos sin el mapa repetido.</summary>
public class PruebasArranque076
{
    [Fact]
    public void La_copia_de_personajes_no_lleva_la_clave_en_el_nombre_y_cambia_con_la_clave()
    {
        var a = ClienteGw2.RutaCopiaPersonajes("CLAVE-DE-PRUEBA-UNO");
        var b = ClienteGw2.RutaCopiaPersonajes("CLAVE-DE-PRUEBA-DOS");
        Assert.DoesNotContain("CLAVE", a);
        Assert.NotEqual(a, b);
        Assert.Equal(a, ClienteGw2.RutaCopiaPersonajes("CLAVE-DE-PRUEBA-UNO"));
    }

    [Fact]
    public void Una_respuesta_de_personajes_guardada_sirve_como_copia_aunque_sea_vieja()
    {
        var clave = "CLAVE-PRUEBA-" + Guid.NewGuid();
        Assert.False(ClienteGw2.CopiaVieja(clave, out _));
        ClienteGw2.GuardarRespuesta(ClienteGw2.RutaPersonajes, clave, "[]"u8.ToArray(), DateTime.UtcNow.AddHours(-3));
        Assert.True(ClienteGw2.CopiaVieja(clave, out var json));
        Assert.Equal("[]", System.Text.Encoding.UTF8.GetString(json));
        // Pero no se da por fresca: la lectura la usa y pide la nueva aparte
        Assert.False(ClienteGw2.SirveLaGuardada(ClienteGw2.RutaPersonajes, clave, DateTime.UtcNow, out _));
    }

    [Theory]
    [InlineData("Selvas Brisbanas", "Selvas Brisbanas", "Punto de Ruta de Mrot Boru", "Punto de Ruta de Mrot Boru")]
    [InlineData("Tequatl el Sombrío", "Pantano de las Centellas", "Punto de Ruta de Costa Astillada", "Pantano de las Centellas · Punto de Ruta de Costa Astillada")]
    public void El_mapa_no_se_repite_si_el_evento_se_llama_igual(string evento, string mapa, string punto, string esperado) =>
        Assert.Equal(esperado, VentanaAlfa.TextoDonde(evento, (punto, mapa), "x"));

    [Fact]
    public void Sin_punto_de_ruta_el_grupo_no_se_repite() => Assert.Equal("", VentanaAlfa.TextoDonde("Invasiones", null, "Invasiones"));
}
