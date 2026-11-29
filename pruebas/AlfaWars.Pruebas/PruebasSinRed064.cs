using AlfaWars.Comercio;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.6.4: sin conexión no se inventa lo que se vende.</summary>
public class PruebasSinRed064
{
    private static readonly DateTime Ahora = new(2026, 11, 29, 5, 0, 0);
    private static PrecioBazar P(DateTime fecha, int oferta) => new(1, 1000, 1250, 5000, oferta, fecha);
    private static Reventas.Foto Foto(DateTime fecha) => new(fecha, new Dictionary<int, int> { [1] = 5000 });

    [Fact]
    public void Con_precios_nuevos_se_mide_lo_vendido()
    {
        var l = Reventas.ConMovimiento(new[] { P(Ahora, 4800) }, Foto(Ahora.AddMinutes(-20)), Ahora, false, out var desde);
        Assert.Equal(200, Assert.Single(l).Vendidos);
        Assert.NotNull(desde);
    }

    [Fact]
    public void Sin_conexion_no_se_mide()
    {
        var l = Reventas.ConMovimiento(new[] { P(Ahora, 5000) }, Foto(Ahora.AddMinutes(-20)), Ahora, true, out var desde);
        Assert.Null(Assert.Single(l).Vendidos);
        Assert.Null(desde);
    }

    [Fact]
    public void Con_precios_guardados_de_antes_de_la_foto_no_se_mide()
    {
        // Precio leído antes de la foto (viene del disco): no dice nada de lo vendido después
        var l = Reventas.ConMovimiento(new[] { P(Ahora.AddMinutes(-30), 5000) }, Foto(Ahora.AddMinutes(-20)), Ahora, false, out _);
        Assert.Null(Assert.Single(l).Vendidos);
    }

    [Fact]
    public void Una_foto_de_hace_menos_de_10_minutos_o_mas_de_un_dia_no_vale()
    {
        Reventas.ConMovimiento(new[] { P(Ahora, 4800) }, Foto(Ahora.AddMinutes(-5)), Ahora, false, out var a);
        Reventas.ConMovimiento(new[] { P(Ahora, 4800) }, Foto(Ahora.AddDays(-2)), Ahora, false, out var b);
        Assert.Null(a); Assert.Null(b);
    }
}
