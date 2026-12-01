using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.8: el nombre que oye el lector de pantalla en cada botón.</summary>
public class PruebasAcceso098
{
    [Theory]
    [InlineData("⧉ Código de chat", "Copia el enlace para pegarlo en el chat", "Código de chat")]   // su texto, no su ayuda
    [InlineData("⬇  Descargar enciclopedia", null, "Descargar enciclopedia")]                        // sin el icono del principio
    [InlineData("✕", "Dejar de vigilar", "Dejar de vigilar")]                                         // solo icono: su ayuda
    [InlineData("▲", null, "▲")]                                                                      // sin nada mejor, lo que hay
    [InlineData("Ir  →", null, "Ir  →")]
    [InlineData("", null, "")]
    public void Nombre_de_un_boton(string contenido, string? ayuda, string esperado) => Assert.Equal(esperado, NombreBoton.Nombre(contenido, ayuda));

    [Fact]
    public void Sin_contenido_de_texto_usa_la_ayuda()
    {
        Assert.Equal("Abrir su ficha", NombreBoton.Nombre(null, "Abrir su ficha"));
        Assert.Equal("", NombreBoton.Nombre(null, null));
    }
}
