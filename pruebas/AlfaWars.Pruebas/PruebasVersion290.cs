using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 2.9: los metaeventos que dan lo que les falta a tus objetivos y legendarias.</summary>
public class PruebasVersion290
{
    private static NodoRuta N(int id, string nombre, int necesitas, int tienes = 0) => new() { Id = id, NombreAlt = nombre, Necesitas = necesitas, Tienes = tienes };

    private static Ocurrencia O(string grupo, int fase, DateTime inicio, string nombre = "Meta")
    {
        var f = new AlfaWars.Eventos.Fase(fase, nombre, "", null);
        return new Ocurrencia(new Grupo(grupo, grupo, "", new() { [fase] = f }, Array.Empty<(int, int)>(), Array.Empty<(int, int)>()), f, inicio, 20);
    }

    [Fact]
    public void Reconoce_lo_que_sale_de_un_metaevento()
    {
        Assert.Equal(("hot-td:2", "Profundidades Enredadas"), MetasDeMapa.DeNodo(N(69392, "Chispa de línea ley", 1)));
        Assert.Equal(("hot-vb:1", "Umbral Verdeante"), MetasDeMapa.DeNodo(N(1, "Umbral Verdeante: Cofre de elección del héroe", 1)));
        Assert.Null(MetasDeMapa.DeNodo(N(2, "Lingote de mithril", 1)));
    }

    [Fact]
    public void Suma_lo_que_falta_de_la_ruta_y_elige_el_proximo()
    {
        var raiz = N(100, "Legendaria", 1);
        var a = N(1000, "Rama A", 1); a.Hijos.Add(N(69392, "Chispa de línea ley", 150, 20));
        var b = N(1001, "Rama B", 1); b.Hijos.Add(N(69392, "Chispa de línea ley", 100)); b.Hijos.Add(N(69434, "Botella de aceite de aeronave", 50, 50));   // el aceite ya lo tienes
        raiz.Hijos.Add(a); raiz.Hijos.Add(b);
        var utiles = MetasDeMapa.DeRuta(raiz);
        var chispa = Assert.Single(utiles);
        Assert.Equal(230, chispa.faltan);

        var ahora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var prox = new List<Ocurrencia> { O("hot-vb", 1, ahora.AddMinutes(10)), O("hot-td", 2, ahora.AddMinutes(25), "King of the Jungle") };
        var p = MetasDeMapa.Proximo(utiles, ahora, TimeSpan.FromMinutes(60), prox);
        Assert.Equal("hot-td:2", p?.o.Clave);   // el del aceite empieza antes, pero el aceite no te falta
        Assert.Equal("empieza en 25 min", MetasDeMapa.Cuando(p!.Value.o, ahora));
        Assert.Null(MetasDeMapa.Proximo(utiles, ahora, TimeSpan.FromMinutes(20), prox));   // fuera de la ventana
        Assert.Equal("empieza en 2 h 05 min", MetasDeMapa.Cuando(O("x", 1, ahora.AddMinutes(125)), ahora));
    }

    [Fact]
    public void Revision_lo_hecho_hoy_solo_quita_los_cofres_y_no_tapa_al_siguiente()
    {
        var ahora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var vb = O("hot-vb", 1, ahora.AddMinutes(10)); var td = O("hot-td", 2, ahora.AddMinutes(40));
        var cofre = (N(1, "Umbral Verdeante: Cofre de elección del héroe", 3), 3, "hot-vb:1", "Umbral Verdeante");
        var chispa = (N(69392, "Chispa de línea ley", 100), 100, "hot-td:2", "Profundidades Enredadas");
        bool Hecho(Ocurrencia o) => o.Clave == "hot-vb:1";   // el cofre del Umbral ya lo abriste hoy
        var p = MetasDeMapa.Proximo(new[] { cofre, chispa }, ahora, TimeSpan.FromMinutes(60), new[] { vb, td }, Hecho);
        Assert.Equal("hot-td:2", p?.o.Clave);   // antes, el del Umbral (hecho) tapaba al de Chak
        // El aceite se sigue consiguiendo aunque hayas abierto el cofre: no se quita
        var aceite = (N(69434, "Botella de aceite de aeronave", 50), 50, "hot-vb:1", "Umbral Verdeante");
        Assert.Equal("hot-vb:1", MetasDeMapa.Proximo(new[] { aceite }, ahora, TimeSpan.FromMinutes(60), new[] { vb }, Hecho)?.o.Clave);
        // Nunca «en 0 min» antes de empezar
        Assert.Equal("empieza en 1 min", MetasDeMapa.Cuando(O("x", 1, ahora.AddSeconds(20)), ahora));
    }

    [Fact]
    public void El_plan_avisa_del_metaevento()
    {
        var d = new DatosPlan(true, true) { MetaObjetivo = ("King of the Jungle", "Profundidades Enredadas", "Chispa de línea ley", 230, "Nevermore", TimeSpan.FromMinutes(12)) };
        var t = Assert.Single(PlanDeHoy.Calcular(d, 50), x => x.Clave == "metaobj:King of the Jungle");
        Assert.Contains("empieza en 12 min", t.Titulo);
        Assert.Contains("te faltan 230 × Chispa de línea ley", t.Detalle);
        Assert.Equal(2, t.Prioridad);   // en 15 minutos o menos, arriba
        Assert.Contains("está en marcha", Assert.Single(PlanDeHoy.Calcular(d with { MetaObjetivo = d.MetaObjetivo!.Value with { Item6 = TimeSpan.FromMinutes(-3) } }, 50), x => x.Clave!.StartsWith("metaobj")).Titulo);
    }
}
