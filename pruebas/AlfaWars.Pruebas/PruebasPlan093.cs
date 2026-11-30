using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.3: el plan avisa cuando se acaba el día o la semana de la Bóveda.</summary>
public class PruebasPlan093
{
    private static Boveda Falta(int hechas, int meta) => new(hechas, meta, false, new() { new("Mata 10 enemigos", "", 3, 10, 10, false) });

    [Fact]
    public void La_diaria_sube_y_avisa_si_el_dia_acaba_pronto()
    {
        var calma = PlanDeHoy.Calcular(new DatosPlan(true, true, "X", "Paso", Falta(1, 3), FaltaDiario: TimeSpan.FromHours(10)));
        var b = calma.Single(t => t.Titulo.StartsWith("Bóveda del Brujo diaria"));
        Assert.Equal(4, b.Prioridad);
        Assert.DoesNotContain("acaba", b.Titulo);

        var prisa = PlanDeHoy.Calcular(new DatosPlan(true, true, "X", "Paso", Falta(1, 3), FaltaDiario: TimeSpan.FromMinutes(130)));
        Assert.StartsWith("Bóveda del Brujo diaria", prisa[0].Titulo);           // antes que el objetivo
        Assert.Contains("el día acaba en 2 h 10 min", prisa[0].Titulo);
    }

    [Fact]
    public void La_semanal_solo_cuando_queda_menos_de_un_dia()
    {
        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true, "X", BovedaSemanal: Falta(2, 8), FaltaSemanal: TimeSpan.FromDays(3))),
            t => t.Titulo.Contains("semanal"));
        var r = PlanDeHoy.Calcular(new DatosPlan(true, true, "X", BovedaSemanal: Falta(2, 8), FaltaSemanal: TimeSpan.FromHours(5)));
        Assert.Contains(r, t => t.Titulo == "Bóveda semanal: te faltan 6 tareas · la semana acaba en 5 h" && t.Ir == Destino.Hoy);
    }

    [Fact]
    public void La_semanal_hecha_sin_reclamar_se_recuerda_siempre()
    {
        var r = PlanDeHoy.Calcular(new DatosPlan(true, true, "X", BovedaSemanal: new Boveda(8, 8, false, new()), FaltaSemanal: TimeSpan.FromDays(5)));
        Assert.Contains(r, t => t.Titulo == "Reclama el premio de la Bóveda del Brujo semanal");
        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true, "X", BovedaSemanal: new Boveda(8, 8, true, new()))), t => t.Titulo.Contains("semanal"));
    }

    [Theory]
    [InlineData(45, "45 min")]
    [InlineData(60, "1 h")]
    [InlineData(130, "2 h 10 min")]
    [InlineData(0.2, "1 min")]
    public void Duracion_legible(double minutos, string esperado) => Assert.Equal(esperado, PlanDeHoy.Duracion(TimeSpan.FromMinutes(minutos)));
}
