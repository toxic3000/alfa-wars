using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 2.3: dónde conseguir los puntos de maestría (los logros que dan punto y los que tienes más cerca), y el plan.</summary>
public class PruebasVersion230
{
    private static Logro L(int id, string region, string[]? flags = null, string nombre = "") =>
        new(id, nombre.Length > 0 ? nombre : "Logro " + id, "", Array.Empty<int>(), Array.Empty<Pedido>(), 5, Flags: flags,
            OtrosPremios: region.Length > 0 ? new[] { "Maestría:" + region } : new[] { "Monedas:100" });

    private static Catalogo Cat()
    {
        var cat = new Catalogo
        {
            Fecha = DateTime.Now,
            Logros =
            {
                L(1, "Jade"), L(2, "Jade"), L(3, "Jade"), L(4, "Jade", new[] { "Hidden" }), L(5, "Jade", new[] { "Repeatable" }),
                L(6, "Sky"), L(7, ""), L(8, "Jade"), L(9, "Jade", nombre: "Histórico"), L(10, "Jade"), L(11, "Jade", nombre: "Sin categoría"),
            },
            Categorias = { new CategoriaLogro(100, "Viejos", "", "", 0, new[] { 9 }), new CategoriaLogro(200, "Expansión", "", "", 0, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 10 }) },
            Grupos = { new GrupoLogro(PuntosLogro.GrupoHistorico, "Históricos", 0, new[] { 100 }) },
        };
        cat.Indexar();
        return cat;
    }

    [Fact]
    public void La_region_del_punto_es_la_de_los_puntos_de_la_cuenta()
    {
        Assert.Equal("End of Dragons", Maestrias.RegionDelLogro(L(1, "Jade")));
        Assert.Equal("Visions of Eternity", Maestrias.RegionDelLogro(L(1, "Magic")));
        Assert.Null(Maestrias.RegionDelLogro(L(1, "")));
    }

    [Fact]
    public void Cuenta_los_logros_que_quedan_y_los_mas_cercanos()
    {
        var hechos = new HashSet<int> { 8 };
        var avance = new Dictionary<int, (int, int)> { [1] = (7, 8), [2] = (1, 10), [3] = (0, 4), [4] = (9, 10), [6] = (3, 4), [10] = (5, 5) };
        var r = Maestrias.LogrosDePuntos(Cat(), hechos, avance);
        var jade = r["End of Dragons"];
        // Quedan: 1, 2, 3, el oculto 4 y el 10. Fuera: el hecho (8), el repetible (5), el histórico (9) y el que no tiene categoría (11)
        Assert.Equal(5, jade.Quedan);
        // Cercanos: los empezados que el juego enseña, lo más hecho primero (ni el oculto, ni el de 0/4, ni el 5/5 sin cerrar)
        Assert.Equal(new[] { 1, 2 }, jade.Cercanos.Select(x => x.Logro.Id));
        Assert.Equal(1, r["Secrets of the Obscure"].Quedan);
        Assert.Equal(2, r.Count);   // el logro sin punto de maestría no cuenta
    }

    [Fact]
    public void El_plan_dice_el_logro_de_maestria_que_tienes_mas_cerca()
    {
        var avance = new Dictionary<int, (int, int)> { [1] = (7, 8), [2] = (1, 10), [6] = (3, 4) };
        var porRegion = Maestrias.LogrosDePuntos(Cat(), new HashSet<int>(), avance);
        var pista = new PistaMaestria(1, "End of Dragons", "P", 0, new() { new("N", 2, 1) });
        var pistaSoto = new PistaMaestria(2, "Secrets of the Obscure", "Q", 0, new() { new("N", 2, 1) });
        var sinTerminar = Maestrias.Resumen(new[] { pista, pistaSoto }, new Dictionary<int, int>(),
            new List<Api.Maestria> { new("End of Dragons", 0, 0), new("Secrets of the Obscure", 0, 0) });
        Assert.Equal(1, Maestrias.CasiParaElPlan(porRegion, sinTerminar)?.logro.Logro.Id);   // 7/8 gana a 3/4
        // Sin tus maestrías leídas, nada (no se sabe qué regiones te faltan)
        Assert.Null(Maestrias.CasiParaElPlan(porRegion, null));
        // Si End of Dragons ya está terminada (no te faltan puntos), se busca en otra región
        var resumen = Maestrias.Resumen(new[] { pista, pistaSoto }, new Dictionary<int, int> { [1] = 1 },
            new List<Api.Maestria> { new("End of Dragons", 2, 2), new("Secrets of the Obscure", 0, 0) });
        Assert.Equal(6, Maestrias.CasiParaElPlan(porRegion, resumen)?.logro.Logro.Id);
        // Menos de 3/4: nada
        Assert.Null(Maestrias.CasiParaElPlan(Maestrias.LogrosDePuntos(Cat(), new HashSet<int>(), new Dictionary<int, (int, int)> { [2] = (5, 10) }), sinTerminar));
    }

    [Fact]
    public void La_tarea_del_plan_y_sin_repetir_la_de_te_falta_poco()
    {
        var d = new DatosPlan(true, true) { LogroMaestria = (1, "Dominio: Acto 1", 7, 8, "Secrets of the Obscure") };
        var t = Assert.Single(PlanDeHoy.Calcular(d, 50), x => x.Clave == "logromaestria:1");
        Assert.Contains("7 de 8", t.Detalle);
        Assert.Contains("punto de maestría", t.Detalle);
        Assert.Equal("logro:1", t.Accion);
        // Si «Te falta poco» ya es ese mismo logro, no sale dos veces
        Assert.DoesNotContain(PlanDeHoy.Calcular(d with { LogroCasi = 1 }, 50), x => x.Clave == "logromaestria:1");
    }

    [Fact]
    public void Ctrl_K_encuentra_los_logros_de_maestria()
    {
        Assert.Contains(Paleta.Filtrar(Paleta.Fijos, "puntos de maestria", 5), c => c.Id.StartsWith("cuenta:MAESTRÍAS"));
        Assert.Contains(Paleta.Filtrar(Paleta.Fijos, "mastery points", 5), c => c.Id.StartsWith("cuenta:MAESTRÍAS"));
    }
}
