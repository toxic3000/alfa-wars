using AlfaWars.Datos;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.7: lo que lee el lector de pantalla en las listas (antes, el nombre del tipo y todos sus campos).</summary>
public class PruebasAcceso097
{
    [Fact]
    public void Filas_de_la_enciclopedia_y_objetivos()
    {
        Assert.Equal("Lingote de mithril, Material, ×250", new FilaVM(19684, "Lingote de mithril", "Basic", "Material", 0, "", "×250").ToString());
        Assert.Equal("Crepúsculo, 12 pasos · lo más barato, faltan ~400 o", new ObjetivoVM(30704, "Crepúsculo", "", 0.3, "12 pasos · lo más barato", "", "faltan ~400 o").ToString());
        Assert.DoesNotContain("{", new FilaVM(1, "X", "Basic", "Arma", 80, "https://render…", "").ToString());
    }

    [Fact]
    public void Comandos_de_la_paleta()
    {
        Assert.Equal("Oro: qué vender, Ir a", Paleta.Fijos.Single(c => c.Id == "oro:Vender").ToString());
    }
}
