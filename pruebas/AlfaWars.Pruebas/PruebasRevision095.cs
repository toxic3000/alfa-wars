using AlfaWars.Comercio;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.5: lo que salió al revisar el código de la 0.9.1 a la 0.9.4.</summary>
public class PruebasRevision095
{
    [Fact]
    public void Esta_semana_no_compara_con_dias_contados_de_otra_forma()
    {
        var hoy = DateTime.Now;
        string D(int dias) => hoy.AddDays(-dias).ToString("yyyy-MM-dd");
        var serie = new SortedDictionary<string, long> { [D(8)] = 20_000_000, [D(3)] = 10_000_000, [D(0)] = 10_500_000 };
        var metodos = new Dictionary<string, int> { [D(3)] = Historial.MetodoActual, [D(0)] = Historial.MetodoActual };
        Assert.Equal(-9_500_000, Historial.Diferencia(serie, 7));                   // sin métodos: como antes (la bajada falsa)
        // Solo con días contados igual; y desde la 0.9.11, sin un día de hace 7 o más no hay «semana» (antes salían 3 días como si lo fuera)
        Assert.Null(Historial.Diferencia(serie, 7, metodos));
        metodos[D(8)] = Historial.MetodoActual;
        Assert.Equal(-9_500_000, Historial.Diferencia(serie, 7, metodos));
        Assert.Null(Historial.Diferencia(serie, 7, new Dictionary<string, int> { [D(0)] = Historial.MetodoActual }));   // un solo día
    }
}
