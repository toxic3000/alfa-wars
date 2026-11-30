using AlfaWars.Datos;
using AlfaWars.Guias;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.1: explicaciones para quien empieza, sin molestar a quien ya juega.</summary>
public class PruebasAyuda091
{
    [Fact]
    public void Quien_ya_usaba_Alfa_Wars_no_ve_nada_nuevo()
    {
        // progreso.json de la 0.9.0: no trae los campos nuevos
        var p = Progreso.Deserializar("""{ "AsistenteVisto": true, "UltimaPestana": "Oro" }""")!;
        Assert.Null(p.Experiencia);
        Assert.NotNull(p.AyudaVista);
        Assert.False(Ayuda.Mostrar(p.Experiencia, p.Explicaciones));
        Assert.Null(Ayuda.De("Oro", p.Experiencia, p.Explicaciones, p.AyudaVista));
    }

    [Fact]
    public void Quien_empieza_ve_cada_pestana_hasta_que_la_entiende()
    {
        var vistas = new HashSet<string>();
        Assert.NotNull(Ayuda.De("Oro", Ayuda.Novato, null, vistas));
        vistas.Add("Oro");
        Assert.Null(Ayuda.De("Oro", Ayuda.Novato, null, vistas));
        Assert.NotNull(Ayuda.De("Hoy", Ayuda.Novato, null, vistas));
    }

    [Fact]
    public void Lo_que_eliges_en_ajustes_manda()
    {
        Assert.False(Ayuda.Mostrar(Ayuda.Novato, false));
        Assert.True(Ayuda.Mostrar(Ayuda.Veterano, true));
        Assert.True(Ayuda.Mostrar(null, true));
        Assert.False(Ayuda.Mostrar(Ayuda.Veterano, null));
    }

    [Fact]
    public void Se_guarda_y_se_recupera()
    {
        var p = new Progreso { Experiencia = Ayuda.Novato, Explicaciones = false };
        p.AyudaVista.Add("Hoy");
        var r = Progreso.Deserializar(Progreso.Serializar(p))!;
        Assert.Equal(Ayuda.Novato, r.Experiencia);
        Assert.False(r.Explicaciones);
        Assert.Contains("Hoy", r.AyudaVista);
    }

    [Fact]
    public void Todas_las_pestanas_tienen_explicacion()
    {
        foreach (var t in new[] { "Inicio", "Hoy", "Eventos", "Cuenta", "Personajes", "Logros", "Oro", "Enciclopedia", "Objetivos", "Guias", "Ajustes" })
            Assert.True(Ayuda.Pestanas.TryGetValue(t, out var x) && x.Length > 40, t);
    }

    [Fact]
    public void Que_es_busca_solo_en_el_glosario()
    {
        var todos = Paleta.Fijos.Concat(Paleta.Glosario).ToList();
        var r = Paleta.Filtrar(todos, "qué es ");
        Assert.Equal(Paleta.Glosario.Length, r.Count);
        Assert.Equal("glosario:Karma", Paleta.Filtrar(todos, "Qué es karma")[0].Id);
        Assert.All(Paleta.Filtrar(todos, "que es oro"), c => Assert.NotNull(c.Explicacion));
    }
}
