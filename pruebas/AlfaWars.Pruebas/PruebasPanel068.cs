using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.6.8: el panel del juego y la bandeja.</summary>
public class PruebasPanel068
{
    [Fact]
    public void La_bandeja_dice_el_oro_y_el_reinicio() =>
        Assert.Equal("Alfa Wars · 12 o 34 p · reinicio en 3 h 05 min", Panel.TextoBandeja(false, false, 123400, new TimeSpan(3, 5, 0)));

    [Fact]
    public void Sin_clave_la_bandeja_no_inventa_oro() =>
        Assert.Equal("Alfa Wars · reinicio en 0 h 45 min", Panel.TextoBandeja(false, false, null, TimeSpan.FromMinutes(45)));

    [Fact]
    public void La_bandeja_dice_si_el_panel_esta_oculto_o_atravesable()
    {
        Assert.StartsWith("Alfa Wars (panel oculto)", Panel.TextoBandeja(true, true, null, TimeSpan.FromHours(1)));
        Assert.StartsWith("Alfa Wars (atravesable)", Panel.TextoBandeja(true, false, null, TimeSpan.FromHours(1)));
    }

    [Fact]
    public void El_texto_de_la_bandeja_nunca_pasa_de_63_caracteres() =>
        Assert.True(Panel.TextoBandeja(true, true, 99_999_999_999, TimeSpan.FromHours(23.9)).Length <= 63);
}
