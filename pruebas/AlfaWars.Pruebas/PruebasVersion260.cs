using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 2.6: rutas más realistas (los cofres de elección diarios no son vendedores; monedas de mapa de HoT con su nota).</summary>
public class PruebasVersion260
{
    private const int Polvo = 69432, Cofre = 9_200_001, Raro = 9_200_002, CofreHeroe = 9_200_003;

    private static Catalogo Cat()
    {
        var cat = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos =
            {
                new(Polvo, "Montón de polvo áurico", "CraftingMaterial", "Rare", 0, "", true),
                new(Cofre, "Valle Áurico: Cofre de elección del comandante", "Container", "Rare", 0, "", true),
                new(CofreHeroe, "Valle Áurico: Cofre de elección del héroe", "Container", "Rare", 0, "", true),
                new(Raro, "Algo sin nota", "Trophy", "Rare", 0, "", true),
            },
        };
        cat.Indexar();
        // Como los guarda la wiki: «abrir el cofre» aparece como un vendedor que cobra 1 cofre; y el cofre, a cambio de karma y el cofre diario
        cat.Vendedores[Polvo] = new() { new Venta("Auric Basin: Commander's Choice Chest", new[] { new Precio(-Cofre, null, 1) }) };
        cat.Vendedores[Raro] = new() { new Venta("Auric Basin: Commander's Choice Chest", new[] { new Precio(-Cofre, null, 1) }) };
        cat.Vendedores[Cofre] = new() { new Venta("Gharr Leadclaw/Bulk Exchanges", new[] { new Precio(2, null, 777), new Precio(-CofreHeroe, null, 1) }) };
        return cat;
    }

    [Fact]
    public void Un_cofre_de_eleccion_no_es_un_vendedor()
    {
        Assert.True(GeneradorRuta.EsCofreDeEleccion(new Venta("Dragon's Stand: Commander's Choice Chest", Array.Empty<Precio>())));
        Assert.False(GeneradorRuta.EsCofreDeEleccion(new Venta("Gharr Leadclaw/Bulk Exchanges", Array.Empty<Precio>())));
        // Antes: 150 polvos → 150 cofres del comandante → 150 cofres diarios del héroe. Ahora: su nota (se recoge en el Valle Áurico)
        var r = new GeneradorRuta(Cat(), null).Generar(Polvo, 150);
        Assert.Equal(Fuente.Nota, r.Fuente);
        Assert.Contains("Valle Áurico", r.Detalle);
        Assert.DoesNotContain(GeneradorRuta.Recorrer(r), n => n.Id == Cofre || n.Id == CofreHeroe);
        // Sin nota tampoco se toma el cofre por un vendedor
        Assert.NotEqual(Fuente.Vendedor, new GeneradorRuta(Cat(), null).Generar(Raro, 10).Fuente);
    }

    [Fact]
    public void Revision_un_logro_que_da_3_no_da_250_y_el_coste_en_texto_es_un_objeto()
    {
        const int Mineral = 46682, OtroCofre = 9_200_010;
        var cat = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos = { new(Mineral, "Mineral cristalino", "CraftingMaterial", "Rare", 0, "", true), new(OtroCofre, "Cofre", "Container", "Rare", 0, "", true) },
            Logros = { new(2357, "Guerrero de ensueño", "", new[] { Mineral }, Array.Empty<Pedido>(), 3) },
        };
        cat.Indexar();
        // Lo que guarda la wiki sin id: «1 Tangled Depths: Commander's Choice Chest» (texto)
        cat.Vendedores[Mineral] = new() { new Venta("Gharr Leadclaw/Bulk Exchanges", new[] { new Precio(0, "Tangled Depths: Commander's Choice Chest", 1) }) };
        var muchos = new GeneradorRuta(cat, null).Generar(Mineral, 250);
        Assert.Equal(Fuente.Nota, muchos.Fuente);   // ni el logro (da 3, una vez) ni el cofre: la nota
        Assert.Contains("Heart of Thorns", muchos.Detalle);
        Assert.Equal(Fuente.Coleccion, new GeneradorRuta(cat, null).Generar(Mineral, 1).Fuente);   // para uno solo, el logro sigue valiendo
    }

    [Fact]
    public void Las_notas_de_la_2_6_estan()
    {
        var cat = Catalogos.Nuevo();
        foreach (var id in new[] { 69432, 69392, 69434, 46682, 74356, 95380 })
            Assert.True(cat.Fuentes.TryGetValue(id, out var n) && n.Length > 30, $"falta la nota de {id}");
        Assert.Contains("reciclar armas reclamadas", cat.Fuentes[74356]);
        Assert.Contains("Temporadas de los dragones", cat.Fuentes[95380]);
    }
}
