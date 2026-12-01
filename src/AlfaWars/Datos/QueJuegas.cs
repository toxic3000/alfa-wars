namespace AlfaWars.Datos;

/// <summary>
/// 2.0: «¿Qué juegas?» (asistente). Según lo que marques, las tarjetas de lo que no juegas salen plegadas (en Hoy y en Cuenta); se
/// pueden desplegar con un clic. Lo que marques despliega las suyas. Las tarjetas se reconocen por su título (sin las cifras).
/// </summary>
public static class QueJuegas
{
    public sealed record Modo(string Clave, string Texto, string[] Tarjetas);

    public static readonly Modo[] Modos =
    {
        new("abierto", "Mundo abierto: jefes del mundo, metaeventos, cofres y exploración", new[] { "JEFES DEL MUNDO", "COFRES DE MAPA" }),
        new("mcm", "Mundo contra Mundo (McM)", new[] { "MUNDO CONTRA MUNDO" }),
        new("jcj", "Jugador contra Jugador (JcJ)", new[] { "JcJ" }),
        new("grupo", "Incursiones, fractales y mazmorras", new[] { "INCURSIONES", "FRACTALES DE HOY", "MAZMORRAS" }),
    };

    /// <summary>Lo que juegas según las tarjetas que tienes plegadas (para quien aún no contestó: viene de una versión anterior).</summary>
    public static List<string> Deducir(IReadOnlySet<string> plegadas) =>
        Modos.Where(m => !m.Tarjetas.All(plegadas.Contains)).Select(m => m.Clave).ToList();

    /// <summary>
    /// Pliega las tarjetas de lo que dejaste de jugar y despliega las de lo que empezaste a jugar. Solo los modos que cambiaron: lo
    /// que plegaste o desplegaste tú a mano en los demás se queda como está.
    /// </summary>
    public static void Aplicar(HashSet<string> plegadas, IReadOnlyCollection<string> antes, IReadOnlyCollection<string> juegas)
    {
        foreach (var m in Modos.Where(m => antes.Contains(m.Clave) != juegas.Contains(m.Clave)))
            foreach (var t in m.Tarjetas)
                if (juegas.Contains(m.Clave)) plegadas.Remove(t); else plegadas.Add(t);
    }
}
