using System.IO;
using AlfaWars.Eventos;
using AlfaWars.Guias;
using AlfaWars.Interfaz;
using AlfaWars.Juego;

namespace AlfaWars.Pruebas;

public class PruebasPanel
{
    private static EstadoJugador J(bool combate = false, bool mapa = false) => new(1, 15, 0, 0, 0, 0, 0, "Prueba", 1, combate, mapa);

    [Fact]
    public void Sin_juego_el_panel_se_ve() => Assert.False(Panel.DebeOcultarse(new Progreso(), false, null, false));

    [Fact]
    public void Se_oculta_si_el_juego_queda_detras()
    {
        var a = new Progreso();
        Assert.True(Panel.DebeOcultarse(a, false, J(), juegoDelante: false));
        Assert.False(Panel.DebeOcultarse(a, false, J(), juegoDelante: true));
        a.OcultarSinJuego = false;
        Assert.False(Panel.DebeOcultarse(a, false, J(), juegoDelante: false));
    }

    [Fact]
    public void Ocultar_en_combate_solo_si_se_pide()
    {
        var a = new Progreso();
        Assert.False(Panel.DebeOcultarse(a, false, J(combate: true), true));
        a.OcultarEnCombate = true;
        Assert.True(Panel.DebeOcultarse(a, false, J(combate: true), true));
    }

    [Fact]
    public void Con_el_mapa_abierto_se_oculta() => Assert.True(Panel.DebeOcultarse(new Progreso(), false, J(mapa: true), true));

    [Fact]
    public void Ctrl_Alt_O_siempre_lo_oculta() => Assert.True(Panel.DebeOcultarse(new Progreso { OcultarConMapa = false, OcultarSinJuego = false }, true, null, true));

    [Theory]
    [InlineData("Gw2-64", true)]
    [InlineData("gw2", true)]
    [InlineData("chrome", false)]
    [InlineData("Discord", false)]
    public void Reconoce_el_proceso_del_juego(string nombre, bool esJuego) => Assert.Equal(esJuego, Panel.EsProcesoJuego(nombre));

    [Fact]
    public void Los_ajustes_nuevos_se_guardan_y_se_leen()
    {
        var a = new Progreso { PanelEscala = 1.3, PanelAtravesable = true, PanelBloqueado = true, Sonidos = false, AvisoEventosMin = 10 };
        a.EventosFavoritos.Add("core-hwb:2");
        a.CategoriasOcultas.Add("Path of Fire");
        var b = Progreso.Deserializar(Progreso.Serializar(a))!;
        Assert.Equal(1.3, b.PanelEscala);
        Assert.True(b.PanelAtravesable && b.PanelBloqueado && !b.Sonidos);
        Assert.Equal(10, b.AvisoEventosMin);
        Assert.Contains("core-hwb:2", b.EventosFavoritos);
        Assert.Contains("Path of Fire", b.CategoriasOcultas);
    }

    [Fact]
    public void Un_progreso_viejo_trae_los_valores_por_defecto()
    {
        var b = Progreso.Deserializar("{\"PanelX\": 10}")!;
        Assert.True(b.OcultarSinJuego && b.PanelVerEventos && b.Sonidos);
        Assert.Equal(1.0, b.PanelEscala);
        Assert.Equal(5, b.AvisoEventosMin);
        Assert.Empty(b.EventosFavoritos);
    }

    [Fact]
    public void Siguiente_de_un_favorito_es_su_proxima_hora()
    {
        var grupos = Calendario.Leer(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contenido", "eventos.json")));
        var teq = grupos.Single(g => g.Id == "core-hwb").Fases.Values.First(f => f.Nombre.StartsWith("Tequatl"));
        var clave = $"core-hwb:{teq.Clave}";
        var ahora = new DateTime(2026, 11, 28, 1, 0, 0, DateTimeKind.Utc);
        var o = Calendario.Proximos(ahora, 24, grupos).First(x => x.Clave == clave && x.InicioUtc > ahora);
        Assert.Equal(new DateTime(2026, 11, 28, 3, 0, 0, DateTimeKind.Utc), o.InicioUtc);
    }
}
