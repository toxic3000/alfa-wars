using System.Text.Json;
using AlfaWars.Personajes;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 1.4: leer y escribir códigos de build y comparar tu build con la de una guía.</summary>
public class PruebasVersion140
{
    private static DatosBuild Datos()
    {
        var d = new DatosBuild();
        using var p = JsonDocument.Parse("""{"id":"Necromancer","code":8,"skills_by_palette":[[409,10533],[118,10527],[121,10541],[122,10544],[123,10547],[124,10549]]}""");
        d.CargarProfesion(p.RootElement);
        using var s1 = JsonDocument.Parse("""{"id":53,"major_traits":[1,2,3,4,5,6,7,8,9]}""");
        using var s2 = JsonDocument.Parse("""{"id":39,"major_traits":[11,12,13,14,15,16,17,18,19]}""");
        using var s3 = JsonDocument.Parse("""{"id":2,"major_traits":[21,22,23,24,25,26,27,28,29]}""");
        d.CargarEspecializacion(s1.RootElement); d.CargarEspecializacion(s2.RootElement); d.CargarEspecializacion(s3.RootElement);
        return d;
    }

    [Fact]
    public void Lee_el_codigo_de_ejemplo_de_la_wiki()
    {
        // Ejemplo de la wiki (Chat link format): nigromante, 3 × Epidemia (2 de tierra y 1 de agua)
        var c = CodigoBuild.Leer("[&DQg1OSc5AjkAAAAAmQEAAJkBAAAAAJkBAAAAAAAAAAAAAAAAAAAAAAAAAAA=]")!;
        Assert.Equal(8, c.Profesion);
        Assert.Equal(new[] { 53, 39, 2 }, c.Especializaciones.Select(e => e.spec));
        Assert.Equal(new[] { 1, 2, 3 }, c.Especializaciones[0].elecciones);   // 0x39: arriba, medio, abajo
        Assert.Equal(new[] { 0, 409, 409, 0, 0 }, c.PaletaTierra);
        Assert.Null(CodigoBuild.Leer("[&BH8HAAA=]"));   // un punto de ruta no es una build
        Assert.Null(CodigoBuild.Leer("hola"));
    }

    [Fact]
    public void Escribir_y_leer_da_la_misma_build()
    {
        var d = Datos();
        var mia = new BuildIds("Necromancer", new() { (53, new[] { 1, 5, 9 }), (39, new[] { 12, 14, 19 }), (2, new[] { 21, 26, 28 }) },
            new int?[] { 10527, 10533, 10541, 10544, 10547 }, Array.Empty<int>(), Array.Empty<int>());
        var codigo = d.Codificar(mia)!.Escribir();
        Assert.StartsWith("[&DQ", codigo);
        var leido = CodigoBuild.Leer(codigo)!;
        Assert.DoesNotContain(0, leido.PaletaTierra);                       // ninguna habilidad se quedó en blanco
        var vuelta = d.Resolver(leido)!;
        Assert.Equal(mia.Habilidades, vuelta.Habilidades);
        Assert.Equal(mia.Especializaciones.SelectMany(e => e.rasgos), vuelta.Especializaciones.SelectMany(e => e.rasgos));
        Assert.Empty(CompararBuild.Diferencias(vuelta, mia, (t, i) => $"{t}{i}"));
    }

    [Fact]
    public void Con_datos_a_medias_no_da_nada_por_igual()
    {
        var d = Datos();
        // Una especialización que los datos no conocen (tras un parche): no se traduce (antes sus rasgos salían como «iguales»)
        var otra = new CodigoBuild(8, new[] { (99, new[] { 1, 1, 1 }), (39, new[] { 1, 1, 1 }), (2, new[] { 1, 1, 1 }) }, new int[10], Array.Empty<int>(), Array.Empty<int>(), Array.Empty<int>());
        Assert.Null(d.Resolver(otra));
        // Una habilidad que la paleta no conoce: se avisa
        var paleta = new int[10]; paleta[0] = 9999;
        var rara = d.Resolver(otra with { Especializaciones = new[] { (53, new[] { 1, 1, 1 }), (0, new[] { 0, 0, 0 }), (0, new[] { 0, 0, 0 }) }, Paleta = paleta })!;
        Assert.Equal(1, rara.SinLeer);
        Assert.Contains(CompararBuild.Diferencias(rara, rara, (t, i) => ""), x => x.Contains("no se pudo leer"));
        // Y no se copia un código con una habilidad o un rasgo que no se conocen
        Assert.Null(d.Codificar(new BuildIds("Necromancer", new() { (53, new[] { 1, 5, 9 }) }, new int?[] { 123456, null, null, null, null }, Array.Empty<int>(), Array.Empty<int>())));
        Assert.Null(d.Codificar(new BuildIds("Necromancer", new() { (53, new[] { 77, 5, 9 }) }, new int?[5], Array.Empty<int>(), Array.Empty<int>())));
    }

    [Fact]
    public void Encuentra_la_build_entre_otros_enlaces_y_sin_relleno()
    {
        const string wiki = "DQg1OSc5AjkAAAAAmQEAAJkBAAAAAJkBAAAAAAAAAAAAAAAAAAAAAAAAAAA=";
        Assert.NotNull(CodigoBuild.Leer($"mira [&BH8HAAA=] y luego [&{wiki}] gracias"));
        Assert.NotNull(CodigoBuild.Leer("[&" + wiki.TrimEnd('=') + "]"));
    }

    [Fact]
    public void Dice_que_cambiar_para_llevar_la_de_la_guia()
    {
        var guia = new BuildIds("Necromancer", new() { (53, new[] { 1, 5, 9 }), (39, new[] { 11, 14, 17 }) },
            new int?[] { 10527, 10533, 10541, 10544, 10547 }, Array.Empty<int>(), Array.Empty<int>());
        var mia = new BuildIds("Necromancer", new() { (53, new[] { 2, 5, 9 }), (2, new[] { 21, 24, 27 }) },
            new int?[] { 10527, 10533, 10541, 10549, 10547 }, Array.Empty<int>(), Array.Empty<int>());
        var d = CompararBuild.Diferencias(guia, mia, (t, i) => $"{t}{i}");
        Assert.Contains(d, x => x.Contains("elige «traits1»") && x.Contains("llevas «traits2»"));
        Assert.Contains(d, x => x.Contains("especialización «specializations39»") && x.Contains("en vez de «specializations2»"));
        Assert.Contains(d, x => x.Contains("pon «skills10544»") && x.Contains("en vez de «skills10549»"));
        Assert.Equal(3, d.Count);
        Assert.Single(CompararBuild.Diferencias(guia, mia with { Profesion = "Guardian" }, (t, i) => ""));   // otra profesión: solo eso
    }

    [Fact]
    public void Lee_las_armas_de_los_codigos_nuevos()
    {
        var c = new CodigoBuild(8, new[] { (53, new[] { 1, 2, 3 }), (0, new[] { 0, 0, 0 }), (0, new[] { 0, 0, 0 }) }, new int[10], Array.Empty<int>(), Array.Empty<int>(), new[] { 90, 265 });
        var l = CodigoBuild.Leer(c.Escribir())!;
        Assert.Equal(new[] { 90, 265 }, l.Armas);
        Assert.Equal("Lanza", CodigoBuild.TiposArma[l.Armas[1]]);
    }
}
