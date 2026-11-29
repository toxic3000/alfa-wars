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
