using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.3: explicación de cada sección de Oro, y la paleta con personajes y monedas.</summary>
public class PruebasAyuda093
{
    private static readonly string[] Secciones = { "Resumen", "Vender", "Fabricar", "Reventa", "Bazar", "Seguimiento", "Gemas" };

    [Fact]
    public void En_Oro_primero_la_general_y_luego_la_de_cada_seccion()
    {
        var vistas = new HashSet<string>();
        Assert.Equal("Oro", Ayuda.Clave("Oro", "Vender", vistas));
        vistas.Add("Oro");
        Assert.Equal("Oro:Vender", Ayuda.Clave("Oro", "Vender", vistas));
        Assert.NotNull(Ayuda.De(Ayuda.Clave("Oro", "Vender", vistas), Ayuda.Novato, null, vistas));
        vistas.Add("Oro:Vender");
        Assert.Null(Ayuda.De(Ayuda.Clave("Oro", "Vender", vistas), Ayuda.Novato, null, vistas));
        Assert.NotNull(Ayuda.De(Ayuda.Clave("Oro", "Gemas", vistas), Ayuda.Novato, null, vistas));
    }

    [Fact]
    public void Las_demas_pestanas_no_cambian()
    {
        var vistas = new HashSet<string> { "Oro" };
        Assert.Equal("Hoy", Ayuda.Clave("Hoy", "Vender", vistas));
        Assert.Equal("Oro", Ayuda.Clave("Oro", null, new HashSet<string>()));
        Assert.Equal("Oro", Ayuda.Clave("Oro", "NoExiste", vistas));
    }

    [Fact]
    public void Todas_las_secciones_de_Oro_tienen_explicacion()
    {
        foreach (var s in Secciones)
            Assert.True(Ayuda.Pestanas.TryGetValue("Oro:" + s, out var x) && x.Length > 40, s);
    }

    [Fact]
    public void Las_monedas_no_se_recuerdan_en_recientes()
    {
        Assert.Empty(Paleta.Recordar(null, new("◉", "Karma: tienes 1,000", "Cartera", "moneda:2")));
        Assert.Single(Paleta.Recordar(null, new("⚔", "Toxica · nivel 80", "Personaje", "personaje:Toxica")));
    }

    [Fact]
    public void Personajes_por_nombre_o_por_profesion_en_ingles()
    {
        var pjs = new[] { ("Toxica", "Ranger"), ("Lobo Gris", "Guardian") };
        Assert.Equal("Toxica", Paleta.Mejores(pjs, p => p.Item1, Paleta.Palabras("toxi"), 2, p => p.Item2).Single().Item1);
        Assert.Equal("Lobo Gris", Paleta.Mejores(pjs, p => p.Item1, Paleta.Palabras("guardian"), 2, p => p.Item2).Single().Item1);
    }
}
