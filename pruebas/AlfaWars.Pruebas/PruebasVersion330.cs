using AlfaWars.Exploracion;
using AlfaWars.Guias;
using AlfaWars.Interfaz;
using AlfaWars.Juego;
using Xunit;

namespace AlfaWars.Pruebas;

/// <summary>3.3: rutas por tipo, misiones, el camino dentro del juego y el sitio del lobo.</summary>
public class PruebasVersion330
{
    // Cámara en el origen mirando al norte (+Z), pantalla de 1000×1000 y 90° de campo: un metro a la derecha a un metro de distancia es el borde
    private static EstadoJugador Mirando(float x = 0, float y = 0, float z = 1) =>
        new(1, 15, 0, 0, 0, x, z, "x", 1, false, false, CamX: 0, CamY: 0, CamZ: 0, MiraY: y, Fov: (float)(Math.PI / 2));

    [Fact]
    public void Vista3D_delante_derecha_y_arriba_caen_en_su_sitio()
    {
        var v = new Vista3D(Mirando(), 1000, 1000);
        var c = v.Proyectar(0, 0, 10)!.Value; Assert.Equal(500, c.x, 3); Assert.Equal(500, c.y, 3);
        var d = v.Proyectar(10, 0, 10)!.Value; Assert.Equal(1000, d.x, 3);   // el este, a la derecha mirando al norte
        var a = v.Proyectar(0, 10, 10)!.Value; Assert.Equal(0, a.y, 3);      // arriba, arriba
        Assert.Null(v.Proyectar(0, 0, -5));                                   // detrás no se ve
    }

    [Fact]
    public void Vista3D_mirando_al_este_el_norte_queda_a_la_izquierda()
    {
        var v = new Vista3D(Mirando(1, 0, 0), 1000, 1000);
        Assert.True(v.Proyectar(10, 0, 5)!.Value.x < 500);
        Assert.True(v.Relativo(0, 0, -10).derecha > 0);   // el sur, a la derecha
    }

    [Fact]
    public void Vista3D_mirando_hacia_abajo_el_suelo_lejano_sube()
    {
        var v = new Vista3D(Mirando(0, -0.5f, 1), 1000, 1000);
        Assert.True(v.Proyectar(0, -2, 20)!.Value.y < v.Proyectar(0, -2, 4)!.Value.y);
    }

    [Fact]
    public void Un_punto_al_norte_en_el_mapa_esta_al_norte_en_el_mundo()
    {
        var j = Mirando() with { ContX = 1000, ContY = 1000, X = 5, Y = 7, Z = 9 };
        var (x, y, z) = Vista3D.EnMundo(j, 1000, 900);   // en el mapa, y crece hacia el sur
        Assert.Equal(5, x, 3); Assert.Equal(7, y, 3); Assert.Equal(9 + 100 * 0.6096, z, 2);
    }

    [Fact]
    public void Las_flechas_van_por_delante_y_al_andar_se_quedan_atras()
    {
        var lejos = Vista3D.Flechas(100, 0).ToList();
        Assert.All(lejos, s => Assert.InRange(s, 2, 42));
        // Ancladas al destino: andar 1 m acerca cada flecha 1 m (o la deja atrás)
        var cerca = Vista3D.Flechas(99, 0).ToList();
        Assert.Contains(cerca, s => lejos.Any(l => Math.Abs(l - 1 - s) < 0.001));
        Assert.All(Vista3D.Flechas(10, 0.5), s => Assert.True(s <= 9));   // nunca pasan del destino
        Assert.Empty(Vista3D.Flechas(1, 0));
    }

    [Fact]
    public void El_bloque_del_juego_da_la_camara_y_el_campo_de_vision()
    {
        var b = new byte[1108 + 256];
        BitConverter.GetBytes(1.5f).CopyTo(b, 556); BitConverter.GetBytes(2.5f).CopyTo(b, 560); BitConverter.GetBytes(3.5f).CopyTo(b, 564);
        BitConverter.GetBytes(-0.25f).CopyTo(b, 572);
        var id = EnlaceMumble.LeerIdentidad("{\"name\":\"x\",\"fov\":0.873}");
        var j = EnlaceMumble.Interpretar(b, id);
        Assert.Equal((1.5f, 2.5f, 3.5f, -0.25f), (j.CamX, j.CamY, j.CamZ, j.MiraY));
        Assert.Equal(0.873f, j.Fov, 3);
        Assert.Equal(0, EnlaceMumble.LeerIdentidad("{\"name\":\"x\"}").Fov);
    }

    [Fact]
    public void Los_mapas_incluidos_traen_lo_que_la_API_daba_vacio()
    {
        var m = DatosMapas.Mapas;
        Assert.True(m.Count > 100);
        foreach (var id in new[] { 1210, 1211, 1226, 1228, 1248, 1042 }) Assert.True(m[id].Puntos.Count > 5, $"mapa {id}");
        Assert.Contains(m[15].Puntos, p => p.Tipo == TipoPunto.Desafio);
        Assert.All(m.Values.SelectMany(x => x.Puntos), p => { Assert.NotEqual("", p.Nombre); Assert.NotEqual("", p.Chat); });
        // La API no da número a los de End of Dragons ni a los de Janthir: los demás, todos
        Assert.All(m[15].Puntos.Concat(m[1043].Puntos).Where(p => p.Tipo == TipoPunto.Desafio), p => Assert.True(p.Id >= 1_000_000));
    }

    [Fact]
    public void Las_misiones_llevan_a_mapas_que_existen()
    {
        Assert.True(DatosMapas.Misiones.Count > 500);
        Assert.All(DatosMapas.Misiones.SelectMany(q => q.Paradas), p => Assert.True(DatosMapas.Mapas.ContainsKey(p.Mapa)));
        Assert.Equal(DatosMapas.Misiones.Count, DatosMapas.Misiones.Select(q => q.Id).Distinct().Count());
    }

    [Fact]
    public void Los_datos_de_mapas_y_misiones_no_son_guias() =>
        Assert.DoesNotContain(CargadorGuias.CargarTodas(Rutas.GuiasIncluidas), g => g.Id is "misiones" or "mapas-puntos");

    private static Mision Q(int id, int[] antes, string[]? razas = null, int nivel = 1) => new(id, $"q{id}", nivel, "", "", id, razas ?? Array.Empty<string>(), Array.Empty<string>(), antes, new[] { new Parada(15, 0, 0, "", false) });

    [Fact]
    public void Las_misiones_que_tocan_siguen_a_lo_hecho_y_respetan_raza_nivel_y_ramas()
    {
        var todas = new[] { Q(1, new int[0]), Q(2, new[] { 1 }), Q(3, new[] { 1 }), Q(4, new[] { 2 }), Q(5, new[] { 2 }, new[] { "Norn" }), Q(6, new[] { 2 }, nivel: 80) };
        Assert.Equal(new[] { 4 }, DatosMapas.Siguientes(new[] { 1, 2 }, "Asura", 20, todas).Select(q => q.Id));   // 3 era la otra rama
        Assert.Equal(new[] { 4, 5 }, DatosMapas.Siguientes(new[] { 1, 2 }, "Norn", 20, todas).Select(q => q.Id).Order());
        Assert.Empty(DatosMapas.Siguientes(null, "Norn", 80, todas));
    }

    [Fact]
    public void Un_codigo_de_chat_lleva_a_su_mapa()
    {
        var p = DatosMapas.Mapas[15].Puntos.First(x => x.Tipo == TipoPunto.PuntoRuta);
        Assert.Equal(15, DatosMapas.DeChat(p.Chat)!.Value.mapa);
        Assert.Null(DatosMapas.DeChat("hola"));
    }

    [Theory]
    [InlineData(TipoRuta.Heroe, TipoPunto.Desafio, true)]
    [InlineData(TipoRuta.Heroe, TipoPunto.Vista, false)]
    [InlineData(TipoRuta.Dominio, TipoPunto.Maestria, true)]
    [InlineData(TipoRuta.Dominio, TipoPunto.Desafio, false)]
    [InlineData(TipoRuta.Todo, TipoPunto.Destino, false)]
    [InlineData(TipoRuta.Todo, TipoPunto.Maestria, false)]
    public void Cada_ruta_sus_puntos(TipoRuta modo, TipoPunto tipo, bool si) => Assert.Equal(si, Explorador.EnRuta(modo, tipo));

    [Fact]
    public void El_siguiente_mapa_es_uno_al_que_se_puede_ir()
    {
        Assert.True(DatosMapas.SePuedeVisitar(15, "Valle de la Reina"));
        Assert.True(DatosMapas.SePuedeVisitar(1452, "x"));                    // comparte sitio con Arborstone y sigue valiendo
        Assert.False(DatosMapas.SePuedeVisitar(1387, "Costa Mareasangrienta (pública)"));
        Assert.False(DatosMapas.SePuedeVisitar(350, "Corazón de la Niebla"));
        Assert.False(DatosMapas.SePuedeVisitar(1150, ""));
    }

    [Fact]
    public void Un_personaje_nuevo_empieza_por_la_historia_de_su_raza()
    {
        var l = DatosMapas.Siguientes(Array.Empty<int>(), "Asura", 2);
        Assert.Single(l); Assert.Contains("Asura", l[0].Razas);
    }

    [Theory]
    [InlineData(1, 1.0, 331)]   // 3.7: centrado en 345, tras el León Negro
    [InlineData(1, 1.5, 496)]
    [InlineData(1, 0.5, 331)]
    [InlineData(3, 1.0, 404)]
    public void El_lobo_mas_a_la_derecha_y_en_proporcion(int ui, double windows, double x) => Assert.Equal(x, Proyeccion.LoboPorDefecto(ui, windows).x);

    [Fact]
    public void El_lobo_guardado_encima_de_los_iconos_se_mueve_una_sola_vez()
    {
        var a = new Progreso { LoboX = 292, LoboY = 2 };
        a.MoverLobo33(); Assert.Equal(-1, a.LoboX);
        a.LoboX = 100; a.LoboY = 2; a.MoverLobo33(); Assert.Equal(100, a.LoboX);   // si luego lo pones ahí tú, se queda
        var b = new Progreso { LoboX = 900, LoboY = 2 }; b.MoverLobo33(); Assert.Equal(900, b.LoboX);
        var c = new Progreso { LoboX = 50, LoboY = 700 }; c.MoverLobo33(); Assert.Equal(50, c.LoboX);   // abajo no molesta
    }

    // Una API de mentira: 450 números; falla con 500 si en lo pedido hay alguno de los rotos
    private static Func<string, CancellationToken, Task<(string, string)>> Api(Func<int, bool> roto, List<string>? pedidas = null) => (r, _) =>
    {
        pedidas?.Add(r);
        var ids = Enumerable.Range(1, 450).ToArray();
        if (r == "cosas") return Task.FromResult(("[" + string.Join(",", ids) + "]", "1"));
        var q = System.Web.HttpUtility.ParseQueryString(r[(r.IndexOf('?') + 1)..]);
        var l = q["ids"] is { } s ? s.Split(',').Select(int.Parse).ToArray() : ids.Skip(int.Parse(q["page"]!) * 200).Take(200).ToArray();
        if (l.Any(roto)) throw new System.Net.Http.HttpRequestException("500", null, System.Net.HttpStatusCode.InternalServerError);
        return Task.FromResult(("[" + string.Join(",", l.Select(i => $"{{\"id\":{i}}}")) + "]", "3"));
    };

    [Fact]
    public async Task Un_elemento_roto_en_la_API_no_tira_la_descarga()
    {
        var s = new AlfaWars.Datos.Catalogo.SaltaRotos("cosas?lang=es", Api(i => i is 7 or 150), TimeSpan.Zero);
        var (texto, paginas) = await s.Pagina(0, default);
        var l = System.Text.Json.JsonDocument.Parse(texto).RootElement.EnumerateArray().Select(e => e.GetProperty("id").GetInt32()).ToList();
        Assert.Equal(198, l.Count); Assert.DoesNotContain(7, l); Assert.DoesNotContain(150, l);
        Assert.Equal("3", paginas); Assert.Equal(2, s.Saltados);
        Assert.Contains("\"id\":450", (await s.Pagina(2, default)).texto);   // las buenas, como siempre
    }

    [Fact]
    public async Task Con_la_API_caida_del_todo_no_se_insiste_sin_fin()
    {
        var pedidas = new List<string>();
        var s = new AlfaWars.Datos.Catalogo.SaltaRotos("cosas?lang=es", Api(_ => true, pedidas), TimeSpan.Zero);
        await Assert.ThrowsAsync<System.Net.Http.HttpRequestException>(() => s.Pagina(0, default));
        Assert.True(pedidas.Count < 100);
    }

    [Fact]
    public void El_mapa_dibujado_encaja_entero_y_centrado()
    {
        var (e, ox, oy) = MapaDibujo.Encaje(0, 0, 2000, 1000, 500, 500);
        Assert.Equal(0.25, e); Assert.Equal(0, ox); Assert.Equal(125, oy);
    }

    [Fact]
    public void Las_losetas_cubren_el_mapa_sin_pedir_de_mas()
    {
        var l = MapaDibujo.Losetas(1, 42624, 28032, 46208, 30464, 0.25);   // Valle de la Reina en unos 900 px
        Assert.Equal(5, l.z); Assert.Equal(1024, l.lado);
        Assert.Equal((41, 27, 45, 29), (l.x0, l.y0, l.x1, l.y1));
        Assert.Equal(7, MapaDibujo.Losetas(1, 0, 0, 100, 100, 5).z);   // nunca por encima del máximo
    }
}
