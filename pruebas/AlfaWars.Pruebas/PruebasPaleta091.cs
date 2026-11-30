using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.1: la paleta «¿Qué quieres hacer?» (Ctrl+K) y su glosario.</summary>
public class PruebasPaleta091
{
    private static readonly Comando[] Todos = Paleta.Fijos.Concat(Paleta.Glosario).ToArray();

    [Theory]
    [InlineData("vender", "oro:Vender")]
    [InlineData("VENDER", "oro:Vender")]
    [InlineData("jefes", "tab:Eventos")]
    [InlineData("world boss", "tab:Eventos")]
    [InlineData("backup", "accion:copia")]
    [InlineData("ajustes", "tab:Ajustes")]
    [InlineData("guias", "tab:Guias")]           // sin tilde también
    [InlineData("forja", "glosario:Forja Mística")]
    [InlineData("karma", "glosario:Karma")]
    [InlineData("api", "accion:clave")]
    public void Lo_que_escribes_lleva_a_lo_que_buscas(string texto, string id)
    {
        Assert.Equal(id, Paleta.Filtrar(Todos, texto)[0].Id);
    }

    [Fact]
    public void Sin_texto_salen_las_pestanas_y_no_el_glosario()
    {
        var r = Paleta.Filtrar(Todos, "  ");
        Assert.NotEmpty(r);
        Assert.Equal("tab:Inicio", r[0].Id);
        Assert.DoesNotContain(r, c => c.Explicacion is not null);
    }

    [Fact]
    public void Todas_las_palabras_tienen_que_coincidir()
    {
        Assert.Empty(Paleta.Filtrar(Todos, "vender xyzzy"));
        Assert.Contains(Paleta.Filtrar(Todos, "oro gemas"), c => c.Id == "oro:Gemas");
    }

    [Fact]
    public void Ids_unicos_y_glosario_completo()
    {
        Assert.Equal(Todos.Length, Todos.Select(c => c.Id).Distinct().Count());
        Assert.All(Paleta.Glosario, g => Assert.True(g.Explicacion is { Length: > 30 }, g.Texto));
        Assert.All(Paleta.Fijos, f => Assert.Null(f.Explicacion));
    }

    [Fact]
    public void Como_mucho_el_maximo()
    {
        Assert.True(Paleta.Filtrar(Todos, "a", 5).Count <= 5);
    }
}
