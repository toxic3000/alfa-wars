using AlfaWars.Exploracion;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.8: los desafíos de héroe se guardan por su id de la API, no por su orden.</summary>
public class PruebasDesafios098
{
    [Theory]
    [InlineData("0-7", 1_000_007)]
    [InlineData("12-345", 1_012_345)]
    [InlineData("1-0", 1_001_000)]
    public void Id_estable(string api, int esperado) => Assert.Equal(esperado, Mapas.IdDesafio(api));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("7")]
    [InlineData("a-b")]
    [InlineData("1-2-3")]
    [InlineData("0-1000")]
    public void Sin_la_forma_esperada_no_hay_id(string? api) => Assert.Null(Mapas.IdDesafio(api));

    [Fact]
    public void El_progreso_por_orden_pasa_al_id_en_todos_tus_personajes()
    {
        var explorados = new Dictionary<string, HashSet<string>>
        {
            ["Toxica|15"] = new() { "4:1", "4:3", "0:12" },          // dos desafíos y un punto de ruta
            ["Lobo|15"] = new() { "4:2" },
            ["Toxica|28"] = new() { "4:1" },                          // otro mapa: no se toca
        };
        var deOrdenAId = new Dictionary<int, int> { [1] = 1_000_007, [2] = 1_000_008, [3] = 1_000_009 };
        Assert.True(Explorador.MigrarDesafios(explorados, 15, deOrdenAId));
        Assert.Equal(new HashSet<string> { "4:1000007", "4:1000009", "0:12" }, explorados["Toxica|15"]);
        Assert.Equal(new HashSet<string> { "4:1000008" }, explorados["Lobo|15"]);
        Assert.Equal(new HashSet<string> { "4:1" }, explorados["Toxica|28"]);
        Assert.False(Explorador.MigrarDesafios(explorados, 15, deOrdenAId));   // ya pasado: nada que guardar
    }

    [Fact]
    public void El_mapa_15_no_confunde_con_el_150()
    {
        var explorados = new Dictionary<string, HashSet<string>> { ["Toxica|150"] = new() { "4:1" } };
        Assert.False(Explorador.MigrarDesafios(explorados, 15, new Dictionary<int, int> { [1] = 1_000_001 }));
    }
}
