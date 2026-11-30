namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.6: horas de reinicio.</summary>
public class PruebasGuardado086
{
    [Fact]
    public void Los_reinicios_caen_en_su_hora_exacta()
    {
        var (diario, semanal) = Estado.ProximosReinicios();
        var du = diario.ToUniversalTime(); var su = semanal.ToUniversalTime();
        Assert.Equal(TimeSpan.Zero, du.TimeOfDay);                      // 00:00 UTC, sin segundos sueltos
        Assert.Equal(new TimeSpan(7, 30, 0), su.TimeOfDay);             // 07:30 UTC
        Assert.Equal(DayOfWeek.Monday, su.DayOfWeek);
        Assert.True(du > DateTime.UtcNow && du <= DateTime.UtcNow.AddDays(1));
        Assert.True(su > DateTime.UtcNow && su <= DateTime.UtcNow.AddDays(7));
    }
}
