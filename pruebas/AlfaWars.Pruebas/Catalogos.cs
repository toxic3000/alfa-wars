using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Un catálogo pequeño, hecho a mano, para probar el generador sin internet ni la cuenta real.</summary>
internal static class Catalogos
{
    // Ids altos para no chocar con los datos reales que se cargan (forja.json, vendedores guardados)
    public const int Lingote = 9_000_001, Mineral = 9_000_002, Espada = 9_000_003, Mango = 9_000_004, Don = 9_000_005,
        Legendaria = 9_000_006, Precursor = 9_000_007, Gema = 9_000_008, Ficha = 9_000_009, Bucle = 9_000_010, Premio = 9_000_011;

    public static Catalogo Nuevo()
    {
        var c = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos = new()
            {
                new(Lingote, "Lingote", "CraftingMaterial", "Basic", 0, "", false),
                new(Mineral, "Mineral", "CraftingMaterial", "Basic", 0, "", false),
                new(Espada, "Espada", "Weapon", "Exotic", 80, "", false),
                new(Mango, "Mango", "CraftingMaterial", "Fine", 0, "", false),
                new(Don, "Don ligado", "Trophy", "Legendary", 0, "", true),
                new(Legendaria, "Legendaria", "Weapon", "Legendary", 80, "", false),
                new(Precursor, "Precursor", "Weapon", "Exotic", 80, "", false),
                new(Gema, "Gema rara", "CraftingMaterial", "Rare", 0, "", false),
                new(Ficha, "Ficha ligada", "Trophy", "Rare", 0, "", true),
                new(Bucle, "Bucle", "CraftingMaterial", "Basic", 0, "", false),
                new(Premio, "Premio", "Trophy", "Exotic", 0, "", true),
            },
            Recetas = new()
            {
                // 2 minerales → 1 lingote
                new(1, Lingote, 1, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(Mineral, 2) }),
                // 3 lingotes + 1 mango → espada (nivel 400)
                new(2, Espada, 1, new[] { "Weaponsmith" }, 400, new[] { new Ingrediente(Lingote, 3), new Ingrediente(Mango, 1) }),
                // mango: receta que da 5 por vez
                new(3, Mango, 5, new[] { "Huntsman" }, 0, new[] { new Ingrediente(Lingote, 1) }),
                // legendaria: precursor + don ligado (sin precio). Receta normal: las de Forja se recargan desde sus archivos al indexar.
                new(4, Legendaria, 1, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(Precursor, 1), new Ingrediente(Don, 1) }),
                // ciclo: el bucle se hace con lingote y el lingote… no; el bucle se hace consigo mismo vía otra receta
                new(5, Bucle, 1, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(Bucle, 1) }),
            },
            Logros = new()
            {
                new(1, "Colección de prueba", "Junta las piezas", new[] { Premio }, new[] { new Pedido(Gema, "Consigue una gema"), new Pedido(0, "Habla con alguien") }, 2,
                    Tipo: "ItemSet", Niveles: new[] { 1000 }, PuntosNivel: new[] { 10 }),
            },
        };
        c.Indexar();
        c.Vendedores[Ficha] = new() { new Venta("Vendedor de fichas", new[] { new Precio(2, null, 50) }) };
        c.Vendedores[Gema] = new() { new Venta("Joyero", new[] { new Precio(1, null, 900) }) };
        return c;
    }

    public static DatosCuenta Cuenta(Dictionary<int, int>? objetos = null, int nivelArmero = 500) => new()
    {
        Cuenta = "Prueba.1234",
        Objetos = objetos ?? new(),
        Personajes = new() { new Personaje("Herrera", "Warrior", "Norn", 80, 10, new() { new Disciplina("Weaponsmith", nivelArmero, true) }) },
        Cartera = new() { (1, 1_000_000), (2, 10_000) },
    };
}
