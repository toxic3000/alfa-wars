using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.4.9: lo que viene en una caja (libro de recetas, cofre…) sale de abrirla.</summary>
public class PruebasCajas
{
    private const int Hoja = 9_500_001, Libro = 9_500_002, CofreRaro = 9_500_003, Cofre = 9_500_004, Meta = 9_500_005;

    private static Catalogo Nuevo()
    {
        var c = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos =
            {
                new(Hoja, "Receta: Insignia de prueba", "Consumable", "Masterwork", 0, "", true),
                new(Libro, "Libro de recetas de prueba", "Container", "Ascended", 0, "", true),
                new(CofreRaro, "Cofre raro", "Container", "Rare", 0, "", true),
                new(Cofre, "Cofre que contiene la hoja", "Container", "Rare", 0, "", true),
                new(Meta, "Valle Áurico: Cofre de elección del héroe", "Container", "Rare", 0, "", true),
            },
        };
        c.Indexar();
        c.Vendedores[Libro] = new() { new Venta("Intendente", new[] { new Precio(32, null, 1000) }) };
        return c;
    }

    [Fact]
    public void Lo_que_viene_en_una_caja_sale_de_abrirla()
    {
        var c = Nuevo();
        // El cofre raro no se sabe de dónde sale; el libro, sí (vendedor): se elige el libro
        c.ContenidoEn[Hoja] = new() { CofreRaro, Libro };
        var r = new GeneradorRuta(c, null).Generar(Hoja, 2);
        Assert.Equal(Fuente.Abrir, r.Fuente);
        Assert.Contains("Libro de recetas de prueba", r.Detalle);
        var libro = Assert.Single(r.Hijos);
        Assert.Equal(Libro, libro.Id);
        Assert.Equal(2, libro.Faltan);
        Assert.Equal(Fuente.Vendedor, libro.Fuente);
        Assert.Equal("Abre la caja para sacar Receta: Insignia de prueba ×2", GeneradorRuta.Pasos(r).Last().Texto);
    }

    [Fact]
    public void Una_caja_que_contiene_a_otra_que_la_contiene_no_hace_ciclo()
    {
        var c = Nuevo();
        c.ContenidoEn[Hoja] = new() { Cofre };
        c.ContenidoEn[Cofre] = new() { Hoja };
        var r = new GeneradorRuta(c, null).Generar(Hoja);
        Assert.Equal(Fuente.Abrir, r.Fuente);
        Assert.Equal(Fuente.Desconocida, r.Hijos.Single().Fuente);   // el cofre no vuelve a la hoja
    }

    [Fact]
    public void Sin_caja_conocida_sigue_sin_fuente() =>
        Assert.Equal(Fuente.Desconocida, new GeneradorRuta(Nuevo(), null).Generar(Hoja).Fuente);

    [Fact]
    public void El_cofre_de_un_metaevento_dice_como_se_consigue()
    {
        var r = new GeneradorRuta(Nuevo(), null).Generar(Meta);
        Assert.Equal(Fuente.Nota, r.Fuente);
        Assert.Contains("meta-evento de Valle Áurico", r.Detalle);
    }
}
