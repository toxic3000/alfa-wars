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
