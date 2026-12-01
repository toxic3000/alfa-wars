using AlfaWars.Comercio;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.17 (Hoy, Personajes y la revisión de la 0.9.16). Los datos van a la carpeta aislada de las pruebas.</summary>
public class PruebasHoy0917
{
    [Theory]
    [InlineData("PvE", "JcE")]
    [InlineData("PvP", "JcJ")]
    [InlineData("WvW", "McM")]
    [InlineData("Otro", "Otro")]
    public void Los_modos_de_la_Boveda_salen_en_espanol(string api, string es) => Assert.Equal(es, VentanaAlfa.Modo(api));

    [Fact]
    public void Cambiar_de_cuenta_con_un_historial_de_antes_no_mezcla_las_cuentas()
    {
        var d = Historial.D;
        var copia = (new SortedDictionary<string, long>(d.ValorCuenta), new Dictionary<string, int>(d.MetodoValor), d.Cuenta, new Dictionary<string, string>(d.CuentaDia));
        try
        {
            d.ValorCuenta.Clear(); d.MetodoValor.Clear(); d.CuentaDia.Clear();
            d.ValorCuenta["2026-11-20"] = 1_000; d.MetodoValor["2026-11-20"] = Historial.MetodoActual;   // de una versión anterior: sin cuenta por día
            Historial.DeLaCuenta("Cuenta.1111");
            d.CuentaDia.Clear(); d.Cuenta = null;   // como un archivo de la 0.9.15 sin «CuentaDia»…
            Historial.DeLaCuenta("Cuenta.1111");     // …de la cuenta A
            Historial.DeLaCuenta("Otra.2222");       // y ahora cambias a B
            Assert.Equal(0, Historial.Metodos["2026-11-20"]);   // el día de A no se compara con B
            Historial.DeLaCuenta("Cuenta.1111");     // vuelves a A
            Assert.Equal(Historial.MetodoActual, Historial.Metodos["2026-11-20"]);
        }
        finally
        {
            d.ValorCuenta.Clear(); foreach (var (k, v) in copia.Item1) d.ValorCuenta[k] = v;
            d.MetodoValor.Clear(); foreach (var (k, v) in copia.Item2) d.MetodoValor[k] = v;
            d.Cuenta = copia.Item3;
            d.CuentaDia.Clear(); foreach (var (k, v) in copia.Item4) d.CuentaDia[k] = v;
        }
    }
}
