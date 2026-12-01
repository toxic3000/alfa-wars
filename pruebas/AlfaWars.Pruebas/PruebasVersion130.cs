using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 1.3: agentes del Pacto, rutina diaria, McM, pilas repartidas y el texto para buscar grupo.</summary>
public class PruebasVersion130
{
    [Fact]
    public void Los_agentes_del_pacto_estan_donde_dice_la_wiki()
    {
        // El 1-12-2026 antes de las 08:00 UTC la wiki da el índice 4: Refugio de Restauración, Pantano Wychmire, Plaza del Triunfo…
        var antes = new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc);
        Assert.Equal(4, Psna.Dia(antes));
        Assert.Equal(new[] { "Refugio de Restauración", "Pantano Wychmire", "Plaza del Triunfo", "Colinas Transporte", "Ascenso Descarriado", "Vísceras de Haymal" },
            Psna.Hoy(antes).Select(x => x.sitio.Lugar));
        Assert.Equal(5, Psna.Dia(new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc)));   // cambian a las 08:00 UTC
        Assert.Equal(new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc), Psna.Cambio(antes));
        Assert.All(Psna.Agentes, a => Assert.Equal(7, a.Sitios.Length));
    }

    [Fact]
    public void El_codigo_de_chat_del_punto_es_el_del_juego()
    {
        Assert.Equal("[&BH8HAAA=]", Psna.Enlace(1919));   // punto de ruta del Campamento Determinación
    }

    [Fact]
    public void La_rutina_se_desmarca_con_el_reinicio_diario()
    {
        var a = new Guias.Progreso();
        a.Rutina.Add(new Guias.Progreso.Pendiente { Texto = "Alt aparcado", Hecho = true });
        a.RutinaDia = "2026-12-01";
        Assert.False(VentanaAlfa.ReiniciarRutina(a, new DateTime(2026, 12, 1, 23, 0, 0, DateTimeKind.Utc)));
        Assert.True(a.Rutina[0].Hecho);
        Assert.True(VentanaAlfa.ReiniciarRutina(a, new DateTime(2026, 12, 2, 0, 1, 0, DateTimeKind.Utc)));
        Assert.False(a.Rutina[0].Hecho);
    }

    [Fact]
    public void La_partida_de_mcm_encuentra_tu_color_y_tu_puesto()
    {
        const string json = """
        {"id":"1-1","start_time":"2026-11-28T02:00:00Z","end_time":"2026-12-05T01:58:00Z",
         "all_worlds":{"red":[1020,11005,1005],"blue":[1015,11012,1012],"green":[11011,1014,1011]},
         "victory_points":{"red":658,"blue":888,"green":815},"kills":{"red":1,"blue":2,"green":3},"deaths":{"red":4,"blue":5,"green":6},
         "skirmishes":[{"id":37,"scores":{"red":1,"blue":1,"green":1}},{"id":38,"scores":{"red":7795,"blue":8811,"green":8899}}]}
        """;
        using var d = JsonDocument.Parse(json);
        var m = ClienteGw2.LeerPartida(d.RootElement, 11005)!;
        Assert.Equal("red", m.Color);
        Assert.Equal(3, m.Puesto);
        Assert.Equal(38, m.Escaramuza);
        Assert.Equal(8899, m.PuntosEscaramuza["green"]);
        Assert.Equal(11012, m.EquipoPorColor["blue"]);
        Assert.Equal("na", m.Region);
        Assert.Null(ClienteGw2.LeerPartida(d.RootElement, 12001));   // otro equipo: no es tu partida
        Assert.Equal("Tumba de Drascir", ClienteGw2.NombreEquipo(11005));
    }

    [Fact]
    public void Las_pilas_repartidas_no_cuentan_lo_puesto_ni_el_equipo()
    {
        var c = new DatosCuenta
        {
            Ubicaciones = new()
            {
                [1] = new() { ("Banco", 10), ("Personaje A", 5) },                                 // repartido
                [2] = new() { ("Banco", 3), ("Almacén de materiales", 200) },                       // al almacén
                [3] = new() { ("Banco", 1), ("Personaje A" + DatosCuenta.Puesto, 1) },              // uno puesto: no
                [4] = new() { ("Banco", 1), ("Personaje A", 1) },                                   // un arma: no se apila
            },
        };
        Objeto? Buscar(int id) => new Objeto(id, "x", id == 4 ? "Weapon" : "CraftingMaterial", "Basic", 0, "", false);
        var r = VentanaAlfa.Repartidos(c, Buscar);
        Assert.Equal(new[] { 2, 1 }, r.Select(x => x.id));
        Assert.True(r[0].almacen);
    }

    [Fact]
    public void Las_pilas_solo_cuentan_lo_que_se_apila_y_cabe()
    {
        var c = new DatosCuenta
        {
            Ubicaciones = new()
            {
                [1] = new() { ("Banco", 3), ("Almacén de materiales", 250) },   // almacén lleno: no
                [2] = new() { ("Banco", 1), ("Personaje A", 1) },               // una caja: quizá no se apila
            },
        };
        Objeto? Buscar(int id) => new Objeto(id, "x", id == 2 ? "Container" : "CraftingMaterial", "Basic", 0, "", false);
        Assert.Empty(VentanaAlfa.Repartidos(c, Buscar));
        Assert.Equal(0, VentanaAlfa.Huecos(new[] { ("Banco", 250), ("Personaje A", 1) }));   // juntarlo no libera nada
        Assert.Equal(1, VentanaAlfa.Huecos(new[] { ("Banco", 10), ("Personaje A", 5) }));
    }

    [Fact]
    public void El_texto_para_buscar_grupo_cabe_en_el_chat()
    {
        var ahora = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        Assert.Equal("LFG Tequatl · empieza en 12 min · [&BNABAAA=]", VentanaAlfa.TextoLfg("Tequatl", ahora.AddMinutes(12), ahora.AddMinutes(30), ahora, "[&BNABAAA=]"));
        Assert.Contains("ya empezó", VentanaAlfa.TextoLfg("Tequatl", ahora.AddMinutes(-1), ahora.AddMinutes(10), ahora, "[&BNABAAA=]"));
        Assert.True(VentanaAlfa.TextoLfg(new string('x', 300), ahora.AddMinutes(5), ahora.AddMinutes(9), ahora, "[&BNABAAA=]").Length <= 199);
    }
}
