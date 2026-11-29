using System.Text.Json;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.3.7: vendedores que se leen bien de la wiki y se eligen con sentido.</summary>
public class PruebasVendedores
{
    private const int Esquirla = 9_200_001, Caja = 9_200_002, Don = 9_200_003, Engranaje = 9_200_004, Cetro = 9_200_005,
        Tique = 9_200_006, Pocion = 9_200_007, Ecto = 9_200_008;

    private static Catalogo Nuevo()
    {
        var c = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos = new()
            {
                new(Esquirla, "Esquirla de marca", "Trophy", "Ascended", 0, "", true),
                new(Caja, "Caja de marcas", "Container", "Ascended", 0, "", true),
                new(Don, "Don de prueba", "Trophy", "Legendary", 0, "", true),
                new(Engranaje, "Engranaje conmemorativo", "Gizmo", "Rare", 0, "", true, "Haz doble clic para cambiarlo por objetos."),
                new(Cetro, "Cetro de prueba", "Weapon", "Exotic", 80, "", true),
                new(Tique, "Tique de prueba", "Consumable", "Rare", 0, "", true, "Llévale este tique a un historiador."),
                new(Pocion, "Poción de prueba", "Consumable", "Fine", 0, "", false),
                new(Ecto, "Ecto de prueba", "CraftingMaterial", "Rare", 0, "", false),
            },
        };
        c.Indexar();
        c.Vendedores[Esquirla] = new() { new Venta("Intendente", new[] { new Precio(-Caja, null, 1) }, 10) };
        c.Vendedores[Pocion] = new() { new Venta("Tendero", new[] { new Precio(1, null, 100) }, 5) };
        // Como el Don de la ascensión: 4 engranajes (que no se sabe de dónde salen) o 25 reliquias fractales
        c.Vendedores[Don] = new()
        {
            new Venta("Engranaje", new[] { new Precio(-Engranaje, null, 4) }),
            new Venta("Relicario", new[] { new Precio(7, null, 25) }),
        };
        // Como el Cetro del héroe: 100 tiques o 50 tiques de escaramuza (moneda)
        c.Vendedores[Cetro] = new()
        {
            new Venta("Historiador", new[] { new Precio(-Tique, null, 100) }),
            new Venta("Intendente de escaramuzas", new[] { new Precio(15, null, 50) }),
        };
        c.Fuentes[Caja] = "Premio de las ligas de PvP.";
        return c;
    }

    [Fact]
    public void Una_oferta_de_10_por_1_pide_una_caja_por_cada_10()
    {
        var r = new GeneradorRuta(Nuevo(), null).Generar(Esquirla, 25);
        Assert.Equal(Fuente.Vendedor, r.Fuente);
        Assert.Equal(3, r.Hijos.Single(h => h.Id == Caja).Faltan);   // 25 esquirlas = 3 cajas, no 25
        Assert.Contains("da 10 por compra", r.Detalle);
    }

    [Fact]
    public void El_precio_en_oro_es_por_unidad()
    {
        var v = new Venta("Tendero", new[] { new Precio(1, null, 100) }, 5);
        Assert.Equal(20, v.Oro);
        Assert.Equal(3, v.Compras(11));
        var r = new GeneradorRuta(Nuevo(), null).Generar(Pocion, 10);
        Assert.Equal(200, GeneradorRuta.CosteVendedores(r)[1]);   // 2 compras de 100 cobres
    }

    [Fact]
    public void Gana_la_moneda_al_objeto_que_no_se_sabe_de_donde_sale()
    {
        var r = new GeneradorRuta(Nuevo(), null).Generar(Don);
        Assert.Equal("Relicario", r.Venta?.Vendedor);
        Assert.Empty(r.Hijos);
    }

    [Fact]
    public void Gana_la_moneda_al_pago_con_objetos()
    {
        var r = new GeneradorRuta(Nuevo(), null).Generar(Cetro);
        Assert.Equal("Intendente de escaramuzas", r.Venta?.Vendedor);
    }

    [Fact]
    public void El_pago_con_un_objeto_que_si_se_consigue_sigue_valiendo()
    {
        var c = Nuevo();
        c.Vendedores[Don] = new() { new Venta("Cambio", new[] { new Precio(-Ecto, null, 10) }) };
        var r = new GeneradorRuta(c, null, precios: new Dictionary<int, int> { [Ecto] = 3000 }).Generar(Don);
        Assert.Equal(Fuente.Vendedor, r.Fuente);
        Assert.Equal(Fuente.Bazar, r.Hijos.Single().Fuente);
    }

    [Fact]
    public void De_lo_que_puedes_pagar_gana_lo_mas_simple_y_barato()
    {
        // Como el Don de la ascensión: 500 reliquias + plata o 25 reliquias (aquí, karma de la cuenta de prueba)
        var c = Nuevo();
        c.Vendedores[Don] = new()
        {
            new Venta("Caro", new[] { new Precio(2, null, 5000), new Precio(1, null, 2520) }),
            new Venta("Barato", new[] { new Precio(2, null, 250) }),
        };
        var r = new GeneradorRuta(c, Catalogos.Cuenta()).Generar(Don);
        Assert.Equal("Barato", r.Venta?.Vendedor);
    }

    private static JsonElement Oferta(string json) => JsonDocument.Parse(json).RootElement;

    private static readonly Dictionary<string, int> Monedas = new() { ["Coin"] = 1, ["Fractal Relic"] = 7 };
    private static readonly Dictionary<string, int> ObjetosEn = new(StringComparer.OrdinalIgnoreCase) { ["Box of Grandmaster Marks"] = 81346 };

    [Fact]
    public void La_wiki_da_la_cantidad_y_el_objeto_con_que_se_paga()
    {
        var o = VendedoresWiki.LeerOferta(Oferta("""
            { "Has vendor": [ { "fulltext": "Lionguard" } ], "Has item quantity": [10], "Is historical": ["f"],
              "Has item cost": [ { "Has item value": { "item": ["1"] }, "Has item currency": { "item": ["Box of Grandmaster Marks"] } } ] }
            """), Monedas, ObjetosEn);
        Assert.NotNull(o);
        Assert.Equal(10, o!.Cantidad);
        Assert.Equal(-81346, o.Coste.Single().Moneda);
        Assert.Equal(10, o.AVenta().Cantidad);
    }

    [Fact]
    public void Una_oferta_retirada_no_se_usa()
    {
        var o = VendedoresWiki.LeerOferta(Oferta("""
            { "Has vendor": [ { "fulltext": "Festival" } ], "Is historical": [true],
              "Has item cost": [ { "Has item value": { "item": ["25"] }, "Has item currency": { "item": ["Fractal Relic"] } } ] }
            """), Monedas, ObjetosEn);
        Assert.Null(o);
    }

    [Fact]
    public void Una_moneda_que_no_se_conoce_queda_como_texto()
    {
        var o = VendedoresWiki.LeerOferta(Oferta("""
            { "Has vendor": [], "Has item cost": [ { "Has item value": { "item": ["3"] }, "Has item currency": { "item": ["Raro"] } } ] }
            """), Monedas, ObjetosEn);
        Assert.Equal(0, o!.Coste.Single().Moneda);
        Assert.Equal("Raro", o.Coste.Single().Texto);
        Assert.Equal(1, o.Cantidad);
    }

    [Theory]
    [InlineData(70797, "Umbral Verdeante")]
    [InlineData(74528, "Profundidades Enredadas")]
    [InlineData(96083, "Muerte del Dragón")]
    [InlineData(87557, "escaramuzas")]
    public void Los_dones_de_mapa_y_de_mcm_dicen_de_donde_salen(int id, string texto)
    {
        var c = Nuevo();
        Assert.Contains(texto, c.Fuentes[id]);
    }
}
