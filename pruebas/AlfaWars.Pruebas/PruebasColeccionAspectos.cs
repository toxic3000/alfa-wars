using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.5.2: los pasos de colección que piden un aspecto o una mini.</summary>
[Collection("Desbloqueos")]
public class PruebasColeccionAspectos
{
    private const int Logro = 9_600_001, Barata = 9_600_002, Cara = 9_600_003, Ligada = 9_600_004, Mini = 9_600_005;

    private static Catalogo Nuevo()
    {
        var c = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos =
            {
                new(Barata, "Espada barata", "Weapon", "Fine", 10, "", false), new(Cara, "Espada cara", "Weapon", "Exotic", 80, "", false),
                new(Ligada, "Espada de premio", "Weapon", "Exotic", 80, "", true), new(Mini, "Mini de prueba", "MiniPet", "Rare", 0, "", false),
            },
            Logros = { new(Logro, "Coleccionista de espadas", "", Array.Empty<int>(), new[] { new Pedido(0, ""), new Pedido(0, ""), new Pedido(0, "") }, 3, Tipo: "ItemSet") },
        };
        c.Indexar();
        c.Vendedores[Ligada] = new() { new Venta("Intendente", new[] { new Precio(2, null, 500) }) };
        return c;
    }

    private static void Preparar() => Desbloqueos.PonerPasos(
        new() { [Logro] = new() { [0] = ('s', 100), [1] = ('s', 101), [2] = ('m', 7) } },
        new() { ["aspectos"] = new() { [100] = new[] { Cara, Barata } }, ["aspectos_ligados"] = new() { [101] = new[] { Ligada } },
                ["minis"] = new() { [7] = new[] { Mini } }, ["minis_ligados"] = new(), ["tintes"] = new() });

    [Fact]
    public void Los_pasos_de_aspecto_y_mini_tienen_objeto_y_fuente()
    {
        Preparar();
        try
        {
            var precios = new Dictionary<int, int> { [Barata] = 50, [Cara] = 9000, [Mini] = 200 };
            var r = new GeneradorRuta(Nuevo(), null, precios: precios).GenerarLogro(Logro);
            Assert.Equal(new[] { Barata, Ligada, Mini }, r.Hijos.Select(h => h.Id));       // la más barata; la ligada; la mini
            Assert.Equal(Fuente.Bazar, r.Hijos[0].Fuente);
            Assert.Equal(Fuente.Vendedor, r.Hijos[1].Fuente);
            Assert.Contains("Desbloquea el aspecto", r.Hijos[0].Detalle);
            Assert.Contains("Desbloquea la mini", r.Hijos[2].Detalle);
        }
        finally { Desbloqueos.PonerPasos(null, null); }
    }

    [Fact]
    public void Si_ya_tienes_el_objeto_falta_equiparlo()
    {
        Preparar();
        try
        {
            var cuenta = new DatosCuenta { Objetos = new() { [Cara] = 1 }, Ubicaciones = new() { [Cara] = new() { ("Banco", 1) } } };
            var r = new GeneradorRuta(Nuevo(), cuenta, precios: new Dictionary<int, int> { [Barata] = 50, [Cara] = 9000 }).GenerarLogro(Logro);
            var paso = r.Hijos[0];
            Assert.Equal(Cara, paso.Id);                       // el que ya tienes, aunque haya otro más barato
            Assert.True(paso.Faltan > 0);                      // no está hecho: hay que equiparlo
            Assert.Contains("equípalo", paso.Detalle);
        }
        finally { Desbloqueos.PonerPasos(null, null); }
    }

    [Fact]
    public void Un_paso_hecho_sigue_hecho()
    {
        Preparar();
        try
        {
            var cuenta = new DatosCuenta { PasosHechos = new() { [Logro] = new() { 0 } } };
            var r = new GeneradorRuta(Nuevo(), cuenta).GenerarLogro(Logro);
            Assert.Equal(Fuente.Tienes, r.Hijos[0].Fuente);
        }
        finally { Desbloqueos.PonerPasos(null, null); }
    }

    [Fact]
    public void Sin_objeto_conocido_el_paso_dice_que_aspecto_pide()
    {
        Desbloqueos.PonerPasos(new() { [Logro] = new() { [0] = ('s', 555) } }, new() { ["aspectos"] = new(), ["aspectos_ligados"] = new(), ["minis"] = new(), ["minis_ligados"] = new(), ["tintes"] = new() });
        try
        {
            typeof(Desbloqueos).GetField("_nombres", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
                .SetValue(null, new Dictionary<string, string> { ["s555"] = "Espada de la tormenta" });
            var r = new GeneradorRuta(Nuevo(), null).GenerarLogro(Logro);
            Assert.Equal("Desbloquea el aspecto «Espada de la tormenta»", r.Hijos[0].Nombre);
        }
        finally { Desbloqueos.PonerPasos(null, null); }
    }
}
