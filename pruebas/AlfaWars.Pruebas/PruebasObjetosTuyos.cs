using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.4.3: lo que llevas puesto, la armería legendaria y la entrega del Bazar también son tuyos.</summary>
public class PruebasObjetosTuyos
{
    private const int Anillo = 9_300_001, Polvo = 9_300_002;

    private static DatosCuenta Cuenta() => new()
    {
        Objetos = new() { [Anillo] = 2, [Polvo] = 300 },
        Ubicaciones = new()
        {
            [Anillo] = new() { ("Tosiic" + DatosCuenta.Puesto, 1), (DatosCuenta.Armeria, 1) },
            [Polvo] = new() { ("Banco", 250), (DatosCuenta.Entrega, 50) },
        },
    };

    [Theory]
    [InlineData("Tosiic (puesto)", true)]
    [InlineData("Armería legendaria", true)]
    [InlineData("Entrega del Bazar", false)]
    [InlineData("Banco", false)]
    [InlineData("Tosiic", false)]       // en las bolsas del personaje sí se puede vender
    public void No_se_sugiere_vender_lo_puesto_ni_la_armeria(string lugar, bool noSeVende) =>
        Assert.Equal(noSeVende, DatosCuenta.NoSeVende(lugar));

    [Fact]
    public void Cuenta_las_unidades_que_no_se_venden()
    {
        var c = Cuenta();
        Assert.Equal(2, c.NoVendibles(Anillo));
        Assert.Equal(0, c.NoVendibles(Polvo));
        Assert.Equal(0, c.NoVendibles(123));
    }

    [Fact]
    public void Una_ruta_usa_lo_que_llevas_puesto_y_lo_de_la_entrega()
    {
        var cat = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos = new() { new(Anillo, "Anillo", "Trinket", "Ascended", 80, "", true), new(Polvo, "Polvo", "CraftingMaterial", "Rare", 0, "", false) },
        };
        cat.Indexar();
        var r = new GeneradorRuta(cat, Cuenta()).Generar(Anillo);
        Assert.Equal(Fuente.Tienes, r.Fuente);
        var p = new GeneradorRuta(cat, Cuenta()).Generar(Polvo, 300);
        Assert.Equal(300, p.Tienes);   // 250 del banco + 50 que esperan en la entrega
    }
}
