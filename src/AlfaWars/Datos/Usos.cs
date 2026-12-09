namespace AlfaWars.Datos;

/// <summary>
/// 3.5: qué pestañas y botones usas, contado solo en tu PC (en progreso.json). No sale de aquí: el informe de salud lo enseña, y
/// solo si tú copias el informe lo ve alguien más. Sirve para decidir con datos qué sobra y qué falta.
/// </summary>
public static class Usos
{
    private static DateTime _ultimoGuardado = DateTime.MinValue;

    public static void Contar(string que)
    {
        var a = Estado.Ajustes;
        if (string.IsNullOrWhiteSpace(que) || a.Usos.Count > 400 && !a.Usos.ContainsKey(que)) return;   // no crece sin fin
        a.Usos[que] = a.Usos.TryGetValue(que, out var n) ? n + 1 : 1;
        // No se guarda en cada clic: como mucho cada 30 s (y al cerrar, con el resto de ajustes)
        if (DateTime.UtcNow - _ultimoGuardado > TimeSpan.FromSeconds(30)) { _ultimoGuardado = DateTime.UtcNow; a.Guardar(); }
    }

    /// <summary>Lo que más usas y lo que nunca has usado (de una lista de cosas que se pueden usar).</summary>
    public static (List<(string que, int veces)> mas, List<string> nunca) Resumen(IReadOnlyDictionary<string, int> usos, IEnumerable<string> posibles, int cuantos = 5)
    {
        var mas = usos.OrderByDescending(u => u.Value).ThenBy(u => u.Key).Take(cuantos).Select(u => (u.Key, u.Value)).ToList();
        var nunca = posibles.Where(p => !usos.ContainsKey(p)).ToList();
        return (mas, nunca);
    }
}
