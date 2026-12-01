using System.Text.Json;
using AlfaWars.Datos;
using AlfaWars.Personajes;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 2.4: la revisión del equipo de cada personaje y sus cumpleaños (también en el plan).</summary>
public class PruebasVersion240
{
    private static Dictionary<int, JsonElement> Objetos(string json)
    {
        using var d = JsonDocument.Parse(json);
        return d.RootElement.EnumerateArray().ToDictionary(x => x.GetProperty("id").GetInt32(), x => x.Clone());
    }

    private static readonly Dictionary<int, JsonElement> Obj = Objetos("""
        [{"id":1,"rarity":"Exotic","type":"Armor","details":{"type":"Helm","infusion_slots":[]}},
         {"id":2,"rarity":"Ascended","type":"Armor","details":{"type":"Coat","infusion_slots":[{"flags":["Infusion"]}]}},
         {"id":3,"rarity":"Ascended","type":"Trinket","details":{"type":"Ring","infusion_slots":[{"flags":["Infusion"]},{"flags":["Infusion"]},{"flags":["Infusion"]}]}},
         {"id":4,"rarity":"Legendary","type":"Weapon","details":{"type":"Greatsword","infusion_slots":[{"flags":["Infusion"]},{"flags":["Infusion"]}]}},
         {"id":5,"rarity":"Ascended","type":"Weapon","details":{"type":"Sword","infusion_slots":[{"flags":["Infusion"]}]}},
         {"id":6,"rarity":"Exotic","type":"Armor","details":{"type":"HelmAquatic"}},
         {"id":7,"rarity":"Ascended","type":"Trinket","details":{"type":"Amulet","infusion_slots":[{"flags":["Enrichment"]}]}},
         {"id":8,"rarity":"Ascended","type":"UpgradeComponent","details":{"type":"Default","infusion_upgrade_flags":["Enrichment"]}}]
        """);

    private static Pieza P(string ranura, int id, int mejoras = 0, int infusiones = 0) =>
        new(ranura, id, Enumerable.Repeat(99, mejoras).ToArray(), Enumerable.Repeat(98, infusiones).ToArray(), null, null, "Equipped", Array.Empty<int>());

    private static List<Pieza> Completo() =>
        Fichas.Armadura.Select(r => P(r, 2, 1, 1)).Concat(Fichas.Abalorios.Where(r => r != "Amulet").Select(r => P(r, 3, 0, 3)))
            .Append(P("Amulet", 7)).Append(P("WeaponA1", 4, 2, 2)).ToList();   // el amuleto sin enriquecimiento: no es un hueco de infusión

    [Fact]
    public void Todo_en_orden_no_dice_nada()
    {
        Assert.Empty(RevisionEquipo.Revisar(Completo(), Obj));
    }

    [Fact]
    public void Encuentra_lo_que_mejorar()
    {
        var puesto = Completo();
        puesto[0] = P("Helm", 1);                      // exótico y sin runa
        puesto[1] = P("Shoulders", 2, 1, 0);          // 1 hueco de infusión vacío
        puesto.RemoveAll(p => p.Ranura == "Ring2");   // sin anillo
        puesto[puesto.FindIndex(p => p.Ranura == "WeaponA1")] = P("WeaponA1", 4, 1, 2);   // mandoble con un solo sello
        puesto.Add(P("WeaponB1", 5, 0, 1));          // espada sin sello
        puesto.Add(P("HelmAquatic", 6));             // lo de bajo el agua no se revisa
        var r = RevisionEquipo.Revisar(puesto, Obj);
        Assert.Contains(r, a => a.Tipo == RevisionEquipo.Ascender && a.Ranura == "Helm");
        Assert.Contains(r, a => a.Tipo == RevisionEquipo.Runa && a.Ranura == "Helm");
        Assert.Contains(r, a => a.Tipo == RevisionEquipo.Infusion && a.Ranura == "Shoulders" && a.N == 1);
        Assert.Contains(r, a => a.Tipo == RevisionEquipo.Vacio && a.Ranura == "Ring2");
        Assert.Contains(r, a => a.Tipo == RevisionEquipo.Sello && a.Ranura == "WeaponA1" && a.Texto.Contains("dos manos"));
        Assert.Contains(r, a => a.Tipo == RevisionEquipo.Sello && a.Ranura == "WeaponB1");
        Assert.DoesNotContain(r, a => a.Ranura == "HelmAquatic");
        Assert.Equal(5, RevisionEquipo.Piezas(r));   // casco, hombreras, anillo 2, arma A y arma B
        // Agrupado, en el orden en que conviene arreglarlo
        var g = RevisionEquipo.Agrupar(r);
        Assert.Equal(new[] { "Sin pieza", "Sin runa", "Sin sello", "Huecos de infusión vacíos", "Sin ascender" }, g.Select(x => x.titulo));
        Assert.Contains("(le falta uno: es de dos manos)", g.Single(x => x.tipo == RevisionEquipo.Sello).detalle);
        Assert.Contains("1 hueco sin pieza", RevisionEquipo.Resumen(r));
        Assert.Contains("2 armas sin sello", RevisionEquipo.Resumen(r));
    }

    [Fact]
    public void Revision_el_enriquecimiento_no_cuenta_y_la_armeria_no_se_marca()
    {
        // Un anillo con 2 infusiones y el enriquecimiento colado en la lista: sigue faltando 1 de 3
        var puesto = Completo();
        puesto[puesto.FindIndex(p => p.Ranura == "Ring1")] = new("Ring1", 3, Array.Empty<int>(), new[] { 98, 98, 8 }, null, null, "Equipped", Array.Empty<int>());
        Assert.Equal(1, Assert.Single(RevisionEquipo.Revisar(puesto, Obj)).N);
        // Una pieza de la armería legendaria sin mejoras en la respuesta: no se marca
        puesto = Completo();
        puesto[0] = new("Helm", 1, Array.Empty<int>(), Array.Empty<int>(), null, null, "EquippedFromLegendaryArmory", Array.Empty<int>());
        Assert.Empty(RevisionEquipo.Revisar(puesto, Obj));
        // El cumpleaños, con el día UTC (como el plan)
        Assert.True(Cumpleanos.EsHoy(new DateTime(2020, 11, 29, 0, 22, 0, DateTimeKind.Utc), new DateTime(2026, 11, 29, 23, 0, 0, DateTimeKind.Utc)));
        Assert.False(Cumpleanos.EsHoy(default, DateTime.UtcNow));
    }

    [Fact]
    public void Sin_los_datos_del_objeto_solo_mira_la_runa()
    {
        var puesto = Completo();
        puesto[0] = P("Helm", 777);   // un objeto que no se pudo leer
        var r = RevisionEquipo.Revisar(puesto, Obj);
        Assert.Equal(new[] { RevisionEquipo.Runa }, r.Select(a => a.Tipo));
    }

    [Fact]
    public void Los_cumpleanos()
    {
        var creado = new DateTime(2020, 11, 29, 18, 0, 0);
        Assert.Equal((new DateTime(2026, 11, 29), 6), Cumpleanos.Proximo(creado, new DateTime(2026, 11, 29)));   // hoy
        Assert.Equal((new DateTime(2027, 11, 29), 7), Cumpleanos.Proximo(creado, new DateTime(2026, 12, 1)));    // ya pasó: el del año que viene
        Assert.Equal((new DateTime(2027, 6, 9), 1), Cumpleanos.Proximo(new DateTime(2026, 6, 9), new DateTime(2026, 6, 9)));   // el día que lo creaste no es su cumpleaños
        Assert.Equal((new DateTime(2025, 2, 28), 1), Cumpleanos.Proximo(new DateTime(2024, 2, 29), new DateTime(2025, 1, 1)));   // 29 de febrero
        Assert.Equal("hoy cumple 6 años 🎂", Cumpleanos.Texto(creado, new DateTime(2026, 11, 29)));
        Assert.Equal("cumple 6 años mañana", Cumpleanos.Texto(creado, new DateTime(2026, 11, 28)));
        Assert.Equal("cumple 1 año en 3 días (12/06)", Cumpleanos.Texto(new DateTime(2025, 6, 12), new DateTime(2026, 6, 9)));
    }

    [Fact]
    public void El_plan_avisa_del_cumpleanos()
    {
        var d = new DatosPlan(true, true) { Cumpleanos = new() { ("Personaje 1", 6, "Toxica") } };
        var t = Assert.Single(PlanDeHoy.Calcular(d, 50), x => x.Clave == "cumple:Toxica");
        Assert.Contains("Personaje 1", t.Titulo);   // el nombre que se enseña (modo retransmitir)
        Assert.Equal("personaje:Toxica", t.Accion);
        Assert.Contains("6 años", t.Titulo);
        Assert.Contains("regalo", t.Detalle);
        Assert.DoesNotContain(PlanDeHoy.Calcular(new DatosPlan(true, true), 50), x => x.Clave?.StartsWith("cumple") == true);
    }

    [Fact]
    public void Los_personajes_guardados_antes_se_leen()
    {
        var viejo = JsonSerializer.Deserialize<Api.Personaje>("""{"Nombre":"A","Profesion":"Mesmer","Raza":"Human","Nivel":80,"Horas":10,"Disciplinas":[]}""")!;
        Assert.Equal(default, viejo.Creado);
        var nuevo = viejo with { Creado = new DateTime(2020, 1, 2) };
        Assert.Equal(new DateTime(2020, 1, 2), JsonSerializer.Deserialize<Api.Personaje>(JsonSerializer.Serialize(nuevo))!.Creado);
    }
}
