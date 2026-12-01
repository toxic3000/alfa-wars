using AlfaWars.Datos;
using AlfaWars.Interfaz;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.15: que se entienda cómo funciona Alfa Wars con el juego.</summary>
public class PruebasComoFunciona0915
{
    [Fact]
    public void Al_arrancar_con_Windows_lleva_su_marca()
    {
        Assert.Equal("\"C:\\A\\AlfaWars.exe\" /arranque", Arranque.Valor(@"C:\A\AlfaWars.exe"));
        Assert.False(Arranque.ConWindows);   // las pruebas no se abren con «/arranque»
    }

    [Theory]
    [InlineData("salir", "accion:salir")]
    [InlineData("panel", "accion:panel")]
    [InlineData("abrir solo", "accion:windows")]
    [InlineData("atajos", "accion:atajos")]
    public void Ctrl_K_encuentra_como_funciona(string texto, string id) =>
        Assert.Contains(Paleta.Filtrar(Paleta.Fijos, texto, 5), c => c.Id == id);

    [Fact]
    public void Lo_de_una_vez_al_dia_incluye_el_cordel() => Assert.Contains(46745, GeneradorRuta.UnaVezAlDia);
}
