using AlfaWars.Eventos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.6: tus eventos favoritos siguen siendo los mismos aunque la wiki cambie el orden de las fases.</summary>
public class PruebasFavoritos096
{
    private static Grupo G(string id, params (int clave, string nombre)[] fases) =>
        new(id, id, "Core Tyria", fases.ToDictionary(f => f.clave, f => new Fase(f.clave, f.nombre, "", null)), Array.Empty<(int, int)>(), Array.Empty<(int, int)>());

    [Fact]
    public void Los_de_antes_se_apuntan_con_su_nombre()
    {
        var favs = new HashSet<string> { "core-wb:3" };
        var nombres = new Dictionary<string, string>();
        Assert.True(Calendario.RepararFavoritos(favs, nombres, new[] { G("core-wb", (3, "Megadestroyer")) }));
        Assert.Equal("Megadestroyer", nombres["core-wb:3"]);
        Assert.False(Calendario.RepararFavoritos(favs, nombres, new[] { G("core-wb", (3, "Megadestroyer")) }));   // ya está: nada que guardar
    }

    [Fact]
    public void Si_la_wiki_reordena_se_sigue_al_evento_por_su_nombre()
    {
        var favs = new HashSet<string> { "core-wb:3" };
        var nombres = new Dictionary<string, string> { ["core-wb:3"] = "Megadestroyer" };
        var nueva = new[] { G("core-wb", (3, "Fire Elemental"), (4, "Megadestroyer")) };
        Assert.True(Calendario.RepararFavoritos(favs, nombres, nueva));
        Assert.Equal(new[] { "core-wb:4" }, favs);
        Assert.Equal("Megadestroyer", nombres["core-wb:4"]);
    }

    [Fact]
    public void Primero_en_su_grupo_y_si_no_en_otro()
    {
        var favs = new HashSet<string> { "a:1" };
        var nombres = new Dictionary<string, string> { ["a:1"] = "Evento" };
        Calendario.RepararFavoritos(favs, nombres, new[] { G("b", (1, "Evento")), G("a", (1, "Otro"), (2, "Evento")) });
        Assert.Equal(new[] { "a:2" }, favs);
        favs = new() { "a:1" }; nombres = new() { ["a:1"] = "Evento" };
        Calendario.RepararFavoritos(favs, nombres, new[] { G("a", (1, "Otro")), G("b", (5, "Evento")) });
        Assert.Equal(new[] { "b:5" }, favs);                                    // se movió de grupo en la wiki
    }

    [Fact]
    public void Si_ya_no_existe_se_queda_como_estaba()
    {
        var favs = new HashSet<string> { "a:1" };
        var nombres = new Dictionary<string, string> { ["a:1"] = "Retirado" };
        Assert.False(Calendario.RepararFavoritos(favs, nombres, new[] { G("a", (1, "Otro")) }));
        Assert.Equal(new[] { "a:1" }, favs);
    }

    [Fact]
    public void Sin_datos_de_eventos_no_toca_nada_y_limpia_nombres_sueltos()
    {
        var favs = new HashSet<string> { "a:1" };
        var nombres = new Dictionary<string, string> { ["a:1"] = "X", ["b:2"] = "quitado" };
        Assert.False(Calendario.RepararFavoritos(favs, nombres, Array.Empty<Grupo>()));
        Assert.True(Calendario.RepararFavoritos(favs, nombres, new[] { G("a", (1, "X")) }));
        Assert.False(nombres.ContainsKey("b:2"));
    }
}
