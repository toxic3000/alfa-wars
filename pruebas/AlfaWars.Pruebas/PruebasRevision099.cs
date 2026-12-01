using AlfaWars.Datos;
using AlfaWars.Eventos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.9: lo que salió al revisar el código de la 0.9.5 a la 0.9.8.</summary>
public class PruebasRevision099
{
    private static Grupo G(string id, params (int clave, string nombre)[] fases) =>
        new(id, id, "Core Tyria", fases.ToDictionary(f => f.clave, f => new Fase(f.clave, f.nombre, "", null)), Array.Empty<(int, int)>(), Array.Empty<(int, int)>());

    [Fact]
    public void Dos_favoritos_que_se_intercambian_siguen_cada_uno_a_su_evento()
    {
        var favs = new HashSet<string> { "g:1", "g:2" };
        var nombres = new Dictionary<string, string> { ["g:1"] = "A", ["g:2"] = "B" };
        var wiki = new[] { G("g", (1, "B"), (2, "A")) };
        Assert.True(Calendario.RepararFavoritos(favs, nombres, wiki));
        Assert.Equal("A", nombres["g:2"]);
        Assert.Equal("B", nombres["g:1"]);
        // Quitar A (ahora en g:2) y repintar: B sigue de favorito y A no vuelve
        favs.Remove("g:2"); nombres.Remove("g:2");
        Calendario.RepararFavoritos(favs, nombres, wiki);
        Assert.Equal(new[] { "g:1" }, favs);
        Assert.Equal("B", nombres["g:1"]);
    }

    [Fact]
    public void Si_la_wiki_mete_una_fase_todos_se_corren_a_la_vez()
    {
        var favs = new HashSet<string> { "g:1", "g:2", "g:3" };
        var nombres = new Dictionary<string, string> { ["g:1"] = "A", ["g:2"] = "B", ["g:3"] = "C" };
        Calendario.RepararFavoritos(favs, nombres, new[] { G("g", (1, "Nueva"), (2, "A"), (3, "B"), (4, "C")) });
        Assert.Equal(new HashSet<string> { "g:2", "g:3", "g:4" }, favs);
        Assert.Equal(new[] { "A", "B", "C" }, new[] { nombres["g:2"], nombres["g:3"], nombres["g:4"] });
    }

    [Fact]
    public void Al_retransmitir_nunca_sale_el_nombre_de_verdad_de_tu_personaje()
    {
        var pjs = new[] { "Toxica", "Lobo" };
        Assert.Equal("Personaje 2", Privacidad.Personaje("Lobo", true, pjs));
        Assert.Equal("tu personaje", Privacidad.Personaje("Nuevo Pj", true, pjs));                 // creado o renombrado después
        Assert.Equal("tu personaje", Privacidad.Personaje("Toxica", true, Array.Empty<string>()));   // sin clave o sin permiso
        Assert.Equal("Toxica", Privacidad.Personaje("Toxica", false, pjs));                         // sin el modo, tal cual
    }

    [Fact]
    public void Con_muchos_personajes_cambiar_nombres_es_rapido()
    {
        var pjs = Enumerable.Range(1, 60).Select(i => $"Pj Número {i}").ToList();
        Assert.Equal("Personaje 60 ×2 · Banco", Privacidad.Texto("Pj Número 60 ×2 · Banco", pjs));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 2000; i++) Privacidad.Texto($"Pj Número {i % 60 + 1} ×1 · Almacén", pjs);
        Assert.True(sw.ElapsedMilliseconds < 1500, $"{sw.ElapsedMilliseconds} ms");                 // antes: miles de expresiones por texto
    }
}
