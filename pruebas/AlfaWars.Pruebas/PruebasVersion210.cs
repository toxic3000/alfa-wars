using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 2.1: tus maestrías (qué llevas, puntos sin gastar y para qué te llegan), en el plan y en tu progreso.</summary>
public class PruebasVersion210
{
    // Un trozo de /v2/masteries (en español) y de /v2/account/masteries, con los datos de verdad de Secrets of the Obscure
    private const string Pistas = """
        [{"id":36,"name":"Aprendiz de vuelo","region":"Sky","order":2,"levels":[{"name":"A","point_cost":2,"exp_cost":254000},{"name":"B","point_cost":2,"exp_cost":1},{"name":"C","point_cost":3,"exp_cost":1},{"name":"D","point_cost":3,"exp_cost":1},{"name":"E","point_cost":4,"exp_cost":1},{"name":"F","point_cost":5,"exp_cost":1},{"name":"G","point_cost":6,"exp_cost":1}]},
         {"id":37,"name":"Resguardo Astral","region":"Sky","order":3,"levels":[{"name":"Comodidades astrales","point_cost":2,"exp_cost":1},{"name":"R2","point_cost":3,"exp_cost":1},{"name":"R3","point_cost":4,"exp_cost":1},{"name":"R4","point_cost":5,"exp_cost":1},{"name":"R5","point_cost":6,"exp_cost":1},{"name":"R6","point_cost":7,"exp_cost":1}]},
         {"id":38,"name":"Investigación del Corazón de lo Oscuro","region":"Sky","order":1,"levels":[{"name":"I1","point_cost":2,"exp_cost":1},{"name":"I2","point_cost":3,"exp_cost":1},{"name":"I3","point_cost":4,"exp_cost":1},{"name":"I4","point_cost":5,"exp_cost":1},{"name":"Guía final","point_cost":6,"exp_cost":1}]},
         {"id":43,"name":"Montura garrabélica","region":"Wild","order":0,"levels":[{"name":"Nueve vidas","point_cost":2,"exp_cost":1},{"name":"W2","point_cost":3,"exp_cost":1}]},
         {"id":99,"name":"Sin niveles","region":"Sky","order":9,"levels":"raro"}]
        """;

    private static List<PistaMaestria> LeerPistas() { using var d = JsonDocument.Parse(Pistas); return Maestrias.LeerPistas(d.RootElement); }

    [Fact]
    public void Lee_las_pistas_con_la_region_de_los_puntos()
    {
        var p = LeerPistas();
        Assert.Equal(4, p.Count);   // la que no trae niveles bien, fuera
        Assert.All(p.Where(x => x.Id != 43), x => Assert.Equal("Secrets of the Obscure", x.Region));
        Assert.Equal("Janthir Wilds", p.Single(x => x.Id == 43).Region);
        Assert.Equal(254000, p.Single(x => x.Id == 36).Niveles[0].Exp);
        // Todas las regiones de /v2/masteries tienen su nombre de la cuenta (y en español)
        Assert.All(Maestrias.RegionDeCuenta.Values, r => Assert.True(AlfaWars.Interfaz.Textos.Regiones.ContainsKey(r), r));
    }

    [Fact]
    public void Los_niveles_de_la_cuenta_cuadran_con_los_puntos_gastados()
    {
        // «level» es el índice del último nivel: 6 en una pista de 7 es que la tienes entera. Así cuadra con los 41 gastados de la cuenta real
        using var d = JsonDocument.Parse("""[{"id":36,"level":6},{"id":37,"level":0},{"id":38,"level":3}]""");
        var hechos = Maestrias.LeerCuenta(d.RootElement);
        Assert.Equal(7, hechos[36]);
        Assert.Equal(1, hechos[37]);
        var r = Maestrias.Resumen(LeerPistas(), hechos, new List<Maestria> { new("Secrets of the Obscure", 43, 41) }).Single(x => x.Region == "Secrets of the Obscure");
        int gastados = r.Pistas.Sum(p => p.pista.Niveles.Take(p.hechos).Sum(n => n.Puntos));
        Assert.Equal(41, gastados);
        Assert.Equal(2, r.SinGastar);
        Assert.Equal(12, r.NivelesHechos);
        Assert.Equal(18, r.NivelesTotal);
    }

    [Fact]
    public void Dice_para_que_te_llegan_los_puntos()
    {
        using var d = JsonDocument.Parse("""[{"id":36,"level":6},{"id":37,"level":0},{"id":38,"level":3}]""");
        var resumen = Maestrias.Resumen(LeerPistas(), Maestrias.LeerCuenta(d.RootElement),
            new List<Maestria> { new("Secrets of the Obscure", 43, 41), new("Janthir Wilds", 1, 0), new("Central Tyria", 5, 5) });
        var soto = resumen.Single(x => x.Region == "Secrets of the Obscure");
        // Siguientes: Investigación (orden 1, nivel 5: 6 puntos) y Resguardo (orden 3, nivel 2: 3 puntos). Con 2 puntos no llega a ninguno
        Assert.Equal(new[] { 38, 37 }, soto.Siguientes.Select(s => s.Pista.Id));
        Assert.Empty(soto.TeLlegaPara);
        Assert.Equal(31, soto.PuntosParaTodo);
        Assert.Equal(29, soto.PuntosPorConseguir);
        // Janthir: 1 punto sin gastar y la garrabélica sin empezar (cuesta 2): tampoco
        Assert.Empty(resumen.Single(x => x.Region == "Janthir Wilds").TeLlegaPara);
        Assert.Null(Maestrias.ParaElPlan(resumen));
        // Tyria central no tiene pistas en este trozo, pero sus puntos salen igual
        Assert.Contains(resumen, x => x.Region == "Central Tyria" && x.Pistas.Count == 0);

        // Con 5 sin gastar en SotO: le llega para Resguardo (3), no para Investigación (6)
        var mas = Maestrias.Resumen(LeerPistas(), Maestrias.LeerCuenta(d.RootElement), new List<Maestria> { new("Secrets of the Obscure", 46, 41), new("Janthir Wilds", 2, 0) });
        var plan = Maestrias.ParaElPlan(mas);
        Assert.NotNull(plan);
        Assert.Equal("Secrets of the Obscure", plan!.Value.region.Region);   // la de más puntos sin gastar
        Assert.Equal("R2", plan.Value.siguiente.Nivel.Nombre);
        Assert.Equal(new[] { 37 }, plan.Value.region.TeLlegaPara.Select(s => s.Pista.Id));
    }

    [Fact]
    public void Una_region_terminada_no_pide_nada()
    {
        var pistas = LeerPistas().Where(p => p.Id == 43).ToList();
        var r = Maestrias.Resumen(pistas, new Dictionary<int, int> { [43] = 9 }, new List<Maestria> { new("Janthir Wilds", 8, 5) }).Single();
        Assert.True(r.Terminada);
        Assert.Equal(2, r.NivelesHechos);   // nunca más que los niveles que hay
        Assert.Empty(r.Siguientes);
        Assert.Equal(0, r.PuntosPorConseguir);
        Assert.Equal("terminada", Maestrias.Avance(2, 2));
        Assert.Equal("1/5", Maestrias.Avance(1, 5));
    }

    [Fact]
    public void El_plan_recuerda_gastar_los_puntos()
    {
        var d = new DatosPlan(true, true) { Maestria = ("Secrets of the Obscure", 5, "Resguardo Astral", "R2", 3) };
        var t = Assert.Single(PlanDeHoy.Calcular(d, 50), x => x.Clave == "maestria:Secrets of the Obscure");
        Assert.Contains("5 puntos de maestría sin gastar", t.Titulo);
        Assert.Contains("«Resguardo Astral: R2» (3 puntos)", t.Detalle);
        Assert.Equal("cuenta:MAESTRÍAS", t.Accion);
        Assert.Equal(2, t.Minutos);
        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true), 50), x => x.Clave?.StartsWith("maestria") == true);
    }

    [Fact]
    public void Las_fotos_de_antes_siguen_leyendose_y_las_nuevas_llevan_las_maestrias()
    {
        // Una foto guardada por la 1.7-2.0 (sin «Maestria») se lee igual
        var vieja = JsonSerializer.Deserialize<Instantanea>("""{"Puntos":10,"Oro":5,"Karma":1,"Laureles":1,"Aclamacion":1,"Logros":2,"RangoMcM":3,"Fractales":4,"Horas":5,"Cuenta":"A.1"}""")!;
        Assert.Null(vieja.Maestria);
        Assert.Equal(10, vieja.Puntos);
        var nueva = new Instantanea(10, 5, 1, 1, 1, 2, 3, 4, 5) { Cuenta = "A.1", Maestria = 120 };
        Assert.Equal(120, JsonSerializer.Deserialize<Instantanea>(JsonSerializer.Serialize(nueva))!.Maestria);
    }

    [Fact]
    public void Los_puntos_con_el_codigo_de_region_se_juntan_con_sus_pistas()
    {
        // Revisión de la 2.1: si la API diera los puntos con el código («Wild»), no debe salir la región dos veces
        var r = Maestrias.Resumen(LeerPistas(), new Dictionary<int, int>(), new List<Maestria> { new("Wild", 3, 0) });
        var j = Assert.Single(r, x => x.Region == "Janthir Wilds");
        Assert.Equal(3, j.SinGastar);
        Assert.Single(j.TeLlegaPara);
        Assert.DoesNotContain(r, x => x.Region == "Wild");
    }

    [Fact]
    public void Ctrl_K_encuentra_las_maestrias()
    {
        var r = Paleta.Filtrar(Paleta.Fijos, "maestrias", 5);
        Assert.Equal("cuenta:MAESTRÍAS", r.First().Id);
        Assert.Contains(Paleta.Filtrar(Paleta.Fijos, "mastery", 5), c => c.Id == "cuenta:MAESTRÍAS");
    }
}
