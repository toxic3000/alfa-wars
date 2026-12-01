using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 1.8: las tarjetas plegadas se recuerdan por su título, sin las cifras que cambian.</summary>
public class PruebasVersion180
{
    [Theory]
    [InlineData("JEFES DEL MUNDO · 3 de 15 hoy", "JEFES DEL MUNDO")]
    [InlineData("JEFES DEL MUNDO · 7 de 15 hoy", "JEFES DEL MUNDO")]
    [InlineData("CONSEGUIDOS (12)", "CONSEGUIDOS")]
    [InlineData("RUTINA DIARIA", "RUTINA DIARIA")]
    [InlineData("TUS SESIONES (3)", "TUS SESIONES")]
    [InlineData("BÓVEDA DEL BRUJO · DIARIA", "BÓVEDA DEL BRUJO · DIARIA")]                                 // las tres Bóvedas son tarjetas distintas
    [InlineData("BÓVEDA DEL BRUJO · SEMANAL", "BÓVEDA DEL BRUJO · SEMANAL")]
    [InlineData("INCURSIONES · 4 de 30 encuentros esta semana", "INCURSIONES")]
    public void La_tarjeta_plegada_se_reconoce_aunque_cambien_sus_cifras(string titulo, string clave) =>
        Assert.Equal(clave, VentanaAlfa.ClaveTarjeta(titulo));
}
