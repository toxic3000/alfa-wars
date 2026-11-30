using AlfaWars.Interfaz;
using AlfaWars.Juego;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.8: tipos de mapa de McM.</summary>
public class PruebasPanel088
{
    [Theory]
    [InlineData(14u)]   // Santuario de Obsidiana
    [InlineData(15u)]   // Filo de la Niebla
    public void Los_mapas_de_mcm_que_faltaban_se_dicen_mcm(uint tipo) => Assert.Equal(" · McM", Panel.TipoMapa(tipo));

    [Fact]
    public void El_filo_de_la_niebla_no_es_mundo_abierto()
    {
        var j = new EstadoJugador(1, 968, 0, 0, 0, 0, 1, "Toxica", 1, false, false, MapaTipo: 15);
        Assert.False(j.MundoAbierto);
        Assert.True((j with { MapaTipo = 5 }).MundoAbierto);
    }
}
