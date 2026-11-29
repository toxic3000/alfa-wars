using System.Text.Json;
using AlfaWars.Api;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.5.0: lo que puedes desbloquear ya con objetos que tienes.</summary>
public class PruebasColeccion
{
    private static Dictionary<int, JsonElement> Detalles() => JsonDocument.Parse("""
    {
      "1": { "id": 1, "name": "Mandoble de cascada", "type": "Weapon", "default_skin": 500 },
      "2": { "id": 2, "name": "Espada vieja", "type": "Weapon", "default_skin": 501 },
      "3": { "id": 3, "name": "Mini Quaggan", "details": { "minipet_id": 70 } },
      "4": { "id": 4, "name": "Tinte celeste", "details": { "color_id": 9 } },
      "5": { "id": 5, "name": "Receta: Don de sangre", "details": { "unlock_type": "CraftingRecipe", "recipe_id": 800 } },
      "6": { "id": 6, "name": "Pegote de ectoplasma" }
    }
    """).RootElement.EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => p.Value.Clone());

    private static DatosCuenta Cuenta(HashSet<int>? recetas) => new()
    {
        Objetos = Enumerable.Range(1, 6).ToDictionary(i => i, _ => 1),
        Ubicaciones = Enumerable.Range(1, 6).ToDictionary(i => i, _ => new List<(string, int)> { ("Banco", 1) }),
        RecetasConocidas = recetas,
    };

    [Fact]
    public void Encuentra_lo_que_desbloquea_algo_nuevo()
    {
        // El aspecto 501 ya lo tienes; el 500 no
        var r = Desbloqueos.QueDesbloquear(Cuenta(new()), Detalles(), new() { 501, 1 }, new() { 1 }, new() { 1 });
        Assert.Equal(new[] { 1, 3, 4, 5 }.OrderBy(x => x), r.Select(x => x.Objeto).OrderBy(x => x));
        Assert.All(r, x => Assert.Equal("Banco", x.Donde));
        Assert.Contains(r, x => x.Objeto == 1 && x.Que.Contains("aspecto"));
        Assert.Contains(r, x => x.Objeto == 5 && x.Que.Contains("receta"));
    }

    [Fact]
    public void Lo_ya_desbloqueado_no_sale()
    {
        var r = Desbloqueos.QueDesbloquear(Cuenta(new() { 800 }), Detalles(), new() { 500, 501 }, new() { 70 }, new() { 9 });
        Assert.Empty(r);
    }

    [Fact]
    public void Sin_datos_de_desbloqueos_no_se_supone_nada()
    {
        // Sin permiso «unlocks»: listas vacías y recetas desconocidas → no se dice que falte nada
        var r = Desbloqueos.QueDesbloquear(Cuenta(null), Detalles(), new(), new(), new());
        Assert.Empty(r);
    }

    [Fact]
    public void Una_categoria_completa_es_el_cien_por_cien()
    {
        Assert.Equal(1.0, new CategoriaDesbloqueo("Monturas", 9, 9).Parte);
        Assert.Equal(0.0, new CategoriaDesbloqueo("Armería legendaria", 0, 0).Parte);
        Assert.Equal(15, Desbloqueos.Categorias.Length);
    }

    [Fact]
    public void Lo_puesto_y_las_bolsas_no_se_sugieren()
    {
        var det = JsonDocument.Parse("""
        { "7": { "id": 7, "name": "Saco de cuero", "type": "Bag", "default_skin": 600 },
          "8": { "id": 8, "name": "Arma puesta", "type": "Weapon", "default_skin": 601 } }
        """).RootElement.EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => p.Value.Clone());
        var c = new DatosCuenta
        {
            Objetos = new() { [7] = 1, [8] = 1 },
            Ubicaciones = new() { [7] = new() { ("Banco", 1) }, [8] = new() { ("Tosiic" + DatosCuenta.Puesto, 1) } },
        };
        Assert.Empty(Desbloqueos.QueDesbloquear(c, det, new() { 1 }, new() { 1 }, new() { 1 }));
    }
}

/// <summary>Pruebas de la 0.5.1: lo que te falta y se compra barato.</summary>
public class PruebasBaratos
{
    [Fact]
    public void Elige_el_objeto_mas_barato_de_lo_que_te_falta()
    {
        // Aspecto 10: dos objetos (300 y 120); aspecto 11: ya lo tienes; aspecto 12: sin precio; aspecto 13: 50
        var tabla = new Dictionary<int, int[]> { [10] = new[] { 1, 2 }, [11] = new[] { 3 }, [12] = new[] { 4 }, [13] = new[] { 5 } };
        var precios = new Dictionary<int, int> { [1] = 300, [2] = 120, [3] = 10, [5] = 50 };
        var r = Desbloqueos.MasBaratos("aspectos", tabla, new HashSet<int> { 11 }, precios);
        Assert.Equal(new[] { 13, 10 }, r.Select(b => b.Desbloqueo));
        Assert.Equal(2, r[1].Objeto);
        Assert.Equal(120, r[1].Precio);
    }

    [Fact]
    public void Lee_la_tabla_de_desbloqueos()
    {
        var f = System.IO.Path.GetTempFileName();
        try
        {
            System.IO.File.WriteAllText(f, """{ "aspectos": { "10": [1, 2] }, "minis": { "5": [9] }, "tintes": {} }""");
            var t = Desbloqueos.Comerciables(f);
            Assert.Equal(new[] { 1, 2 }, t["aspectos"][10]);
            Assert.Equal(new[] { 9 }, t["minis"][5]);
            Assert.Empty(t["tintes"]);
        }
        finally { System.IO.File.Delete(f); }
    }
}
