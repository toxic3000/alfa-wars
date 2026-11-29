using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.4.8: las recetas que tu cuenta aún no conoce se aprenden antes de fabricar.</summary>
public class PruebasRecetasAprender
{
    private const int Don = 9_400_001, Polvo = 9_400_002, Hoja = 9_400_003, Pocion = 9_400_004, Arma = 9_400_005;
    private const int RecetaDon = 9_400_101, RecetaPocion = 9_400_102, RecetaArma = 9_400_103;

    private static Catalogo Nuevo()
    {
        var c = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos =
            {
                new(Don, "Don de prueba", "Trophy", "Legendary", 0, "", true), new(Polvo, "Polvo", "CraftingMaterial", "Rare", 0, "", false),
                new(Hoja, "Receta: Don de prueba", "Consumable", "Masterwork", 0, "", true), new(Pocion, "Poción", "Consumable", "Fine", 0, "", false),
                new(Arma, "Arma doble", "Weapon", "Exotic", 80, "", true),
            },
            Recetas =
            {
                new(RecetaDon, Don, 1, new[] { "Weaponsmith" }, 400, new[] { new Ingrediente(Polvo, 10) }),
                new(RecetaPocion, Pocion, 1, new[] { "Chef" }, 100, new[] { new Ingrediente(Polvo, 1) }),
                new(RecetaArma, Arma, 1, new[] { "Weaponsmith" }, 400, new[] { new Ingrediente(Don, 2) }),
            },
        };
        c.Indexar();
        c.PonerRecetasAprender(new() { [RecetaDon] = Hoja }, new[] { RecetaPocion });
        c.Vendedores[Hoja] = new() { new Venta("Miyani", new[] { new Precio(23, null, 1) }) };
        return c;
    }

    private static DatosCuenta Cuenta(HashSet<int>? conocidas, int hojas = 0) => new()
    {
        RecetasConocidas = conocidas,
        Objetos = hojas > 0 ? new() { [Hoja] = hojas } : new(),
        Ubicaciones = hojas > 0 ? new() { [Hoja] = new() { ("Banco", hojas) } } : new(),
    };

    private static readonly Dictionary<int, int> Precios = new() { [Polvo] = 100, [Pocion] = 10_000 };

    [Fact]
    public void Si_no_conoces_la_receta_la_ruta_pide_su_hoja()
    {
        var r = new GeneradorRuta(Nuevo(), Cuenta(new()), precios: Precios).Generar(Don);
        var hoja = Assert.Single(r.Hijos, h => h.Id == Hoja);
        Assert.True(hoja.AprendeReceta);
        Assert.Equal(Fuente.Vendedor, hoja.Fuente);
        Assert.Contains("aprende la receta", r.Detalle);
    }

    [Fact]
    public void Si_la_conoces_no()
    {
        var r = new GeneradorRuta(Nuevo(), Cuenta(new() { RecetaDon }), precios: Precios).Generar(Don);
        Assert.DoesNotContain(r.Hijos, h => h.Id == Hoja);
        Assert.DoesNotContain("aprende", r.Detalle);
    }

    [Fact]
    public void Sin_permiso_unlocks_no_se_supone_nada()
    {
        var r = new GeneradorRuta(Nuevo(), Cuenta(null), precios: Precios).Generar(Don);
        Assert.DoesNotContain(r.Hijos, h => h.Id == Hoja);
    }

    [Fact]
    public void Si_ya_tienes_la_hoja_solo_hay_que_usarla()
    {
        var r = new GeneradorRuta(Nuevo(), Cuenta(new(), hojas: 1), precios: Precios).Generar(Don);
        Assert.Contains("que ya tienes", r.Detalle);
        Assert.Equal(Fuente.Tienes, r.Hijos.Single(h => h.Id == Hoja).Fuente);
    }

    [Fact]
    public void La_hoja_se_pide_una_vez_aunque_se_fabrique_varias()
    {
        // El arma pide 2 dones: se fabrican 2 veces, pero la receta se aprende una
        var r = new GeneradorRuta(Nuevo(), Cuenta(new() { RecetaArma }), precios: Precios).Generar(Arma);
        Assert.Equal(1, GeneradorRuta.Recorrer(r).Count(n => n.Id == Hoja));
        Assert.Equal(1, GeneradorRuta.Recorrer(r).Where(n => n.Id == Hoja).Sum(n => n.Necesitas));
    }

    [Fact]
    public void Una_receta_por_descubrir_lo_dice()
    {
        var c = Nuevo();
        var r = new GeneradorRuta(c, Cuenta(new()), precios: new Dictionary<int, int> { [Polvo] = 100 }, modo: ModoRuta.Fabricar).Generar(Pocion);
        Assert.Equal(Fuente.Receta, r.Fuente);
        Assert.Contains("por descubrir", r.Detalle);
    }

    [Fact]
    public void Una_hoja_que_ensena_varias_recetas_se_pide_una_vez()
    {
        // Como la de la mochila ascendida: la misma hoja enseña la receta del don y la del arma
        var c = Nuevo();
        c.PonerRecetasAprender(new() { [RecetaDon] = Hoja, [RecetaArma] = Hoja }, Array.Empty<int>());
        var r = new GeneradorRuta(c, Cuenta(new()), precios: Precios).Generar(Arma);
        Assert.Equal(1, GeneradorRuta.Recorrer(r).Count(n => n.Id == Hoja));
    }

    [Fact]
    public void Una_caja_de_recetas_de_precursora_dice_de_donde_sale()
    {
        var c = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos = { new(Don, "Precursora", "Weapon", "Exotic", 80, "", true), new(Polvo, "Polvo", "CraftingMaterial", "Rare", 0, "", false),
                        new(Hoja, "Caja de recetas: Precursora", "Container", "Rare", 0, "", true) },
            Recetas = { new(RecetaDon, Don, 1, new[] { "Weaponsmith" }, 400, new[] { new Ingrediente(Polvo, 1) }) },
        };
        c.Indexar();
        c.PonerRecetasAprender(new() { [RecetaDon] = Hoja }, Array.Empty<int>());
        var hoja = new GeneradorRuta(c, Cuenta(new()), precios: Precios).Generar(Don).Hijos.Single(h => h.Id == Hoja);
        Assert.Equal(Fuente.Nota, hoja.Fuente);
        Assert.Contains("colección", hoja.Detalle);
    }
}
