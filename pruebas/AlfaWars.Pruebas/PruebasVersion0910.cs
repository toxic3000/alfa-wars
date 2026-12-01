using AlfaWars.Datos;
using AlfaWars.Instalacion;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.10: «0.9.10» es más nueva que «0.9.9» (como texto saldría al revés).</summary>
public class PruebasVersion0910
{
    [Fact]
    public void El_instalador_sabe_que_la_0_9_10_es_mas_nueva()
    {
        Assert.True(Motor.EsMasNueva("0.9.10", "0.9.9"));
        Assert.False(Motor.EsMasNueva("0.9.9", "0.9.10"));
        Assert.True(Motor.EsMasNueva("1.0.0", "0.9.10"));
    }

    [Fact]
    public void Las_novedades_salen_en_orden_y_desde_la_que_viste()
    {
        var todas = new[] { new Novedad("0.9.8", "a", Array.Empty<string>()), new Novedad("0.9.10", "c", Array.Empty<string>()), new Novedad("0.9.9", "b", Array.Empty<string>()) };
        Assert.Equal(new[] { "0.9.10", "0.9.9" }, Novedades.Pendientes(todas, "0.9.8", "0.9.10").Select(n => n.Version));
        Assert.Equal(new[] { "0.9.10" }, Novedades.Pendientes(todas, "0.9.9", "0.9.10").Select(n => n.Version));
        Assert.Empty(Novedades.Pendientes(todas, "0.9.10", "0.9.10"));
    }
}
