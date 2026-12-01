using AlfaWars.Guias;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.10: lo que salió al revisar el panel del juego.</summary>
public class PruebasPanel0910
{
    [Fact]
    public void Tu_perfil_de_antes_del_PvP_se_guarda_en_disco()
    {
        var p = new Progreso { PerfilActivo = "Completo" };
        p.PerfilAntesCompetitivo = p.PerfilActual();
        p.PerfilActivoAntesCompetitivo = p.PerfilActivo;
        var r = Progreso.Deserializar(Progreso.Serializar(p))!;      // cerraste en McM y vuelves a abrir
        Assert.NotNull(r.PerfilAntesCompetitivo);
        Assert.Equal("Completo", r.PerfilActivoAntesCompetitivo);
        Assert.Null(Progreso.Deserializar("{}")!.PerfilAntesCompetitivo);   // de una versión anterior: nada que devolver
    }

    [Fact]
    public void El_motor_de_guias_se_puede_parar()
    {
        var m = new MotorGuia();
        m.Iniciar(new Guia { Id = "g", Titulo = "G", Pasos = new() { new Paso { Texto = "a" }, new Paso { Texto = "b" } } }, 1);
        Assert.NotNull(m.Guia);
        m.Detener();
        Assert.Null(m.Guia);
        Assert.Equal(0, m.Indice);
    }
}
