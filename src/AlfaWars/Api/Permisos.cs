namespace AlfaWars.Api;

/// <summary>Los permisos de la API key que usa Alfa Wars y para qué sirve cada uno (lo que no funciona sin él).</summary>
public static class Permisos
{
    public static readonly (string permiso, string para)[] Todos =
    {
        ("account", "tu cuenta (obligatorio)"),
        ("progression", "logros, colecciones, Bóveda del Brujo, jefes, mazmorras, cofres y maestrías"),
        ("inventories", "banco, materiales y bolsas: lo que ya tienes en las rutas y «¿dónde lo tengo?»"),
        ("characters", "tus personajes y sus disciplinas de artesanía"),
        ("builds", "equipo, builds y plantillas en la pestaña Personajes"),
        ("wallet", "tu cartera: oro, karma, laurel, aclamación astral… (y si te alcanzan las monedas)"),
        ("unlocks", "tu colección, las recetas que conoces y la armería legendaria"),
        ("tradingpost", "tus órdenes, historial y entrega del Bazar"),
    };

    /// <summary>Los que le faltan a una clave, con para qué sirven.</summary>
    public static List<(string permiso, string para)> Faltan(IEnumerable<string> tiene)
    {
        var t = tiene.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Todos.Where(p => !t.Contains(p.permiso)).ToList();
    }

    /// <summary>«account, progression, …»: todos, para las instrucciones.</summary>
    public static string Lista => string.Join(", ", Todos.Select(p => p.permiso));
}
