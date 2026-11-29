using AlfaWars.Comercio;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.4.4: la pestaña Cuenta valora como Oro y encuentra lo tuyo como la Enciclopedia.</summary>
public class PruebasCuenta
{
    [Fact]
    public void Un_precio_de_troleo_no_infla_el_valor()
    {
        // Saco de cuero: alguien lo pide a 1.473 o y la mejor compra es de 15 o
        var p = new PrecioBazar(8936, 150_000, 14_733_700, 5000, 3, DateTime.Now);
        var v = new ValorObjeto(new Objeto(8936, "Saco de cuero", "Bag", "Masterwork", 0, "", false), 23, p, "Banco ×23");
        Assert.True(v.Venta <= 23L * 150_000 * 125 / 100);     // como mucho un 25 % sobre la mejor compra
        Assert.True(v.Venta < p.NetoVenta(23) / 10);            // no a 1.473 o cada uno
    }

    private static Buscador Crear()
    {
        var c = new Catalogo
        {
            Objetos =
            {
                new Objeto(19721, "Pegote de ectoplasma", "CraftingMaterial", "Exotic", 0, "", false),
                new Objeto(19719, "Pegote inmenso de ectoplasma", "CraftingMaterial", "Exotic", 0, "", false),
                new Objeto(24277, "Montón de polvo cristalino", "CraftingMaterial", "Rare", 0, "", false),
            },
        };
        c.Indexar();
        return new Buscador(c, new Dictionary<int, string> { [19721] = "Glob of Ectoplasm", [19719] = "Massive Glob of Ectoplasm", [24277] = "Pile of Crystalline Dust" });
    }

    // Lo que tienes: el pegote y el polvo, no el pegote inmenso
    private static readonly HashSet<int> Tuyos = new() { 19721, 24277 };

    [Theory]
    [InlineData("glob of ectoplasm", 19721)]      // en inglés
    [InlineData("ectoplasma pegote", 19721)]      // en otro orden
    [InlineData("pegote de ectoplsma", 19721)]    // con una errata
    [InlineData("24277", 24277)]                  // por su número
    public void Donde_lo_tengo_entiende_como_la_enciclopedia(string texto, int id) =>
        Assert.Contains(id, Crear().Buscar(texto, o => Tuyos.Contains(o.Id)).resultados.Select(h => h.Objeto.Id));

    [Fact]
    public void Donde_lo_tengo_solo_busca_entre_lo_tuyo() =>
        Assert.DoesNotContain(19719, Crear().Buscar("ectoplasma", o => Tuyos.Contains(o.Id)).resultados.Select(h => h.Objeto.Id));
}

/// <summary>Pruebas de la 0.4.5: la reventa de la ficha con un precio que de verdad se paga.</summary>
public class PruebasReventa
{
    [Fact]
    public void Con_un_precio_de_troleo_la_reventa_no_se_dispara()
    {
        // Se compra a 15 o y alguien pide 1.473 o: la reventa «de papel» serían 1.237 o por unidad
        var p = new PrecioBazar(8936, 150_000, 14_733_700, 5000, 3, DateTime.Now);
        Assert.True(p.MargenListado > 12_000_000);
        Assert.Equal((int)Math.Floor(187_500 * 0.85) - 150_000, p.Margen);   // vendiendo a 18 o 75 p: casi nada
    }

    [Fact]
    public void En_un_mercado_sano_la_reventa_es_la_de_siempre()
    {
        var p = new PrecioBazar(19721, 1711, 1845, 400_000, 2_000_000, DateTime.Now);
        Assert.Equal(p.MargenListado, p.Margen);
    }
}
