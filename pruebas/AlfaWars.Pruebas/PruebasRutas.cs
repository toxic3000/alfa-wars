using AlfaWars.Objetivos;
using static AlfaWars.Pruebas.Catalogos;

namespace AlfaWars.Pruebas;

public class PruebasRutas
{
    [Fact]
    public void Una_receta_se_descompone_en_sus_ingredientes()
    {
        var r = new GeneradorRuta(Nuevo(), null, modo: ModoRuta.Fabricar).Generar(Espada);
        Assert.Equal(Fuente.Receta, r.Fuente);
        Assert.Contains(r.Hijos, h => h.Id == Lingote && h.Necesitas == 3);
        // 3 lingotes → 6 minerales
        Assert.Contains(GeneradorRuta.Recorrer(r), n => n.Id == Mineral && n.Necesitas == 6);
    }

    [Fact]
    public void Las_recetas_que_dan_varias_unidades_se_calculan_bien()
    {
        // 7 mangos, la receta da 5 por vez → 2 veces → 2 lingotes
        var r = new GeneradorRuta(Nuevo(), null, modo: ModoRuta.Fabricar).Generar(Mango, 7);
        Assert.Equal(2, r.Hijos.Single(h => h.Id == Lingote).Necesitas);
    }

    [Fact]
    public void Lo_que_ya_tienes_se_descuenta()
    {
        var cuenta = Cuenta(new() { [Lingote] = 2 });
        var r = new GeneradorRuta(Nuevo(), cuenta, modo: ModoRuta.Fabricar).Generar(Espada);
        var lingote = r.Hijos.Single(h => h.Id == Lingote);
        Assert.Equal(2, lingote.Tienes);
        Assert.Equal(1, lingote.Faltan);
    }

    [Fact]
    public void Si_ya_tienes_el_objeto_no_hay_pasos()
    {
        var r = new GeneradorRuta(Nuevo(), Cuenta(new() { [Espada] = 1 })).Generar(Espada);
        Assert.True(r.Hecho);
        Assert.Empty(GeneradorRuta.Pasos(r));
    }

    [Fact]
    public void Dos_objetivos_no_cuentan_dos_veces_el_mismo_material()
    {
        var cat = Nuevo();
        var cuenta = Cuenta(new() { [Lingote] = 3 });
        var reserva = new Dictionary<int, int>(cuenta.Objetos);
        var a = new GeneradorRuta(cat, cuenta, modo: ModoRuta.Fabricar, reserva: reserva).Generar(Espada);
        var b = new GeneradorRuta(cat, cuenta, modo: ModoRuta.Fabricar, reserva: reserva).Generar(Espada);
        Assert.Equal(3, a.Hijos.Single(h => h.Id == Lingote).Tienes);
        Assert.Equal(0, b.Hijos.Single(h => h.Id == Lingote).Tienes);
    }

    [Fact]
    public void Una_receta_que_se_usa_a_si_misma_no_cuelga_el_generador()
    {
        var r = new GeneradorRuta(Nuevo(), null, modo: ModoRuta.Fabricar).Generar(Bucle);
        Assert.True(GeneradorRuta.Recorrer(r).Count() < 50);
    }

    [Fact]
    public void Modo_comprar_compra_en_el_bazar_si_hay_precio()
    {
        var precios = new Dictionary<int, int> { [Espada] = 50_000 };
        var r = new GeneradorRuta(Nuevo(), null, precios: precios, modo: ModoRuta.Comprar).Generar(Espada);
        Assert.Equal(Fuente.Bazar, r.Fuente);
    }

    [Fact]
    public void Modo_barato_fabrica_si_sale_mas_barato()
    {
        // Espada en el Bazar: 50.000 · fabricarla: 3 lingotes (100) + mango (20) = 320
        var precios = new Dictionary<int, int> { [Espada] = 50_000, [Lingote] = 100, [Mineral] = 60, [Mango] = 20 };
        var r = new GeneradorRuta(Nuevo(), null, precios: precios).Generar(Espada);
        Assert.Equal(Fuente.Receta, r.Fuente);
    }

    [Fact]
    public void Modo_barato_compra_si_fabricar_es_mas_caro()
    {
        var precios = new Dictionary<int, int> { [Espada] = 100, [Lingote] = 1_000, [Mineral] = 600, [Mango] = 500 };
        var r = new GeneradorRuta(Nuevo(), null, precios: precios).Generar(Espada);
        Assert.Equal(Fuente.Bazar, r.Fuente);
    }

    [Fact]
    public void Con_partes_ligadas_compara_con_lo_que_si_tiene_precio()
    {
        // La legendaria vale 1.000.000 en el Bazar; fabricarla cuesta el precursor (1.000) + un don ligado sin precio
        var precios = new Dictionary<int, int> { [Legendaria] = 1_000_000, [Precursor] = 1_000 };
        var r = new GeneradorRuta(Nuevo(), null, precios: precios).Generar(Legendaria);
        Assert.Equal(Fuente.Receta, r.Fuente);   // fabricar (≥ 1.000) sale mucho más barato que comprarla (1.000.000)
    }

    [Fact]
    public void Avisa_si_ningun_personaje_tiene_el_nivel()
    {
        var r = new GeneradorRuta(Nuevo(), Cuenta(nivelArmero: 100), modo: ModoRuta.Fabricar).Generar(Espada);
        Assert.True(r.SinDisciplina);
        Assert.Contains("100", r.Detalle);
    }

    [Fact]
    public void Dice_que_personaje_puede_fabricarlo()
    {
        var r = new GeneradorRuta(Nuevo(), Cuenta(), modo: ModoRuta.Fabricar).Generar(Espada);
        Assert.Equal("Herrera", r.Artesano);
    }

    [Fact]
    public void Un_objeto_ligado_con_vendedor_se_compra_al_vendedor()
    {
        var r = new GeneradorRuta(Nuevo(), Cuenta()).Generar(Ficha);
        Assert.Equal(Fuente.Vendedor, r.Fuente);
        Assert.Equal(50, GeneradorRuta.CosteVendedores(r)[2]);
    }

    [Fact]
    public void Un_premio_de_coleccion_lleva_a_sus_pasos()
    {
        var r = new GeneradorRuta(Nuevo(), null).Generar(Premio);
        Assert.Equal(Fuente.Coleccion, r.Fuente);
        Assert.Equal(2, r.Hijos.Count);
        Assert.Contains(r.Hijos, h => h.Id == 0 && h.Nombre == "Habla con alguien");
    }

    [Fact]
    public void Los_pasos_marcados_a_mano_cuentan_como_hechos()
    {
        var r = new GeneradorRuta(Nuevo(), null, manuales: new[] { Mango.ToString() }, modo: ModoRuta.Fabricar).Generar(Espada);
        var mango = r.Hijos.Single(h => h.Id == Mango);
        Assert.True(mango.Hecho);
        Assert.True(mango.Manual);
    }

    [Fact]
    public void Los_pasos_del_mismo_material_se_juntan_y_suman()
    {
        var precios = new Dictionary<int, int> { [Mineral] = 10 };
        var r = new GeneradorRuta(Nuevo(), null, precios: precios, modo: ModoRuta.Fabricar).Generar(Espada);
        var mineral = GeneradorRuta.Pasos(r).Where(p => p.Nodo.Id == Mineral).ToList();
        Assert.Single(mineral);
        // 3 lingotes de la espada + 1 del mango = 4 lingotes → 8 minerales
        Assert.Equal(8, mineral[0].Cantidad);
    }

    [Fact]
    public void Los_pasos_van_por_fases_y_lo_ultimo_es_el_objetivo()
    {
        var r = new GeneradorRuta(Nuevo(), null, precios: new Dictionary<int, int> { [Mineral] = 10 }, modo: ModoRuta.Fabricar).Generar(Espada);
        var pasos = GeneradorRuta.Pasos(r);
        Assert.Equal(pasos.Select(p => p.Fase).OrderBy(f => f), pasos.Select(p => p.Fase));
        Assert.Equal(Espada, pasos[^1].Nodo.Id);
    }

    [Fact]
    public void La_lista_de_compras_suma_y_calcula_el_coste()
    {
        var precios = new Dictionary<int, int> { [Mineral] = 10 };
        var r = new GeneradorRuta(Nuevo(), null, precios: precios, modo: ModoRuta.Fabricar).Generar(Espada);
        var compra = GeneradorRuta.ListaCompra(r).Single();
        Assert.Equal(Mineral, compra.nodo.Id);
        Assert.Equal(80, GeneradorRuta.OroRestante(r));
    }

    [Theory]
    [InlineData(0, "0 c")]
    [InlineData(57, "57 c")]
    [InlineData(4_631, "46 p 31 c")]
    [InlineData(83_175_000, "8,317 o 50 p")]
    [InlineData(1_000, "10 p")]
    [InlineData(50_000, "5 o")]
    [InlineData(50_012, "5 o")]
    public void El_oro_se_escribe_como_en_el_juego(long cobre, string esperado) =>
        Assert.Equal(esperado, GeneradorRuta.Moneda(cobre).Replace('.', ','));
}
