using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.5.3: colecciones que se terminan solo con oro, y novedades y carteros.</summary>
public class PruebasConOro
{
    private const int Barata = 9_700_001, SinPrecio = 9_700_002, ConMoneda = 9_700_003, Col1 = 9_700_101, Col2 = 9_700_102, Col3 = 9_700_103, Hecha = 9_700_104;

    private static Catalogo Nuevo()
    {
        var c = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos =
            {
                new(Barata, "Espada barata", "Weapon", "Fine", 10, "", false), new(SinPrecio, "Rango 1", "Consumable", "Fine", 0, "", false),
                new(ConMoneda, "Cosa de karma", "Trophy", "Rare", 0, "", true),
            },
            Logros =
            {
                new(Col1, "Se compra", "", Array.Empty<int>(), new[] { new Pedido(Barata, "") }, 1, Tipo: "ItemSet", PuntosNivel: new[] { 5 }, Niveles: new[] { 1 }),
                new(Col2, "Nadie lo vende", "", Array.Empty<int>(), new[] { new Pedido(SinPrecio, "") }, 1, Tipo: "ItemSet"),
                new(Col3, "Con karma", "", Array.Empty<int>(), new[] { new Pedido(ConMoneda, "") }, 1, Tipo: "ItemSet"),
                new(Hecha, "Ya hecha", "", Array.Empty<int>(), new[] { new Pedido(Barata, "") }, 1, Tipo: "ItemSet"),
            },
        };
        c.Indexar();
        c.Vendedores[ConMoneda] = new() { new Venta("Karma", new[] { new Precio(2, null, 500) }) };
        return c;
    }

    [Fact]
    public void Solo_salen_las_que_se_terminan_con_oro()
    {
        var cuenta = new DatosCuenta { LogrosHechos = new() { Hecha } };
        var r = ColeccionesConOro.Calcular(Nuevo(), cuenta, new Dictionary<int, int> { [Barata] = 120 });
        var x = Assert.Single(r);                 // ni la que nadie vende, ni la de karma, ni la ya hecha
        Assert.Equal(Col1, x.Logro.Id);
        Assert.Equal(120, x.Oro);
    }

    [Fact]
    public void Con_monedas_que_tienes_tambien_sale()
    {
        // La de karma: si tienes 500 de karma, se puede terminar
        var cuenta = new DatosCuenta { LogrosHechos = new() { Hecha }, Cartera = new() { (2, 10_000) } };
        var r = ColeccionesConOro.Calcular(Nuevo(), cuenta, new Dictionary<int, int> { [Barata] = 120 });
        var k = r.Single(x => x.Logro.Id == Col3);
        Assert.Equal(500, k.Monedas[2]);
        Assert.False(k.SoloOro);
        Assert.True(r.Single(x => x.Logro.Id == Col1).SoloOro);
    }

    [Fact]
    public void Si_falta_nivel_de_artesania_dice_que_disciplina_subir()
    {
        var c = Nuevo();
        const int Fabricada = 9_700_010;
        c.Objetos.Add(new(Fabricada, "Espada fabricada", "Weapon", "Rare", 80, "", true));
        c.Recetas.Add(new(9_700_900, Fabricada, 1, new[] { "Huntsman" }, 400, new[] { new Ingrediente(Barata, 2) }));
        c.Logros.Add(new(9_700_105, "Con artesanía", "", Array.Empty<int>(), new[] { new Pedido(Fabricada, "") }, 1, Tipo: "ItemSet"));
        c.Indexar();
        var cuenta = new DatosCuenta { Personajes = new() { new Personaje("Pj", "Warrior", "Human", 80, 1, new() { new Disciplina("Huntsman", 100, true) }) } };
        var r = ColeccionesConOro.Calcular(c, cuenta, new Dictionary<int, int> { [Barata] = 120 });
        var x = r.Single(y => y.Logro.Id == 9_700_105);
        Assert.Equal(("Huntsman", 400), x.Disciplinas.Single());
        Assert.Equal(240, x.Oro);
        Assert.Equal(("Huntsman", 400, 1), ColeccionesConOro.QueSubir(r).Single());
    }

    [Fact]
    public void Un_objeto_sin_precio_no_cuenta_como_comprable()
    {
        var r = new GeneradorRuta(Nuevo(), null).GenerarLogro(Col2);
        Assert.False(GeneradorRuta.SoloConOro(r));
    }

    [Fact]
    public void Lee_que_objeto_da_cada_novedad_o_cartero()
    {
        var t = Desbloqueos.LeerTabla(JsonDocument.Parse("""[ { "id": 1, "unlock_item": [88124] }, { "id": 2 }, { "id": 3, "unlock_item": [5, 6] } ]""").RootElement, "unlock_item");
        Assert.Equal(new[] { 88124 }, t[1]);
        Assert.Empty(t[2]);
        Assert.Equal(new[] { 5, 6 }, t[3]);
    }
}
