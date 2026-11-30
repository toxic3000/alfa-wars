using AlfaWars.Datos;
using AlfaWars.Guias;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.2: la paleta encuentra cosas de tus datos, recuerda lo último y el modo para retransmitir.</summary>
public class PruebasPaleta092
{
    private static readonly string[] Mapas = { "Arboleda de la Reina", "Llanuras de Ashford", "Colinas de Kessex", "Valle de la Reina" };

    [Fact]
    public void Encuentra_por_nombre_lo_mejor_primero()
    {
        var r = Paleta.Mejores(Mapas, m => m, Paleta.Palabras("reina"), 3);
        Assert.Equal(2, r.Count);
        Assert.Contains("Arboleda de la Reina", r);
        Assert.Equal("Llanuras de Ashford", Paleta.Mejores(Mapas, m => m, Paleta.Palabras("ashford"), 3).Single());
        Assert.Equal("Colinas de Kessex", Paleta.Mejores(Mapas, m => m, Paleta.Palabras("COLINAS"), 3)[0]);    // sin mayúsculas
    }

    [Fact]
    public void El_nombre_exacto_va_el_primero()
    {
        var logros = new[] { "Asesino de sierpes maestro", "Asesino de sierpes", "Sierpes del desierto" };
        Assert.Equal("Asesino de sierpes", Paleta.Mejores(logros, l => l, Paleta.Palabras("asesino de sierpes"), 3)[0]);
    }

    [Fact]
    public void No_repite_nombres_y_respeta_el_maximo()
    {
        var conRepetidos = new[] { "Tequatl", "Tequatl", "Tequatl el Sin Sol" };
        var r = Paleta.Mejores(conRepetidos, x => x, Paleta.Palabras("tequatl"), 5);
        Assert.Equal(2, r.Count);
        Assert.Single(Paleta.Mejores(conRepetidos, x => x, Paleta.Palabras("teq"), 1));
    }

    [Fact]
    public void Los_sinonimos_cuentan_menos_pero_cuentan()
    {
        var fases = new[] { ("Problema x3", "Triple Trouble"), ("Reina karka", "Karka Queen") };
        var r = Paleta.Mejores(fases, f => f.Item1, Paleta.Palabras("triple"), 3, f => f.Item2);
        Assert.Equal("Problema x3", r.Single().Item1);
    }

    [Fact]
    public void Que_es_no_busca_en_tus_datos()
    {
        Assert.Empty(Paleta.Palabras("qué es karma"));
        Assert.Empty(Paleta.Mejores(Mapas, m => m, Paleta.Palabras("que es reina"), 3));
    }

    [Fact]
    public void Recientes_sin_repetir_y_como_mucho_cinco()
    {
        List<Comando> r = new();
        foreach (var i in Enumerable.Range(1, 7)) r = Paleta.Recordar(r, new("x", "Cosa " + i, "Ir a", "tab:" + i));
        Assert.Equal(5, r.Count);
        Assert.Equal("tab:7", r[0].Id);
        r = Paleta.Recordar(r, new("x", "Cosa 5", "Ir a", "tab:5"));
        Assert.Equal("tab:5", r[0].Id);
        Assert.Single(r, c => c.Id == "tab:5");
        Assert.All(r, c => Assert.Equal("Reciente", c.Grupo));
    }

    [Fact]
    public void El_glosario_y_las_busquedas_no_se_recuerdan()
    {
        var r = Paleta.Recordar(null, Paleta.Glosario[0]);
        r = Paleta.Recordar(r, new("🔍", "Buscar «x»", "Buscar", "buscar:x"));
        Assert.Empty(r);
    }

    [Fact]
    public void Recientes_y_modo_retransmitir_se_guardan()
    {
        var p = new Progreso { OcultarCuenta = true };
        p.PaletaRecientes = Paleta.Recordar(p.PaletaRecientes, new("📦", "Lingote de mithrilio", "Objeto", "objeto:19684"));
        var r = Progreso.Deserializar(Progreso.Serializar(p))!;
        Assert.True(r.OcultarCuenta);
        Assert.Equal("objeto:19684", r.PaletaRecientes.Single().Id);
        Assert.False(Progreso.Deserializar("{}")!.OcultarCuenta);     // de una versión anterior: se ve, como siempre
    }

    [Fact]
    public void El_nombre_de_la_cuenta_se_oculta()
    {
        Assert.Equal("cuenta oculta", Textos.Cuenta("Prueba.1234", true));
        Assert.Equal("Prueba.1234", Textos.Cuenta("Prueba.1234", false));
        Assert.Equal("", Textos.Cuenta(null, false));
    }
}
