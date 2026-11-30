using AlfaWars.Comercio;
using AlfaWars.Datos;
using AlfaWars.Objetivos;
using static AlfaWars.Pruebas.Catalogos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.7: lo que sobra de una tanda se aprovecha, y los bucles de recetas no cuelgan nada.</summary>
public class PruebasRutas087
{
    private const int Doble = 9_000_100, Parte = 9_000_101;

    /// <summary>«Doble» = 1 mango + 1 «parte»; «parte» = 1 mango. El mango se fabrica de 5 en 5.</summary>
    private static Catalogo ConDosMangos()
    {
        var c = Nuevo();
        c.Objetos.Add(new(Doble, "Doble", "Weapon", "Exotic", 80, "", false));
        c.Objetos.Add(new(Parte, "Parte", "CraftingMaterial", "Fine", 0, "", false));
        c.Recetas.Add(new(100, Doble, 1, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(Mango, 1), new Ingrediente(Parte, 1) }));
        c.Recetas.Add(new(101, Parte, 1, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(Mango, 1) }));
        c.Indexar();
        return c;
    }

    [Fact]
    public void Lo_que_sobra_de_una_tanda_cubre_otra_rama_y_no_se_paga_dos_veces()
    {
        var r = new GeneradorRuta(ConDosMangos(), null, modo: ModoRuta.Fabricar).Generar(Doble);
        var mangos = GeneradorRuta.Recorrer(r).Where(n => n.Id == Mango).ToList();
        // Una sola tanda de mangos (1 lingote): el segundo mango sale de lo que sobra de la primera
        var lingotes = GeneradorRuta.Recorrer(r).Where(n => n.Id == Lingote).Sum(n => n.Necesitas);
        Assert.Equal(1, lingotes);
        Assert.Contains(mangos, m => m.Reutilizado);
    }

    [Fact]
    public void Lo_que_sale_de_una_sobra_no_cuenta_como_avance()
    {
        var r = new GeneradorRuta(ConDosMangos(), null, modo: ModoRuta.Fabricar).Generar(Doble);
        Assert.Equal(0, Estado.Avance(r));
    }

    [Fact]
    public void Un_bucle_de_recetas_que_da_mas_de_lo_que_gasta_no_cuelga_fabricar_para_ganar()
    {
        var c = Nuevo();
        // Bucle → 2 Bucle con 1 Bucle: «sale más barato fabricarlo» y antes se llamaba a sí mismo sin fin
        c.Recetas.Add(new(200, Bucle, 2, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(Bucle, 1) }));
        c.Indexar();
        var precios = new Dictionary<int, PrecioBazar> { [Bucle] = new(Bucle, 10, 10, 100, 100, DateTime.Now) };
        var calc = new CosteFabricar(c, precios, _ => true);
        Assert.NotNull(calc.Coste(Bucle, false));
        var fab = calc.Fabricados(Bucle).ToList();
        Assert.True(fab.Count <= 1);
    }
}
