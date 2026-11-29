using AlfaWars.Comercio;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.6.2: los precios guardados se leen de los bytes, sin JsonDocument.</summary>
public class PruebasMemoria062
{
    [Fact]
    public void Lee_los_bytes_aunque_lleven_BOM_y_espacios()
    {
        var fecha = new DateTime(2026, 11, 29, 3, 30, 0, DateTimeKind.Local);
        var texto = Bazar.EscribirCompacto(new[] { new PrecioBazar(1, 2, 3, 4, 5, fecha) });
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF, (byte)' ', (byte)'\n' }.Concat(System.Text.Encoding.UTF8.GetBytes(texto)).ToArray();
        Assert.Equal(new PrecioBazar(1, 2, 3, 4, 5, fecha), Assert.Single(Bazar.LeerCompacto(bytes)!));
    }

    [Fact]
    public void Una_fila_incompleta_no_rompe_la_lectura()
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes("{\"v\":2,\"p\":[[1,2,3],[7,1,2,3,4,29000000]]}");
        Assert.Equal(7, Assert.Single(Bazar.LeerCompacto(bytes)!).Id);
    }

    [Fact]
    public void Treinta_mil_precios_se_leen_rapido()
    {
        var fecha = DateTime.Now;
        var texto = Bazar.EscribirCompacto(Enumerable.Range(1, 30_000).Select(i => new PrecioBazar(i, i, i + 1, 100, 100, fecha)));
        var bytes = System.Text.Encoding.UTF8.GetBytes(texto);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var l = Bazar.LeerCompacto(bytes)!;
        Assert.Equal(30_000, l.Count);
        Assert.True(sw.ElapsedMilliseconds < 500, $"{sw.ElapsedMilliseconds} ms");
    }
}
