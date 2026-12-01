using System.IO;
using AlfaWars.Api;
using AlfaWars.Eventos;
using AlfaWars.Guias;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.3.1: nombres en español, cofres de meta, tren de jefes, búsqueda, calendario .ics y extras del panel.</summary>
public class PruebasEventos2
{
    private static List<Grupo> Grupos() => Calendario.Leer(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contenido", "eventos.json")));
    private static readonly DateTime Dia = new(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("Tequatl the Sunless", "Tequatl el Sombrío")]
    [InlineData("Megadestroyer", "Megadestructor")]
    [InlineData("Day", "Día")]
    [InlineData("Reset", "Descanso")]
    public void Los_nombres_salen_en_espanol(string ingles, string es) => Assert.Equal(es, Calendario.Nombre(ingles));

    [Fact]
    public void Con_nombres_en_ingles_se_deja_el_original() => Assert.Equal("Megadestroyer", Calendario.Nombre("Megadestroyer", ingles: true));

    [Fact]
    public void Un_nombre_sin_traduccion_queda_igual() => Assert.Equal("Algo Nuevo", Calendario.Nombre("Algo Nuevo"));

    [Fact]
    public void Todos_los_jefes_del_mundo_tienen_nombre_en_espanol()
    {
        foreach (var g in Grupos().Where(g => g.Id is "core-wb" or "core-hwb"))
            Assert.All(g.Fases.Values, f => Assert.True(Calendario.TablaEs.ContainsKey(f.Nombre), f.Nombre));
    }

    [Fact]
    public void La_tabla_ignora_las_notas() => Assert.DoesNotContain("_nota", Calendario.LeerTablaEs("{\"_nota\":\"x\",\"A\":\"B\"}").Keys);

    [Theory]
    [InlineData("Dragon's Stand", "dragons_stand")]
    [InlineData("The Echovald Wilds", "echovald_wilds")]
    [InlineData("Domain of Vabbi", "domain_of_vabbi")]
    [InlineData("Auric Basin", "auric_basin")]
    public void La_clave_del_cofre_sale_del_mapa(string mapa, string clave) => Assert.Equal(clave, Calendario.ClaveCofre(mapa));

    [Fact]
    public void El_cofre_reclamado_marca_el_mapa_como_hecho()
    {
        var ds = Grupos().Single(g => g.Id == "hot-ds");
        Assert.True(Calendario.CofreHecho(ds, new[] { "dragons_stand_heros_choice_chest" }));
        Assert.False(Calendario.CofreHecho(ds, new[] { "auric_basin_heros_choice_chest" }));
        Assert.False(Calendario.CofreHecho(ds, Array.Empty<string>()));
    }

    [Fact]
    public void Los_descansos_son_relleno()
    {
        Assert.True(Calendario.EsRelleno(new Fase(1, "Reset", "", null)));
        Assert.True(Calendario.EsRelleno(new Fase(1, "Preparations", "", null)));
        Assert.False(Calendario.EsRelleno(new Fase(1, "Tequatl the Sunless", "", null)));
    }

    [Fact]
    public void El_tren_de_jefes_va_en_orden_y_sin_repetir()
    {
        var tren = Calendario.Tren(Dia.AddMinutes(1), 8, _ => false);
        Assert.Equal(8, tren.Count);
        Assert.Equal(tren.OrderBy(o => o.InicioUtc), tren);
        Assert.Equal(tren.Count, tren.Select(o => o.Fase.Nombre).Distinct().Count());
    }

    [Fact]
    public void El_tren_salta_los_jefes_ya_hechos()
    {
        var tren = Calendario.Tren(Dia.AddMinutes(1), 20, f => f.Nombre == "Svanir Shaman Chief");
        Assert.DoesNotContain(tren, o => o.Fase.Nombre == "Svanir Shaman Chief");
    }

    [Theory]
    [InlineData("tequatl")]
    [InlineData("Sombrío")]
    [InlineData("hard world")]
    public void La_busqueda_encuentra_por_nombre_o_grupo(string texto)
    {
        var p = Calendario.Proximos(Dia, 24, Grupos().Where(g => g.Id == "core-hwb"));
        Assert.Contains(p, o => Calendario.Coincide(o, texto));
    }

    [Fact]
    public void Buscar_vacio_lo_deja_todo() => Assert.True(Calendario.Coincide(Calendario.Proximos(Dia, 1, Grupos())[0], "  "));

    [Fact]
    public void El_ics_trae_solo_los_favoritos()
    {
        var g = Grupos();
        var teq = g.Single(x => x.Id == "core-hwb").Fases.Values.First(f => f.Nombre.StartsWith("Tequatl"));
        var ics = Calendario.Ics(new[] { $"core-hwb:{teq.Clave}" }, Dia, 1, g);
        Assert.StartsWith("BEGIN:VCALENDAR\r\n", ics);
        Assert.EndsWith("END:VCALENDAR\r\n", ics);
        Assert.Equal(6, ics.Split("BEGIN:VEVENT").Length - 1);     // Tequatl sale seis veces al día
        Assert.Contains("DTSTART:20261128T030000Z", ics);
        Assert.DoesNotContain("Megadestructor", ics);
    }

    [Fact]
    public void El_ics_sin_favoritos_esta_vacio() => Assert.DoesNotContain("VEVENT", Calendario.Ics(Array.Empty<string>(), Dia, 1, Grupos()));

    [Fact]
    public void Texto_de_la_boveda()
    {
        var t = new List<TareaBoveda> { new("a", "", 1, 1, 10, false), new("b", "", 0, 2, 10, false) };
        Assert.Equal("✦ Bóveda: diaria 1/2", Panel.TextoBoveda(new Boveda(1, 2, false, t), null));
        Assert.Equal("✦ Bóveda: diaria ✔ · semanal 1/2", Panel.TextoBoveda(new Boveda(2, 2, true, t), new Boveda(1, 2, false, t)));
        Assert.Equal("", Panel.TextoBoveda(null, null));
        // Cuenta el avance hacia el premio, igual que la ventana (aunque haya más tareas visibles que las necesarias)
        var cinco = Enumerable.Range(0, 5).Select(i => new TareaBoveda($"t{i}", "", i < 2 ? 1 : 0, 1, 10, false)).ToList();
        Assert.Equal("✦ Bóveda: diaria 2/4", Panel.TextoBoveda(new Boveda(2, 4, false, cinco), null));
    }

    [Theory]
    [InlineData(5u, "")]
    [InlineData(4u, " · instancia")]
    [InlineData(9u, " · McM")]
    [InlineData(2u, " · PvP")]
    public void Tipo_de_mapa(uint tipo, string texto) => Assert.Equal(texto, Panel.TipoMapa(tipo));

    [Fact]
    public void Monturas()
    {
        Assert.Equal("", Panel.Montura(0));
        Assert.Contains("grifo", Panel.Montura(2));
        Assert.Contains("escamacielo", Panel.Montura(8));
    }

    [Fact]
    public void Los_perfiles_se_aplican_y_se_guardan()
    {
        var a = new Progreso();
        a.PerfilesIniciales();
        Assert.Equal(4, a.Perfiles.Count);
        a.AplicarPerfil(a.Perfiles["Raid / jefes"]);
        Assert.False(a.PanelVerGuia);
        Assert.True(a.EventosArriba);
        Assert.Equal(300, a.PanelAncho);
        a.Perfiles["Mío"] = a.PerfilActual();
        var b = Progreso.Deserializar(Progreso.Serializar(a))!;
        Assert.Equal(5, b.Perfiles.Count);
        Assert.False(b.Perfiles["Mío"].VerGuia);
        b.AplicarPerfil(b.Perfiles["Completo"]);
        Assert.True(b.PanelVerGuia && !b.EventosArriba);
    }

    [Fact]
    public void Los_perfiles_iniciales_no_pisan_los_tuyos()
    {
        var a = new Progreso();
        a.Perfiles["Mío"] = new Progreso.PerfilPanel();
        a.PerfilesIniciales();
        Assert.Single(a.Perfiles);
    }

    [Fact]
    public void Progreso_viejo_trae_los_valores_nuevos_por_defecto()
    {
        var b = Progreso.Deserializar("{}")!;
        Assert.True(b.NotificarWindows && b.IconoBandeja && b.SonidoEventos && b.PanelVerBoveda);
        Assert.Equal(360, b.PanelAncho);
        Assert.False(b.NombresEnIngles);
    }

    [Fact]
    public void El_tren_no_se_salta_un_jefe_que_sigue_en_marcha()   // 0.9.12
    {
        var ahora = Dia.AddMinutes(10);   // Tequatl empezó a las 00:00 y dura media hora
        var tren = Calendario.Tren(ahora, 20, _ => false);
        var enMarcha = Calendario.Proximos(Dia, 1, Calendario.Grupos.Where(g => g.Id is "core-wb" or "core-hwb"))
            .Where(o => o.EnCurso(ahora) && o.InicioUtc < ahora.AddMinutes(-3)).ToList();
        Assert.NotEmpty(enMarcha);
        foreach (var o in enMarcha) Assert.Contains(tren, t => t.Fase.Nombre == o.Fase.Nombre && t.InicioUtc == o.InicioUtc);
    }
}
