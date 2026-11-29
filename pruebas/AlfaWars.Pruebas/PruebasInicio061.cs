using AlfaWars.Guias;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.6.1: el objetivo que se enseña en Inicio y en el panel.</summary>
public class PruebasInicio061
{
    [Fact]
    public void Si_no_hay_activo_se_ensena_el_primero_que_sigues()
    {
        var p = new Progreso();
        p.Objetivos.AddRange(new[] { 74155, 81908 });
        Assert.Equal(74155, p.ObjetivoMostrado);
    }

    [Fact]
    public void Si_el_activo_ya_no_se_sigue_tambien()
    {
        var p = new Progreso { ObjetivoActivo = 5 };
        p.Objetivos.Add(81908);
        Assert.Equal(81908, p.ObjetivoMostrado);
    }

    [Fact]
    public void El_activo_manda_y_sin_objetivos_no_hay()
    {
        var p = new Progreso { ObjetivoActivo = 81908 };
        p.Objetivos.AddRange(new[] { 74155, 81908 });
        Assert.Equal(81908, p.ObjetivoMostrado);
        Assert.Null(new Progreso { ObjetivoActivo = 3 }.ObjetivoMostrado);
    }
}
