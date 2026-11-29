using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.3.6: rutas sin huecos («sin fuente conocida» solo cuando de verdad no se sabe).</summary>
public class PruebasRutas2
{
    // Ids altos para no chocar con los datos reales que se cargan al indexar
    private const int Vial = 9_100_001, Pegote = 9_100_002, Arma = 9_100_003, Trofeo = 9_100_004, Espiritu = 9_100_005,
        Experimento = 9_100_006, Dragonita = 9_100_007, Tique = 9_100_008, Obsidiana = 9_100_009, Mineral = 9_100_010,
        Hondo = 9_100_100;

    private static Catalogo Nuevo()
    {
        var c = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos = new()
            {
                new(Vial, "Vial de esencia", "CraftingMaterial", "Ascended", 0, "", true, "Se consigue jugando en los Fractales de la Niebla entre las escalas 1 y 20."),
                new(Pegote, "Pegote de esencia", "CraftingMaterial", "Ascended", 0, "", true, "Se consigue jugando en los Fractales de la Niebla entre las escalas 21 y 50."),
                new(Arma, "Arma", "Weapon", "Ascended", 80, "", true),
                new(Trofeo, "Trofeo de colección", "Trophy", "Exotic", 0, "", true, "Este objeto solo tiene valor cuando forma parte de una colección."),
                new(Espiritu, "Espíritu del experimento de Ocaso", "CraftingMaterial", "Exotic", 0, "", true, "Se recicla del experimento de Ocaso. Se utiliza para fabricar la espada."),
                new(Experimento, "Experimento \"Ocaso\"", "Weapon", "Exotic", 80, "", true, "Recicla esta arma para recibir su espíritu."),
                new(Dragonita, "Mineral de prueba", "CraftingMaterial", "Ascended", 0, "", true, "Se convierte en lingotes."),
                new(Tique, "Tique", "Consumable", "Rare", 0, "", true, "Llévale este tique a un historiador."),
                new(Obsidiana, "Esquirla de prueba", "CraftingMaterial", "Rare", 0, "", true),
                new(Mineral, "Mineral comerciable", "CraftingMaterial", "Basic", 0, "", false),
            },
            Recetas = new()
            {
                // Promociones que van y vuelven (como las de la Forja): 3 viales ↔ 1 pegote
                new(10, Vial, 3, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(Pegote, 1) }),
                new(11, Pegote, 1, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(Vial, 3) }),
                new(1, Arma, 1, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(Pegote, 1) }),
                new(2, Experimento, 1, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(Mineral, 10) }),
            },
            Logros = new()
            {
                new(1, "Colección del arma", "", Array.Empty<int>(), new[] { new Pedido(Trofeo, "Purifica la catedral y saquea esto del cofre.") }, 1, Tipo: "ItemSet"),
                // Como las precursoras: registra el experimento y recicla ese mismo experimento para sacar su espíritu
                new(2, "Ocaso II", "", Array.Empty<int>(), new[] { new Pedido(Experimento, ""), new Pedido(Espiritu, "") }, 2, Tipo: "ItemSet"),
            },
        };
        // Una cadena de 10 recetas: lo más hondo es un mineral que se compra en el Bazar
        for (int i = 0; i < 10; i++)
        {
            c.Objetos.Add(new(Hondo + i, $"Paso {i}", "CraftingMaterial", "Ascended", 0, "", true));
            c.Recetas.Add(new(100 + i, Hondo + i, 1, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(i == 9 ? Mineral : Hondo + i + 1, 1) }));
        }
        c.Indexar();
        c.Vendedores[Dragonita] = new() { new Venta("Historiador", new[] { new Precio(-Tique, null, 25) }) };
        c.Vendedores[Obsidiana] = new() { new Venta("Vendedor de karma", new[] { new Precio(2, null, 2100) }) };
        c.Fuentes[Dragonita] = "Sale a montones de los jefes del mundo.";
        c.Fuentes[Obsidiana] = "Cómprala con karma.";
        return c;
    }

    private static readonly Dictionary<int, int> Precios = new() { [Mineral] = 65 };

    [Fact]
    public void Un_ciclo_de_la_forja_no_deja_el_objeto_sin_fuente()
    {
        var r = new GeneradorRuta(Nuevo(), null, precios: Precios).Generar(Arma);
        Assert.DoesNotContain(GeneradorRuta.Recorrer(r), n => n.Fuente == Fuente.Desconocida);
        // Pegote ← 3 viales en la Forja; el vial no vuelve al pegote (ciclo): se dice de dónde sale
        var vial = GeneradorRuta.Recorrer(r).Single(n => n.Id == Vial);
        Assert.Equal(Fuente.Nota, vial.Fuente);
        Assert.Contains("Fractales", vial.Detalle);
        Assert.Empty(vial.Hijos);
    }

    [Fact]
    public void Lo_comerciable_en_el_limite_de_profundidad_se_compra_en_el_bazar()
    {
        var r = new GeneradorRuta(Nuevo(), null, precios: Precios).Generar(Hondo);
        var mineral = GeneradorRuta.Recorrer(r).Single(n => n.Id == Mineral);
        Assert.Equal(Fuente.Bazar, mineral.Fuente);
        Assert.Equal(65, mineral.Precio);
    }

    [Fact]
    public void El_texto_de_la_coleccion_es_una_fuente_y_no_se_repite()
    {
        var r = new GeneradorRuta(Nuevo(), null).GenerarLogro(1);
        var trofeo = r.Hijos.Single(h => h.Id == Trofeo);
        Assert.Equal(Fuente.Nota, trofeo.Fuente);
        Assert.Equal("Purifica la catedral y saquea esto del cofre.", trofeo.Detalle);
    }

    [Fact]
    public void Un_objeto_de_coleccion_suelto_dice_de_que_coleccion_es()
    {
        var r = new GeneradorRuta(Nuevo(), null).Generar(Trofeo);
        Assert.Equal(Fuente.Nota, r.Fuente);
        Assert.Contains("Purifica la catedral", r.Detalle);
        Assert.Contains("«Colección del arma»", r.Detalle);
    }

    [Fact]
    public void Se_recicla_del_experimento_lleva_al_experimento()
    {
        var r = new GeneradorRuta(Nuevo(), null).Generar(Espiritu);
        Assert.Equal(Fuente.Reciclar, r.Fuente);
        Assert.Equal(Experimento, r.Hijos.Single().Id);
    }

    [Fact]
    public void El_arma_que_se_registra_en_la_coleccion_es_la_misma_que_se_recicla()
    {
        var r = new GeneradorRuta(Nuevo(), null, precios: Precios).GenerarLogro(2);
        // Un solo experimento: 10 minerales, no 20
        Assert.Equal(10, GeneradorRuta.Recorrer(r).Where(n => n.Id == Mineral).Sum(n => n.Faltan));
        Assert.Equal(1, GeneradorRuta.Pasos(r).Single(p => p.Nodo.Id == Experimento).Cantidad);
        Assert.Single(GeneradorRuta.Recorrer(r), n => n.Reutilizado);
    }

    [Fact]
    public void La_nota_propia_gana_a_un_vendedor_que_cobra_con_objetos()
    {
        var r = new GeneradorRuta(Nuevo(), null).Generar(Dragonita, 500);
        Assert.Equal(Fuente.Nota, r.Fuente);
        Assert.Empty(r.Hijos);      // nada de 12.500 tiques
    }

    [Fact]
    public void Un_vendedor_que_cobra_en_monedas_se_queda_aunque_haya_nota()
    {
        // La cuenta de prueba tiene 10.000 de karma: 4 esquirlas a 2.100 sí le alcanzan
        var r = new GeneradorRuta(Nuevo(), Catalogos.Cuenta()).Generar(Obsidiana, 4);
        Assert.Equal(Fuente.Vendedor, r.Fuente);
        Assert.Equal(8_400, GeneradorRuta.CosteVendedores(r)[2]);
    }

    [Fact]
    public void Si_no_te_alcanzan_las_monedas_gana_la_nota()
    {
        // 10 esquirlas a 2.100 = 21.000 de karma: no le alcanzan (como 500 vales del festival por cada rubí de sangre)
        var r = new GeneradorRuta(Nuevo(), Catalogos.Cuenta()).Generar(Obsidiana, 10);
        Assert.Equal(Fuente.Nota, r.Fuente);
        Assert.Equal("Cómprala con karma.", r.Detalle);
    }

    [Theory]
    [InlineData("Se consigue jugando en los Fractales de la Niebla entre las escalas 1 y 20.", "Se consigue jugando en los Fractales de la Niebla entre las escalas 1 y 20.")]
    [InlineData("Dejado por Ñique Tresdedos en la Cima Seca.", "Dejado por Ñique Tresdedos en la Cima Seca.")]
    [InlineData("Trozos de légamo soltados por légamo de color rojo.", "Trozos de légamo soltados por légamo de color rojo.")]
    [InlineData("Se recicla a partir de equipo ascendido. Usa matrices estabilizadoras para crear cubos.", "Se recicla a partir de equipo ascendido.")]
    [InlineData("Se usa para crear un don. Se compra a la representante de la Alianza.", "Se compra a la representante de la Alianza.")]
    [InlineData("<c=@flavor>Completa el desafío contrarreloj de Mai Trin.</c>", "Completa el desafío contrarreloj de Mai Trin.")]
    public void La_descripcion_que_dice_de_donde_sale_se_usa(string descripcion, string esperado) =>
        Assert.Equal(esperado, GeneradorRuta.ComoSeConsigue(descripcion));

    [Theory]
    [InlineData("Este objeto solo tiene valor cuando forma parte de una colección.")]
    [InlineData("Ingrediente")]
    [InlineData("Se convierte en ladrillos de hematites.")]
    [InlineData("Combínalo en la Forja Mística con 2 cristales de visión y lo que sale de los Fractales.")]
    [InlineData("En la Forja Mística, combina un don de la flota, un don de Tarir y un don de la selva.")]
    [InlineData("Recicla esta arma para recibir su espíritu.")]
    [InlineData("")]
    [InlineData(null)]
    public void La_descripcion_que_no_dice_de_donde_sale_no_se_usa(string? descripcion) =>
        Assert.Null(GeneradorRuta.ComoSeConsigue(descripcion));
}


