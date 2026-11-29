using AlfaWars.Api;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.5.5: qué permisos de la API key usa Alfa Wars y qué falta.</summary>
public class PruebasPermisos
{
    [Fact]
    public void Pide_los_ocho_permisos_que_usa()
    {
        Assert.Equal(new[] { "account", "progression", "inventories", "characters", "builds", "wallet", "unlocks", "tradingpost" }, Permisos.Todos.Select(p => p.permiso));
        Assert.All(Permisos.Todos, p => Assert.False(string.IsNullOrWhiteSpace(p.para)));
    }

    [Fact]
    public void Dice_que_falta_y_para_que_sirve()
    {
        // Una clave hecha con las instrucciones antiguas
        var f = Permisos.Faltan(new[] { "account", "progression", "inventories", "characters" });
        Assert.Equal(new[] { "builds", "wallet", "unlocks", "tradingpost" }, f.Select(x => x.permiso));
        Assert.Contains("colección", f.Single(x => x.permiso == "unlocks").para);
    }

    [Fact]
    public void Con_todos_no_falta_nada() =>
        Assert.Empty(Permisos.Faltan(Permisos.Todos.Select(p => p.permiso.ToUpperInvariant())));
}
