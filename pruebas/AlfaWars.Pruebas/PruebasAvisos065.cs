using AlfaWars.Comercio;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.6.5: avisos para revender (orden superada, orden llenada, venta hecha).</summary>
public class PruebasAvisos065
{
    private static readonly DateTime Desde = new(2026, 11, 29, 5, 0, 0);
    private static PrecioBazar P(int compra, int venta) => new(7, compra, venta, 5000, 5000, DateTime.Now);

    [Fact]
    public void Orden_superada_dice_a_cuanto_subirla_si_aun_compensa()
    {
        var t = Avisos.TextoSuperada(new Orden(7, 990, 10, Desde, true), "Lingote", P(1000, 1250));
        Assert.Contains("súbela a 10 p 1 c", t);
        Assert.Contains("aún deja", t);
    }

    [Fact]
    public void Orden_superada_que_ya_no_compensa_lo_dice()
    {
        var t = Avisos.TextoSuperada(new Orden(7, 990, 10, Desde, true), "Lingote", P(1000, 1050));
        Assert.Contains("ya no deja beneficio", t);
    }

    [Fact]
    public void Venta_superada_dice_los_dos_precios()
    {
        var t = Avisos.TextoSuperada(new Orden(7, 1300, 10, Desde, false), "Lingote", P(1000, 1250));
        Assert.Contains("12 p 50 c", t);
        Assert.Contains("13 p", t);
    }

    [Fact]
    public void Avisa_solo_de_lo_nuevo_y_junta_por_objeto()
    {
        var h = new List<Transaccion>
        {
            new(7, 1001, 5, Desde.AddMinutes(2), true),
            new(7, 1001, 3, Desde.AddMinutes(3), true),
            new(8, 2000, 2, Desde.AddMinutes(4), false),
            new(9, 500, 1, Desde.AddMinutes(-10), true),   // de antes: no
        };
        var l = Avisos.Llenadas(h, Desde, id => $"obj{id}", id => id == 7 ? P(1000, 1250) : null);
        Assert.Equal(2, l.Count);
        Assert.Contains(l, x => x.texto.Contains("8 × obj7") && x.texto.Contains("ponlo a la venta a 12 p 49 c"));
        Assert.Contains(l, x => x.texto.Contains("💰 Vendiste 2 × obj8") && x.texto.Contains("36 p"));   // 4.000 c × 0,90 (lo que espera en la entrega)
    }
}
