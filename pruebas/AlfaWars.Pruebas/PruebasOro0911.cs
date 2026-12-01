using AlfaWars.Comercio;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.11: lo que salió al revisar las cuentas del Bazar y del oro.</summary>
public class PruebasOro0911
{
    [Fact]
    public void Las_cantidades_negativas_se_escriben_bien()
    {
        Assert.Equal("−58 p", GeneradorRuta.Moneda(-5_800));          // antes «0 c»
        Assert.Equal("−1 o 23 p", GeneradorRuta.Moneda(-12_300));
        Assert.Equal("−45 c", GeneradorRuta.Moneda(-45));
        Assert.Equal("1 o 23 p", GeneradorRuta.Moneda(12_300));
    }

    [Fact]
    public void Una_reventa_que_no_vendio_nada_no_sale_la_primera_ni_entra_en_el_plan()
    {
        var ahora = DateTime.Now;
        var foto = new Reventas.Foto(ahora.AddMinutes(-30), new() { [1] = 5000, [2] = 5000, [3] = 5000 });
        var precios = new[]
        {
            new PrecioBazar(1, 1000, 1300, 5000, 5000, ahora),   // igual: ninguno vendido
            new PrecioBazar(2, 1000, 1300, 5000, 4990, ahora),   // 10 vendidos
            new PrecioBazar(3, 1000, 1300, 5000, 5100, ahora),   // subió: no se sabe
        };
        var lista = Reventas.ConMovimiento(precios, foto, ahora, false, out _);
        Assert.Equal(0, lista.Single(r => r.Id == 1).Vendidos);    // antes null, y puntuaba como el mejor
        Assert.Equal(10, lista.Single(r => r.Id == 2).Vendidos);
        Assert.Null(lista.Single(r => r.Id == 3).Vendidos);
        Assert.DoesNotContain(Reventas.Plan(lista, 10_000_000), r => r.Id == 1);
    }

    [Fact]
    public void Vender_ya_cuenta_como_mucho_lo_que_piden()
    {
        var p = new PrecioBazar(7, 50, 60, 120, 9000, DateTime.Now);
        Assert.Equal((long)Math.Floor(50 * 120 * 0.85), p.NetoRapido(1000));   // antes, los 1.000 a 50 c
        Assert.Equal((long)Math.Floor(50 * 100 * 0.85), p.NetoRapido(100));
    }

    [Fact]
    public void Lo_que_tienes_en_el_Bazar_cuenta_en_el_valor()
    {
        var ordenes = new[]
        {
            new Orden(1, 10_000, 50, DateTime.Now, true),     // compra: 50 o reservados
            new Orden(2, 1_000, 10, DateTime.Now, false),     // venta: 10.000 c, te llegará el 90 %
        };
        Assert.Equal(500_000 + 9_000, Analisis.EnOrdenes(ordenes));
        var v = new Valoracion(1_000_000, 200, 300, 0, new(), new(), EnBazar: 509_000);
        Assert.Equal(1_000_000 + 200 + 509_000, v.Total);
    }

    [Fact]
    public void El_valor_de_antes_no_se_compara_con_el_de_ahora()
    {
        // Contar el Bazar cambia el valor: los días contados de otra forma no se mezclan («desde ayer», «esta semana»)
        Assert.Equal(3, Historial.MetodoActual);
    }
}
