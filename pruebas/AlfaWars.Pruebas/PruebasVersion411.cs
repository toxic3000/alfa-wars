using AlfaWars.Exploracion;
using AlfaWars.Interfaz;
using Xunit;

namespace AlfaWars.Pruebas;

/// <summary>4.1.1: llegar a otro mapa sin depender del chat, y el lobo más claro.</summary>
public class PruebasVersion411
{
    [Fact]
    public void ElCodigoCopiadoExplicaQueEsEnlaceAlEnviarlo()
    {
        var t = Textos.ComoPegar("[&BN0HAAA=]", "Punto de Ruta de Vigilanorte");
        Assert.Contains("Enter, Ctrl+V y Enter", t);
        Assert.Contains("es normal", t);
        Assert.Contains("al enviarlo", t);
        Assert.Contains("[Punto de Ruta de Vigilanorte]", t);
    }

    [Fact]
    public void EnOtroMapaElCuadroMandaAlAroDorado()
    {
        Assert.Contains("(M)", PasoGuia.AbreElMapa);
        Assert.Contains("aro dorado", PasoGuia.AbreElMapa);
    }

    [Fact]
    public void ElLoboYaNoDejaPasarElFondo() => Assert.True(IconoLobo.OpacidadReposo >= 0.95);

    [Fact]
    public void AlLlegarAlMapaSeAnunciaCuantoQueda()
    {
        var p = new PasoGuia(EstadoGuia.Ir, "⛳", TipoPunto.Destino, "Gran sierpe de la selva", "", 130, 0, "", 0, null) { Reloj = "⏰ Empieza en 8 min" };
        var t = PasoGuia.AlLlegar("Bosque de Caledon", p);
        Assert.StartsWith("📣 Ya estás en Bosque de Caledon", t);
        Assert.Contains("130 m hasta Gran sierpe de la selva", t);
        Assert.Contains("Empieza en 8 min", t);
        Assert.Contains("¡Empieza Gran sierpe de la selva!", PasoGuia.AlEmpezar("Gran sierpe de la selva", true));
    }

    [Fact]
    public void ElCuadroDiceCuantoSeCaminaDesdeElPuntoDeRuta()
    {
        var wp = new Punto(TipoPunto.PuntoRuta, 1345, "Punto de Ruta de la Pérgola del Crepúsculo", 1000, 1000);
        Assert.Equal(" · 300 m a pie", PasoGuia.APie(wp, new Punto(TipoPunto.Destino, 1, "Sierpe", 1000, 1500)));
        Assert.Equal("", PasoGuia.APie(wp, new Punto(TipoPunto.Destino, 1, "Sin sitio", 0, 0)));
        Assert.Equal("", PasoGuia.APie(null, new Punto(TipoPunto.Destino, 1, "Sierpe", 1000, 1500)));
    }
}