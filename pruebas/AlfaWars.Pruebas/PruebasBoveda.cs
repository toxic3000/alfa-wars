using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Comercio;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.4.6: tienda de la Bóveda del Brujo y todas las páginas del Bazar.</summary>
public class PruebasBoveda
{
    private const string Tienda = """
    [
      { "id": 1, "item_id": 19976, "item_count": 1, "type": "Normal", "cost": 9, "purchased": 10, "purchase_limit": 60 },
      { "id": 2, "item_id": 68332, "item_count": 1, "type": "Normal", "cost": 8, "purchased": 0, "purchase_limit": 100 },
      { "id": 3, "item_id": 5000, "item_count": 1, "type": "Featured", "cost": 500, "purchased": 1, "purchase_limit": 1 },
      { "id": 4, "item_id": 6000, "item_count": 5, "type": "Legacy", "cost": 20 }
    ]
    """;

    private static List<OfertaBoveda> Leer() => OfertaBoveda.Leer(JsonDocument.Parse(Tienda).RootElement);

    [Fact]
    public void Lee_la_tienda_y_cuanto_queda()
    {
        var t = Leer();
        Assert.Equal(4, t.Count);
        Assert.Equal(50, t[0].Quedan);
        Assert.Equal(0, t[2].Quedan);                    // la destacada ya comprada
        Assert.Null(t[3].Limite);                        // sin «purchased» ni límite: ilimitada
        Assert.Equal(int.MaxValue, t[3].Quedan);
        Assert.Equal(5, t[3].Cantidad);
    }

    [Theory]
    [InlineData("Saco de monedas (1 de oro)", 10_000L)]
    [InlineData("Saco de monedas (10 de oro)", 100_000L)]
    [InlineData("Moneda mística", null)]
    public void Sabe_cuanto_oro_da_un_saco(string nombre, long? cobre) => Assert.Equal(cobre, OfertaBoveda.OroDeSaco(nombre));

    [Fact]
    public void Ordena_por_oro_por_aclamacion()
    {
        var cat = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos = { new(19976, "Moneda mística", "Trophy", "Rare", 0, "", false), new(68332, "Saco de monedas (1 de oro)", "Container", "Fine", 0, "", true),
                        new(5000, "Silla", "Trophy", "Exotic", 0, "", true), new(6000, "Cosa ligada", "Trophy", "Rare", 0, "", true) },
        };
        cat.Indexar();
        var precios = new Dictionary<int, PrecioBazar> { [19976] = new(19976, 17_000, 18_000, 100_000, 100_000, DateTime.Now) };
        var r = TiendaBoveda.Calcular(cat, Leer().Where(o => o.Quedan > 0), precios);
        Assert.Equal(new[] { 19976, 68332 }, r.Select(x => x.Oferta.Objeto));       // lo ligado sin oro no sale
        Assert.Equal(Math.Floor(17_000 * 0.85) / 9, r[0].OroPorAclamacion, 3);        // 1.605 cobres por aclamación
        Assert.Equal(10_000 / 8.0, r[1].OroPorAclamacion, 3);                        // 12 p 50 c
    }

    [Fact]
    public async Task Pide_todas_las_paginas_del_bazar()
    {
        // 450 órdenes: 200 + 200 + 50
        var pedidas = new List<int>();
        var r = await Bazar.TodasLasPaginas(i => { pedidas.Add(i); return Task.FromResult(Enumerable.Range(0, i < 2 ? 200 : 50).ToList()); });
        Assert.Equal(450, r.Count);
        Assert.Equal(new[] { 0, 1, 2 }, pedidas);
    }

    [Fact]
    public async Task Con_una_pagina_exacta_no_se_queda_colgado()
    {
        var r = await Bazar.TodasLasPaginas(i => Task.FromResult(i == 0 ? Enumerable.Range(0, 200).ToList() : new List<int>()));
        Assert.Equal(200, r.Count);
    }
}
