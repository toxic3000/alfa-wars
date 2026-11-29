using System.Text.Json;
using AlfaWars.Personajes;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.4.2: atributos como en el panel de héroe (base, equipo y runas) y lo que se calcula con ellos.</summary>
public class PruebasAtributos
{
    [Theory]
    [InlineData("+25 de potencia", "Power", 25)]
    [InlineData("+35 de ferocidad", "Ferocity", 35)]
    [InlineData("+50 de poder de curación", "HealingPower", 50)]
    [InlineData("+125 de curación", "HealingPower", 125)]
    [InlineData("+65 de daño de condición", "ConditionDamage", 65)]
    [InlineData("+5 % de duración de bendición", Fichas.PorcentajeVentajas, 5)]
    [InlineData("+3 % de duración de condición", Fichas.PorcentajeCondiciones, 3)]
    public void Lee_las_bonificaciones_de_las_runas(string texto, string atributo, int n) =>
        Assert.Equal(new[] { (atributo, n) }, Fichas.LeerBonificacion(texto));

    [Fact]
    public void Todas_las_estadisticas_son_los_nueve_atributos()
    {
        var r = Fichas.LeerBonificacion("+8 a todas las estadísticas")!;
        Assert.Equal(9, r.Count);
        Assert.All(r, x => Assert.Equal(8, x.n));
        Assert.Contains(r, x => x.atributo == "Expertise");
    }

    [Theory]
    [InlineData("+10 % de duración de furia")]
    [InlineData("+25 % de velocidad de movimiento")]
    [InlineData("Te curas al esquivar.")]
    public void Lo_que_no_es_un_atributo_no_se_suma(string texto) => Assert.Null(Fichas.LeerBonificacion(texto));

    // Un personaje de nivel 80 con 2 runas iguales (dan sus 2 primeras bonificaciones) en una armadura de 100 de defensa por pieza
    private static (Ficha, Dictionary<int, JsonElement>) Personaje(int nivel = 80)
    {
        const string json = """
        {
          "1": { "id": 1, "name": "Abrigo", "details": { "defense": 100, "infix_upgrade": { "attributes": [ { "attribute": "Power", "modifier": 100 }, { "attribute": "Precision", "modifier": 42 } ] } } },
          "2": { "id": 2, "name": "Botas", "details": { "defense": 100, "infix_upgrade": { "attributes": [ { "attribute": "CritDamage", "modifier": 150 } ] } } },
          "9": { "id": 9, "name": "Runa", "details": { "type": "Rune", "bonuses": [ "+25 de potencia", "+5 % de duración de condición", "+50 de potencia" ] } }
        }
        """;
        var obj = JsonDocument.Parse(json).RootElement.EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => p.Value.Clone());
        var equipo = new List<Pieza>
        {
            new("Coat", 1, new[] { 9 }, Array.Empty<int>(), null, null, "Equipped", Array.Empty<int>()),
            new("Boots", 2, new[] { 9 }, Array.Empty<int>(), null, null, "Equipped", Array.Empty<int>()),
        };
        var f = new Ficha("Prueba", "Warrior", "Human", "Male", nivel, 0, 0, DateTime.Now, null, null, new(), 0, 0, equipo, 1, new(), new());
        return (f, obj);
    }

    [Fact]
    public void Los_totales_suman_base_equipo_y_runas()
    {
        var (f, obj) = Personaje();
        var t = Fichas.AtributosTotales(f, obj);
        Assert.Equal(1000 + 100 + 25, t["Power"]);
        Assert.Equal(1000 + 42, t["Precision"]);
        Assert.Equal(150, t["Ferocity"]);
        Assert.Equal(1000, t["Vitality"]);
        Assert.False(t.ContainsKey(Fichas.PorcentajeCondiciones));
    }

    [Fact]
    public void Por_debajo_de_80_no_se_suma_la_base()
    {
        var (f, obj) = Personaje(nivel: 50);
        Assert.Equal(125, Fichas.AtributosTotales(f, obj)["Power"]);
    }

    [Fact]
    public void Calcula_critico_salud_y_armadura_como_el_juego()
    {
        var (f, obj) = Personaje();
        var d = Fichas.Calcular(f, Fichas.AtributosTotales(f, obj), obj);
        Assert.Equal(5 + 42 / 21.0, d.Critico, 3);
        Assert.Equal(150 + 150 / 15.0, d.DanoCritico, 3);
        Assert.Equal(9212 + 1000 * 10, d.Salud);          // guerrero: salud alta
        Assert.Equal(200 + 1000, d.Armadura);
        Assert.Equal(5, d.DuracionCondiciones, 3);        // la runa
    }

    [Theory]
    [InlineData("Warrior", 9212)]
    [InlineData("Mesmer", 5922)]
    [InlineData("Guardian", 1645)]
    public void Salud_de_base_por_profesion(string profesion, int salud) => Assert.Equal(salud, Fichas.SaludBase(profesion));
}
