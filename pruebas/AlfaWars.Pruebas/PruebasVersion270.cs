using System.Text.Json;
using AlfaWars.Datos;
using AlfaWars.Objetivos;
using AlfaWars.Personajes;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 2.7: lo que encontró la revisión de la 2.1 a la 2.6.</summary>
public class PruebasVersion270
{
    [Fact]
    public void Las_monedas_que_la_wiki_escribe_distinto_se_reconocen()
    {
        Assert.Equal(new Precio(1, null, 2_500_000), VendedoresWiki.Resolver("Gold", 250));
        Assert.Equal(new Precio(1, null, 5_000), VendedoresWiki.Resolver("Silver", 50));
        Assert.Equal(new Precio(3, null, 8), VendedoresWiki.Resolver("Laurels", 8));
        Assert.Equal(new Precio(69, null, 500), VendedoresWiki.Resolver("Tale of Dungeon Delving", 500));
        Assert.Equal(new Precio(34, null, 51), VendedoresWiki.Resolver("Trade contract", 51));
        Assert.Equal(new Precio(33, null, 400), VendedoresWiki.Resolver("Ascended Shard of Glory", 400));
        Assert.Equal(new Precio(0, "Algo raro", 3), VendedoresWiki.Resolver("Algo raro", 3));   // lo que no se reconoce, como antes
        // Con la lista de la API (como en una consulta nueva): sin mayúsculas ni plurales
        Assert.Equal(new Precio(77, null, 5), VendedoresWiki.Resolver("unusual coins", 5, new Dictionary<string, int> { ["Unusual Coin"] = 77 }));
    }

    [Fact]
    public void El_oro_de_un_coste_en_texto_cuenta_en_lo_que_falta_comprar()
    {
        const int Savia = 9_300_001;
        var cat = new Catalogo { Fecha = DateTime.Now, Objetos = { new(Savia, "Savia concentrada", "CraftingMaterial", "Rare", 0, "", true) } };
        cat.Indexar();
        // Como lo guardaba la wiki: «250 Gold + 300,000 Karma» (el oro, en texto)
        cat.Vendedores[Savia] = new() { new Venta("Acolyte", new[] { VendedoresWiki.Resolver("Gold", 250), new Precio(2, null, 300_000) }) };
        var r = new GeneradorRuta(cat, null).Generar(Savia);
        Assert.Equal(Fuente.Vendedor, r.Fuente);
        Assert.Equal(2_500_000, GeneradorRuta.CosteVendedores(r).GetValueOrDefault(1));
        Assert.Equal(2_500_000, GeneradorRuta.OroRestante(r));
    }

    [Fact]
    public void Lo_que_no_admite_mejoras_no_pide_runa()
    {
        using var d = JsonDocument.Parse("""{"id":6470,"rarity":"Ascended","type":"Armor","flags":["NotUpgradeable"],"details":{"type":"Boots","infusion_slots":[]}}""");
        var obj = new Dictionary<int, JsonElement> { [6470] = d.RootElement.Clone() };
        var puesto = new List<Pieza> { new("Boots", 6470, Array.Empty<int>(), Array.Empty<int>(), null, null, "Equipped", Array.Empty<int>()) };
        Assert.DoesNotContain(RevisionEquipo.Revisar(puesto, obj), a => a.Tipo == RevisionEquipo.Runa);
    }

    [Fact]
    public void Una_pista_de_maestria_no_va_a_recientes()
    {
        var pista = new Comando("🎓", "Planeo · 3/5", "Tus maestrías", "cuenta:MAESTRÍAS#pista", "");
        Assert.Empty(Paleta.Recordar(null, pista));
        var fija = Paleta.Fijos.First(c => c.Id == "cuenta:MAESTRÍAS");
        Assert.Single(Paleta.Recordar(null, fija));
    }
}
