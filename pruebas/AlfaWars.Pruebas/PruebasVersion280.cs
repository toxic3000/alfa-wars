using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 2.8: la legendaria que más te sirve, según tus personajes.</summary>
public class PruebasVersion280
{
    private static List<GrupoArmeria> Grupos(Dictionary<int, int>? tuyas = null)
    {
        var piezas = new List<PiezaLegendaria>();
        int id = 1;
        foreach (var peso in new[] { "Light", "Medium", "Heavy" })
            foreach (var pieza in Armeria.PiezasArmadura.Keys)
                piezas.Add(new(id++, $"{pieza} {peso}", "", $"Armor:{peso}:{pieza}", 1));
        piezas.Add(new(100, "Mandoble", "", "Weapon:Greatsword", 2));
        piezas.Add(new(101, "Rifle", "", "Weapon:Rifle", 2));
        piezas.Add(new(102, "Pistola", "", "Weapon:Pistol", 4));
        piezas.Add(new(103, "Anillo", "", "Ring", 2));
        piezas.Add(new(104, "Arpón", "", "Weapon:Speargun", 2));
        piezas.Add(new(105, "Lanza", "", "Weapon:Harpoon", 4));
        return Armeria.Grupos(piezas, tuyas ?? new());
    }

    // Como la cuenta real: 3 pesados, 3 ligeros y 1 medio de nivel 80, y un guardabosques de nivel 50 que no cuenta
    private static readonly List<Armeria.UsoPersonaje> Pjs = new()
    {
        new("Warrior", 80, new[] { "Rifle", "Axe", "Shield" }), new("Guardian", 80, new[] { "Greatsword", "Scepter" }), new("Revenant", 80, new[] { "Greatsword", "Sword" }),
        new("Mesmer", 80, new[] { "Greatsword", "Staff" }), new("Mesmer", 80, new[] { "Dagger", "Sword", "Harpoon" }), new("Necromancer", 80, new[] { "Axe", "Warhorn" }),
        new("Engineer", 80, new[] { "Rifle" }), new("Ranger", 50, new[] { "Greatsword", "Axe" }),
    };

    [Fact]
    public void Cuenta_cuantos_personajes_usarian_cada_hueco()
    {
        var uso = Armeria.Uso(Grupos(), Pjs);
        Assert.Equal(3, uso["Armor:Heavy:Helm"]);
        Assert.Equal(1, uso["Armor:Medium:Coat"]);   // el guardabosques de nivel 50 no cuenta
        Assert.Equal(3, uso["Weapon:Greatsword"]);
        Assert.Equal(2, uso["Weapon:Rifle"]);
        Assert.Equal(0, uso["Weapon:Pistol"]);
        Assert.Equal(7, uso["Ring"]);                // los abalorios, todos
        Assert.Equal(1, uso["Weapon:Harpoon"]);      // la lanza de tierra (la API la llama «Harpoon»)
    }

    [Fact]
    public void Lo_que_mas_te_sirve()
    {
        var g = Grupos();
        var u = Armeria.MasUtil(g, new Dictionary<int, int>(), Armeria.Uso(g, Pjs));
        // Armadura pesada y ligera (3), mandoble (3), rifle (2); nada de pistola (nadie) ni de bajo el agua
        Assert.Equal(new[] { "Armadura ligera", "Armadura pesada", "Mandoble", "Rifle" }, u.Select(x => x.Nombre));
        Assert.Equal("6 piezas", u[0].Falta);
        Assert.Equal(6, u[0].Grupos.Count);

        // Con el mandoble ya lleno (2 de 2) y una pieza pesada, el mandoble sale y la pesada dice lo que falta
        var tuyas = new Dictionary<int, int> { [100] = 2, [13] = 1 };
        var g2 = Grupos(tuyas);
        var u2 = Armeria.MasUtil(g2, tuyas, Armeria.Uso(g2, Pjs));
        Assert.DoesNotContain(u2, x => x.Nombre == "Mandoble");
        Assert.Equal("te faltan 5 de 6 piezas", u2.Single(x => x.Nombre == "Armadura pesada").Falta);
    }

    [Fact]
    public void De_cada_tipo_primero_la_que_usarian_tus_personajes()
    {
        Armeria.Cercania C(int id, string grupo, double hecho) => new(new PiezaLegendaria(id, "L" + id, "", grupo, 2), hecho, 100, 0, new());
        var todas = new[] { C(1, "Weapon:ShortBow", 0.35), C(2, "Weapon:Greatsword", 0.20), C(3, "Rune", 0.40) };
        Assert.Equal(new[] { 3, 1 }, Armeria.MasCerca(todas).Select(x => x.Pieza.Id));   // sin saberlo, la más cercana
        var uso = new Dictionary<string, int> { ["Weapon:ShortBow"] = 0, ["Weapon:Greatsword"] = 3, ["Rune"] = 7 };
        Assert.Equal(new[] { 3, 2 }, Armeria.MasCerca(todas, 4, uso).Select(x => x.Pieza.Id));   // el arco no lo usa nadie: el mandoble
    }

    [Fact]
    public void El_texto_de_las_mas_cercanas_dice_cuantos_la_usarian()
    {
        var x = new Armeria.Cercania(new PiezaLegendaria(1, "Mandoble", "", "Weapon:Greatsword", 2), 0.3, 0, 0, new());
        Assert.Contains("la usarían 3 de tus personajes de nivel 80", AlfaWars.Interfaz.VentanaAlfa.TextoCercania(x, 3));
        Assert.Contains("no la usaría ninguno", AlfaWars.Interfaz.VentanaAlfa.TextoCercania(x, 0));
        Assert.DoesNotContain("usar", AlfaWars.Interfaz.VentanaAlfa.TextoCercania(x));
    }
}
