using AlfaWars.Datos;
using AlfaWars.Eventos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.4.1: nombres de eventos y jefes como en la wiki oficial en español.</summary>
public class PruebasNombresOficiales
{
    [Theory]
    [InlineData("Great Jungle Wurm", "Gran sierpe de la selva")]
    [InlineData("Triple Trouble", "Problema x3")]
    [InlineData("Golem Mark II", "Gólem de la Inquisa serie II")]
    [InlineData("Modniir Ulgoth", "Ulgoth modniir")]
    [InlineData("Thunderhead Keep", "Torre del Trueno")]
    [InlineData("Doomlore Shrine", "Santuario Maldito")]
    [InlineData("Dawn", "Alba")]
    [InlineData("Day: Securing Verdant Brink", "Día: asegurar el Umbral Verdeante")]
    [InlineData("Aspenwood", "Barranco de Aspenwood")]
    [InlineData("Dragonstorm", "Tormenta Dracónica")]
    public void Los_nombres_son_los_oficiales(string ingles, string oficial) => Assert.Equal(oficial, Calendario.Nombre(ingles));

    [Fact]
    public void Hoy_y_Eventos_llaman_igual_a_los_jefes()
    {
        // Los jefes de la pestaña Hoy tienen el mismo nombre que en Eventos
        foreach (var (ingles, id) in new[] { ("Great Jungle Wurm", "great_jungle_wurm"), ("Triple Trouble", "triple_trouble_wurm"), ("Golem Mark II", "inquest_golem_mark_ii"),
                                             ("Modniir Ulgoth", "modniir_ulgoth"), ("Tequatl the Sunless", "tequatl_the_sunless"), ("Megadestroyer", "megadestroyer") })
            Assert.Equal(Calendario.Nombre(ingles), Diarios.Jefes.Single(j => j.id == id).nombre);
    }
}
