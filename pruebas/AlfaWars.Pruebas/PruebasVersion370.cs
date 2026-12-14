using AlfaWars.Eventos;
using AlfaWars.Exploracion;
using AlfaWars.Interfaz;
using AlfaWars.Juego;
using Xunit;

namespace AlfaWars.Pruebas;

/// <summary>3.7: el lobo alineado con los iconos del juego, la línea hasta un destino de otro mapa y copiar puntos de ruta que se entienden.</summary>
public class PruebasVersion370
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void El_lobo_queda_centrado_en_la_fila_de_iconos(int ui)
    {
        // El centro del lobo (esquina + mitad) cae donde el de los iconos del juego, en proporción al tamaño de la interfaz
        var (x, y) = Proyeccion.LoboPorDefecto(ui);
        double lado = Proyeccion.TamanoLobo(ui), f = Proyeccion.FactorUi(ui);
        Assert.InRange(x + lado / 2, Proyeccion.CentroLoboX * f - 1, Proyeccion.CentroLoboX * f + 1);
        Assert.InRange(y + lado / 2, Proyeccion.CentroLoboY * f - 1, Proyeccion.CentroLoboY * f + 1);
    }

    [Fact]
    public void El_lobo_mide_como_los_iconos_del_juego()
    {
        Assert.Equal(28, Proyeccion.TamanoLobo(1));          // silueta de 20 con el margen de 1/7, como los ~20 de los iconos
        Assert.True(Proyeccion.TamanoLobo(3) > Proyeccion.TamanoLobo(1));
        Assert.True(Proyeccion.TamanoLobo(0) < Proyeccion.TamanoLobo(1));
    }

    [Fact]
    public void Copiar_un_punto_de_ruta_explica_que_el_codigo_corto_es_normal()
    {
        var t = Textos.ComoPegar("[&BM0CAAA=]", "Punto de Ruta de Vorágine");
        Assert.Contains("[&BM0CAAA=]", t);
        Assert.Contains("Enter, Ctrl+V y Enter", t);
        Assert.Contains("[Punto de Ruta de Vorágine]", t);
        Assert.DoesNotContain("()", Textos.ComoPegar("[&BM0CAAA=]"));
    }

    [Theory]
    [InlineData(" [&BLQAAAA=]", "[&BLQAAAA=]")]
    [InlineData("[&BM0CAAA=]", "[&BM0CAAA=]")]
    [InlineData("Megadestructor", null)]
    [InlineData(null, null)]
    public void El_codigo_de_chat_se_limpia(string? entra, string? sale) => Assert.Equal(sale, Textos.CodigoChat(entra));

    [Fact]
    public void Los_codigos_de_la_wiki_con_espacios_se_entienden()
    {
        var g = Calendario.Leer("""{"events":{"x":{"name":"Incursiones","segments":{"1":{"name":"Snowden","chatlink":" [&BLQAAAA=]"}},"sequences":{"partial":[],"pattern":[{"r":1,"d":60}]}}}}""");
        Assert.Equal("[&BLQAAAA=]", g[0].Fases[1].Chat);
        Assert.NotNull(Calendario.IdDeChat(g[0].Fases[1].Chat));
    }

    [Fact]
    public void La_linea_se_recorta_a_lo_que_se_ve()
    {
        // De dentro a muy fuera: acaba en el borde
        var r = Viaje.Recortar((100, 100), (100000, 100), 0, 0, 1920, 1080);
        Assert.NotNull(r);
        Assert.Equal(100, r!.Value.a.x, 3);
        Assert.Equal(1920, r.Value.b.x, 3);
        // Del todo fuera: nada que pintar
        Assert.Null(Viaje.Recortar((-500, -500), (-100, -900), 0, 0, 1920, 1080));
        // Cruza la vista de lado a lado sin empezar ni acabar en ella
        var c = Viaje.Recortar((-1000, 540), (5000, 540), 0, 0, 1920, 1080);
        Assert.Equal(0, c!.Value.a.x, 3);
        Assert.Equal(1920, c.Value.b.x, 3);
    }

    [Fact]
    public void La_flecha_del_borde_apunta_hacia_el_destino()
    {
        var b = Viaje.EnBorde((960, 540), (960 + 10000, 540), 1920, 1080, 40);
        Assert.Equal(1880, b.x, 3); Assert.Equal(540, b.y, 3);
        var arriba = Viaje.EnBorde((960, 540), (960, -9000), 1920, 1080, 40);
        Assert.Equal(40, arriba.y, 3);
        // Siempre dentro de la vista, con su margen
        var esquina = Viaje.EnBorde((5000, 5000), (9000, 9000), 1920, 1080, 40);
        Assert.InRange(esquina.x, 40, 1880); Assert.InRange(esquina.y, 40, 1040);
    }

    [Fact]
    public void La_etiqueta_dice_cuanto_queda_desde_ti_y_desde_el_punto_de_ruta()
    {
        var wp = new Punto(TipoPunto.PuntoRuta, 717, "Punto de Ruta de Vorágine", 1000, 1000);
        var v = new Viaje(1000, 1500, "Megadestructor", "Monte Vorágine", "⏰ Empieza en 7 min", wp);
        var t = v.Etiqueta(1000, 1000 - 5000);
        Assert.Contains("Megadestructor · Monte Vorágine", t);
        Assert.Contains("⏰ Empieza en 7 min", t);
        Assert.Contains("3,4 km de ti", t);        // 5500 unidades × 0,6096 m
        Assert.Contains("① Doble clic en el aro dorado ✈ Punto de Ruta de Vorágine", t);   // 4.1.1: por pasos
        Assert.Contains("② Luego 300 m a pie", t);   // 500 × 0,6096 ≈ 305 → 300
        Assert.Equal("4,2 km", Viaje.Texto(4180));
    }

    [Fact]
    public void El_lobo_guardado_en_la_fila_vuelve_al_sitio_alineado_una_vez()
    {
        var a = new AlfaWars.Guias.Progreso { LoboX = 330, LoboY = 4 };
        a.MoverLobo37(); Assert.Equal(-1, a.LoboX);
        a.LoboX = 330; a.LoboY = 4; a.MoverLobo37(); Assert.Equal(330, a.LoboX);   // si luego lo pones ahí tú, se queda
        var b = new AlfaWars.Guias.Progreso { LoboX = 900, LoboY = 600 }; b.MoverLobo37(); Assert.Equal(900, b.LoboX);
        var c = new AlfaWars.Guias.Progreso { LoboX = 40, LoboY = 300 }; c.MoverLobo37(); Assert.Equal(40, c.LoboX);
    }
}
