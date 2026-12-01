using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 2.2: tu armería legendaria (los huecos que cubres y te faltan, la más cercana), en el plan y en tu progreso.</summary>
public class PruebasVersion220
{
    // Un trozo de /v2/legendaryarmory?ids=all y de /v2/items (con los tipos y copias de verdad)
    private const string Lista = """
        [{"id":1,"max_count":1},{"id":2,"max_count":1},{"id":3,"max_count":2},{"id":4,"max_count":1},{"id":5,"max_count":7},
         {"id":6,"max_count":4},{"id":7,"max_count":4},{"id":8,"max_count":2},{"id":9,"max_count":1},{"id":10,"max_count":2},{"id":95093,"max_count":1}]
        """;
    private const string Objetos = """
        [{"id":1,"name":"Capucha","type":"Armor","icon":"i","details":{"type":"Helm","weight_class":"Light"}},
         {"id":2,"name":"Capucha 2","type":"Armor","details":{"type":"Helm","weight_class":"Light"}},
         {"id":3,"name":"Confluencia","type":"Trinket","details":{"type":"Ring"}},
         {"id":4,"name":"Coalescencia","type":"Trinket","details":{"type":"Ring"}},
         {"id":5,"name":"Runa legendaria","type":"UpgradeComponent","details":{"type":"Rune"}},
         {"id":6,"name":"Haz","type":"Weapon","details":{"type":"Sword"}},
         {"id":7,"name":"Jornal Estelar","type":"Weapon","details":{"type":"Sword"}},
         {"id":8,"name":"Tridente","type":"Weapon","details":{"type":"Trident"}},
         {"id":9,"name":"Casco acuático","type":"Armor","details":{"type":"HelmAquatic","weight_class":"Heavy"}},
         {"id":10,"name":"Rara","type":"Gizmo","details":{"type":"Default"}},
         {"id":95093,"name":"¡Equipamiento legendario desbloqueado!","type":"Trinket","details":{"type":"Accessory"}},
         {"id":77,"name":"No está en la armería","type":"Back"}]
        """;

    private static List<PiezaLegendaria> Piezas()
    {
        using var l = JsonDocument.Parse(Lista);
        using var o = JsonDocument.Parse(Objetos);
        return Armeria.LeerPiezas(l.RootElement, o.RootElement.EnumerateArray());
    }

    [Fact]
    public void Lee_las_legendarias_con_su_hueco_y_sus_copias()
    {
        var p = Piezas();
        // Fuera: el aviso viejo, lo que no ocupa hueco y lo que no está en la lista de la armería
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }, p.Select(x => x.Id).OrderBy(x => x));
        Assert.Equal("Armor:Light:Helm", p.Single(x => x.Id == 1).Grupo);
        Assert.Equal("Ring", p.Single(x => x.Id == 3).Grupo);
        Assert.Equal(7, p.Single(x => x.Id == 5).Max);
        Assert.Equal(("Armadura", "Cabeza (ligera)"), Armeria.Nombre("Armor:Light:Helm"));
        Assert.Equal((Armeria.Acuatico, "Tridente"), Armeria.Nombre("Weapon:Trident"));
        Assert.Equal(Armeria.Acuatico, Armeria.Nombre("Armor:Heavy:HelmAquatic").seccion);
        // Todos los tipos de arma y piezas tienen nombre en español
        Assert.All(Armeria.TiposArma.Keys, t => Assert.NotEqual("", Armeria.Nombre("Weapon:" + t).seccion));
    }

    [Fact]
    public void Cuenta_los_huecos_que_cubres()
    {
        // Una capucha, una Confluencia (caben 2 en el hueco de anillos) y 9 runas (caben 7)
        var tuyas = new Dictionary<int, int> { [1] = 1, [3] = 1, [5] = 9 };
        var g = Armeria.Grupos(Piezas(), tuyas);
        var cabeza = g.Single(x => x.Grupo == "Armor:Light:Helm");
        Assert.True(cabeza.Lleno);
        Assert.Equal(1, cabeza.Huecos);   // dos legendarias de cabeza, pero un solo hueco
        var anillos = g.Single(x => x.Grupo == "Ring");
        Assert.Equal(2, anillos.Huecos);
        Assert.Equal(1, anillos.Cubiertos);
        Assert.False(anillos.Lleno);
        Assert.Equal(7, g.Single(x => x.Grupo == "Rune").Cubiertos);   // nunca más de los que caben
        Assert.Equal(4, g.Single(x => x.Grupo == "Weapon:Sword").Huecos);
        Assert.Equal((1, 1), Armeria.Peso(g, "Light"));
        Assert.Equal((7, 7), Armeria.Seccion(g, Armeria.Mejoras));
        Assert.Equal((1, 2), Armeria.Seccion(g, Armeria.Abalorios));
        // El orden: armadura, abalorios, mejoras, armas
        Assert.True(g.FindIndex(x => x.Grupo == "Armor:Light:Helm") < g.FindIndex(x => x.Grupo == "Ring"));
        Assert.True(g.FindIndex(x => x.Grupo == "Rune") < g.FindIndex(x => x.Grupo == "Weapon:Sword"));
    }

    [Fact]
    public void Las_candidatas_son_las_de_huecos_sin_llenar_y_sin_las_de_bajo_el_agua()
    {
        var tuyas = new Dictionary<int, int> { [1] = 1, [3] = 1 };
        var c = Armeria.Candidatas(Armeria.Grupos(Piezas(), tuyas), tuyas).Select(p => p.Id).ToList();
        Assert.DoesNotContain(1, c);   // la cabeza ya está
        Assert.DoesNotContain(2, c);   // ni otra de cabeza
        Assert.Contains(4, c);         // el otro anillo, sí (el hueco tiene 2)
        Assert.Contains(3, c);         // Confluencia: tienes 1 y caben 2 de ella (solo se deja fuera con todas las copias que caben)
        Assert.DoesNotContain(9, c);   // lo de bajo el agua no se propone
    }

    [Fact]
    public void Lo_tuyo_sale_de_la_armeria_y_no_del_banco()
    {
        var c = new DatosCuenta { Ubicaciones = new() { [1] = new() { (DatosCuenta.Armeria, 1) }, [3] = new() { ("Banco", 1) }, [5] = new() { (DatosCuenta.Armeria, 2), ("Banco", 1) } } };
        var t = Armeria.Tuyas(c);
        Assert.Equal(1, t[1]);
        Assert.False(t.ContainsKey(3));
        Assert.Equal(2, t[5]);
    }

    private static Armeria.Cercania Cerca(int id, string grupo, double hecho, long oro, int bloqueos = 0, bool comprable = false, int dias = 0) =>
        new(new PiezaLegendaria(id, "L" + id, "", grupo, 1), hecho, oro, dias, Enumerable.Range(0, bloqueos).Select(i => "b" + i).ToList(), comprable);

    [Fact]
    public void La_mas_cercana_de_cada_tipo()
    {
        var todas = new[]
        {
            Cerca(1, "Armor:Light:Helm", 0.45, 100), Cerca(2, "Armor:Light:Boots", 0.45, 90),   // la misma armadura: sale una
            Cerca(3, "Rune", 0.40, 50), Cerca(4, "Back", 0.38, 300, 3), Cerca(5, "Weapon:Sword", 0.10, 10), Cerca(6, "Ring", 0.39, 999, 1),
        };
        var m = Armeria.MasCerca(todas);
        Assert.Equal(new[] { 2, 3, 6, 5 }, m.Select(x => x.Pieza.Id));   // a igualdad de %, la más barata; los anillos ganan a la espalda
        // Lo que se ve y el orden cuadran: 44,6 % sale como 45 % y va con las de 45 %
        Assert.Equal(45, Cerca(9, "Rune", 0.446, 1).Porcentaje);
    }

    [Fact]
    public void El_plan_dice_la_legendaria_para_la_que_ya_te_llega()
    {
        var todas = new[]
        {
            Cerca(1, "Rune", 0.40, 1_450_000, comprable: true),
            Cerca(2, "Back", 0.90, 100_000, bloqueos: 1, comprable: true),   // falta algo que se consigue jugando
            Cerca(3, "Ring", 0.80, 9_000_000, comprable: true),              // no te llega el oro
            Cerca(4, "Amulet", 0.95, 10_000),                                 // te faltan monedas de la cartera
            Cerca(5, "Relic", 0.50, 100_000, comprable: true),               // ya la sigues
        };
        var p = Armeria.ParaElPlan(todas, 8_310_000, new[] { 5 });
        Assert.Equal(1, p?.Pieza.Id);
        Assert.Null(Armeria.ParaElPlan(todas, 1_000, Array.Empty<int>()));

        var d = new DatosPlan(true, true) { Legendaria = (91536, "Runa legendaria", 1_450_000) };
        var t = Assert.Single(PlanDeHoy.Calcular(d, 50), x => x.Clave == "legendaria:91536");
        Assert.Contains("Runa legendaria", t.Titulo);
        Assert.Equal("objeto:91536", t.Accion);
        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true), 50), x => x.Clave?.StartsWith("legendaria") == true);
    }

    [Fact]
    public void Las_fotos_de_antes_se_leen_y_las_nuevas_llevan_las_legendarias()
    {
        var vieja = JsonSerializer.Deserialize<Instantanea>("""{"Puntos":10,"Logros":2,"RangoMcM":3,"Fractales":4,"Horas":5,"Cuenta":"A.1","Maestria":7}""")!;
        Assert.Null(vieja.Legendarias);
        Assert.Equal(7, vieja.Maestria);
        var nueva = new Instantanea(10, 5, 1, 1, 1, 2, 3, 4, 5) { Cuenta = "A.1", Legendarias = 3 };
        Assert.Equal(3, JsonSerializer.Deserialize<Instantanea>(JsonSerializer.Serialize(nueva))!.Legendarias);
    }

    [Fact]
    public void Revision_runas_distintas_no_son_un_juego_y_el_aviso_viejo_no_cuenta()
    {
        // Dos runas legendarias distintas con 4 copias cada una: el juego de runas lleva 4, no 8
        var piezas = new List<PiezaLegendaria> { new(1, "R1", "", "Rune", 7), new(2, "R2", "", "Rune", 7), new(3, "A1", "", "Ring", 2), new(4, "A2", "", "Ring", 1) };
        var g = Armeria.Grupos(piezas, new Dictionary<int, int> { [1] = 4, [2] = 4, [3] = 1, [4] = 1 });
        Assert.Equal(4, g.Single(x => x.Grupo == "Rune").Tienes);
        Assert.Equal(2, g.Single(x => x.Grupo == "Ring").Tienes);   // dos anillos distintos sí llenan el hueco
        // El aviso «¡Equipamiento legendario desbloqueado!» no es una legendaria tuya
        var c = new DatosCuenta { Ubicaciones = new() { [Armeria.AvisoViejo] = new() { (DatosCuenta.Armeria, 1) } } };
        Assert.Equal(0, Armeria.Cuantas(c));
    }

    [Fact]
    public void Revision_la_firma_no_cambia_con_cada_lectura_de_la_cuenta()
    {
        var piezas = new List<PiezaLegendaria> { new(1, "R1", "", "Rune", 7) };
        var a = new DatosCuenta { Cuenta = "A.1", Fecha = new DateTime(2026, 12, 1, 10, 0, 0) };
        var b = a with { Fecha = a.Fecha.AddMinutes(1) };
        Assert.Equal(AlfaWars.Interfaz.VentanaAlfa.Firma(a, piezas), AlfaWars.Interfaz.VentanaAlfa.Firma(b, piezas));
        var otra = a with { Objetos = new() { [19721] = 5 } };
        Assert.NotEqual(AlfaWars.Interfaz.VentanaAlfa.Firma(a, piezas), AlfaWars.Interfaz.VentanaAlfa.Firma(otra, piezas));
    }

    [Fact]
    public void Ctrl_K_encuentra_la_armeria()
    {
        Assert.Equal("cuenta:ARMERÍA LEGENDARIA", Paleta.Filtrar(Paleta.Fijos, "armeria", 5).First().Id);
        Assert.Contains(Paleta.Filtrar(Paleta.Fijos, "legendary armory", 5), c => c.Id == "cuenta:ARMERÍA LEGENDARIA");
    }
}
