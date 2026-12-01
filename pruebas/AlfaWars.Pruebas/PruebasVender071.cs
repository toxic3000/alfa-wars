using AlfaWars.Comercio;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.7.1: qué vender, con precios.</summary>
public class PruebasVender071
{
    private static PrecioBazar P(int compra, int venta, int demanda = 5000) => new(7, compra, venta, demanda, 5000, DateTime.Now);

    [Fact]
    public void Se_pone_1_c_por_debajo_de_la_venta_mas_barata() => Assert.Equal(1099, Analisis.PrecioPoner(P(1000, 1100)));

    [Fact]
    public void Nunca_mas_de_un_25_por_ciento_sobre_la_mejor_oferta() => Assert.Equal(1250, Analisis.PrecioPoner(P(1000, 3000)));

    [Fact]
    public void Nunca_por_debajo_de_la_mejor_oferta() => Assert.Equal(1001, Analisis.PrecioPoner(P(1000, 1001)));

    [Fact]
    public void Sin_nadie_vendiendo_se_pone_un_25_por_ciento_encima() => Assert.Equal(1250, Analisis.PrecioPoner(P(1000, 0)));

    [Fact]
    public void Si_compensa_poco_dice_venderlo_ya_con_el_precio() =>
        Assert.Equal("véndelo ya: te pagan 10 p c/u", Analisis.MotivoVenta(P(1000, 1050), 0, 10));

    [Fact]
    public void Si_compensa_ponerlo_dice_a_cuanto_y_cuanto_mas() =>
        Assert.Equal("ponlo a la venta a 12 p 20 c c/u: ~18 p 70 c más que venderlo ya", Analisis.MotivoVenta(P(1000, 1221), 0, 10));

    [Fact]
    public void Con_horquilla_ancha_dice_lo_que_piden_y_que_casi_nadie_lo_paga()
    {
        var t = Analisis.MotivoVenta(P(1000, 3000), 0, 1);
        Assert.Contains("ponlo a la venta a 12 p 50 c c/u", t);
        Assert.Contains("piden 30 p", t);
    }

    [Fact]
    public void Con_poca_demanda_lo_dice() => Assert.StartsWith("poca demanda: ponlo a la venta a", Analisis.MotivoVenta(P(1000, 1100, demanda: 10), 0, 1));

    [Fact]
    public void Lo_que_guardas_para_tus_objetivos_va_delante() =>
        Assert.StartsWith("guardas 5 para tus objetivos · véndelo ya", Analisis.MotivoVenta(P(1000, 1050), 5, 10));

    [Fact]
    public void Las_incursiones_salen_con_su_nombre_oficial_en_espanol()
    {
        var nombres = AlfaWars.Datos.Diarios.Incursiones.Select(i => i.nombre).ToList();
        Assert.Contains("Ala 1 · Valle Espiritual", nombres);   // 1.2: por alas
        Assert.Contains("Ala 5 · Sala de las Cadenas", nombres);
        Assert.DoesNotContain("Hall of Chains", nombres);
    }
}
