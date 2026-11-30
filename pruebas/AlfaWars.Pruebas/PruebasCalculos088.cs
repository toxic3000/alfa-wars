using System.Text;
using AlfaWars.Comercio;
using AlfaWars.Eventos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.8: comisiones del Bazar, reventa, eventos que cruzan la medianoche y el calendario .ics.</summary>
public class PruebasCalculos088
{
    private static PrecioBazar P(int compra, int venta, int demanda = 5000, int oferta = 5000) => new(7, compra, venta, demanda, oferta, DateTime.Now);

    [Fact]
    public void La_comision_se_cobra_sobre_el_total_no_por_unidad()
    {
        // 250 a 1 c: antes 0 por redondear cada unidad hacia abajo; sobre el total, 212
        Assert.Equal(212, P(1, 2).NetoRapido(250));
        Assert.Equal(850, P(1000, 1100).NetoRapido(1));
    }

    [Fact]
    public void Sin_nadie_comprando_no_hay_reventa() => Assert.Equal(0, P(0, 50_000).Margen);

    [Fact]
    public void Si_la_oferta_crecio_no_se_sabe_cuantos_se_vendieron()
    {
        var ahora = DateTime.Now;
        var foto = new Reventas.Foto(ahora.AddHours(-2), new() { [7] = 10_000 });
        var p = new PrecioBazar(7, 1000, 1100, 50_000, 10_500, ahora);
        var lista = Reventas.ConMovimiento(new[] { p }, foto, ahora, false, out _);
        Assert.All(lista, r => Assert.Null(r.Vendidos));
    }

    [Fact]
    public void Un_evento_que_cruza_la_medianoche_utc_sale_una_sola_vez()
    {
        var dia = DateTime.UtcNow.Date;
        var cerca = Calendario.Proximos(dia.AddHours(23).AddMinutes(40), 1);
        Assert.Equal(cerca.Count, cerca.Select(o => (o.Clave, o.FinUtc)).Distinct().Count());
    }

    [Fact]
    public void El_cofre_de_la_desolacion_se_reconoce()
    {
        var g = Calendario.Grupos.FirstOrDefault(x => x.Nombre.Contains("Desolation"));
        if (g is null) return;   // sin datos de eventos en este equipo
        Assert.True(Calendario.CofreHecho(g, new[] { "the_desolation_heros_choice_chest" }));
    }

    [Fact]
    public void El_ics_tiene_lineas_cortas_fechas_gregorianas_y_el_aviso_elegido()
    {
        var ahora = DateTime.UtcNow;
        var fav = Calendario.Proximos(ahora, 24).Take(3).Select(o => o.Clave).ToList();
        var ics = Calendario.Ics(fav, ahora, 1, avisoMin: 10);
        foreach (var linea in ics.Split("\r\n")) Assert.True(Encoding.UTF8.GetByteCount(linea) <= 75, linea);
        if (fav.Count > 0)
        {
            Assert.Contains("TRIGGER:-PT10M", ics);
            Assert.Contains($"DTSTAMP:{ahora:yyyy}", ics);
        }
        Assert.DoesNotContain("TRIGGER:-PT5M", ics);
    }

    [Fact]
    public void Plegar_no_corta_una_letra_con_tilde()
    {
        var largo = "LOCATION:" + string.Concat(Enumerable.Repeat("Ñandú · ", 20));
        var r = Calendario.Plegar(largo + "\r\n", "\r\n");
        Assert.Equal(largo, r.Replace("\r\n ", "").TrimEnd('\r', '\n'));
        foreach (var l in r.Split("\r\n")) Assert.True(Encoding.UTF8.GetByteCount(l) <= 75);
    }
}
