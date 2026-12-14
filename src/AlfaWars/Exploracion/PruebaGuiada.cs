using AlfaWars.Guias;
using AlfaWars.Juego;

namespace AlfaWars.Exploracion;

/// <summary>Lo que se mira para dar un paso por bueno solo.</summary>
public sealed record Comprobar(EstadoJugador J, PasoGuia? Paso, bool MenuAbierto, bool Teclado);

/// <summary>Un paso de la prueba: qué hacer y qué tiene que pasar. Con Auto, se marca solo al cumplirse.</summary>
public sealed record PasoPrueba(string Id, string Haz, string Debe, Func<Comprobar, Comprobar?, bool>? Auto = null);

/// <summary>
/// 3.8: la lista de lo que solo se puede probar jugando, de una en una dentro del juego, con «Bien» y «Mal». Antes era un papel
/// (docs/PRUEBA-JUEGO-3.5.md) que había que ir marcando fuera.
/// </summary>
public static class PruebaGuiada
{
    public static readonly PasoPrueba[] Pasos =
    {
        new("teclado", "Anda un poco con W, A, S y D sin hacer clic en ningún sitio", "El personaje se mueve: Alfa Wars no te quita el teclado", (a, i) => i is not null && a.Teclado && Lejos(a.J, i.J) > 15),
        new("menu", "Haz clic en el lobo, junto a los iconos de arriba", "Se abre el menú «¿Qué quieres hacer?»", (a, _) => a.MenuAbierto),
        new("ruta", "En el menú del lobo, elige «Explorar el mapa»", "Sale el cuadro con la flecha y los metros", (a, _) => a.Paso?.Estado == EstadoGuia.Ir),
        new("flecha", "Sigue la flecha unos 50 metros", "Los metros bajan", (a, i) => i?.Paso is { Estado: EstadoGuia.Ir } p0 && a.Paso is { Estado: EstadoGuia.Ir } p && p.Donde == p0.Donde && p0.Metros - p.Metros > 40),
        new("gira", "Gira la cámara una vuelta entera sin andar", "La flecha gira y sigue apuntando al mismo sitio"),
        new("suelo", "Mira al suelo, hacia donde apunta la flecha", "El camino de luces va por el suelo hasta el punto"),
        new("mapa", "Abre el mapa grande (M)", "La ruta cae encima de los puntos del mapa y el cuadro se quita"),
        new("minimapa", "Cierra el mapa y mira el minimapa", "La ruta también se ve ahí y cuadra"),
        new("hecho", "Llega al punto al que apunta la flecha", "Se marca solo y la flecha pasa al siguiente"),
        new("altura", "Ve a un punto que esté en una cueva o en alto", "El cuadro avisa de que puede estar en otro piso o, si ya lo hiciste, de cuántos metros más arriba está"),
        new("ahora", "Lobo → «¿Qué hago ahora?» → 30 minutos", "Propone algo a lo que sí llegas, y a un mapa que tienes"),
        new("evento", "Lobo → «Ir a un evento» y ve hasta él", "La flecha te deja en el sitio o te dice que solo conoce su punto de ruta"),
        new("codigo", "Con el destino en otro mapa, pulsa «✈ Viaja a…», pégalo y pulsa Enter", "Al enviarlo sale el enlace y, al pulsarlo, se abre el mapa en ese punto de ruta"),
        // 4.0: lo de la 3.9 y la 4.0, que no se había visto en el juego
        new("plan", "Lobo → «¿Qué hago ahora?» → 1 hora → «Plan de 1 hora»", "Al acabar el trozo de la primera cosa, la flecha pasa sola a la siguiente"),
        new("escala", "En el juego, cambia el tamaño de la interfaz a «Más grande» (Opciones → Gráficos)", "El cuadro de la flecha y el menú del lobo crecen, como el panel"),
        new("mirutas", "Graba una vuelta corta, guárdala como ruta tuya (Ajustes → Salud → Repetir) y síguela: lobo → Más → Tus rutas", "Las paradas se marcan solas al pasar y, si atajas, no te manda atrás"),
        new("vuelta", "Con un farmeo en marcha, lobo → Más → «Vuelta hecha»", "Sale «Vuelta apuntada» y la flecha te lleva otra vez al principio"),
        new("mision", "Lobo → Misión: elige una con varios sitios", "La flecha va de un sitio al siguiente y cada uno se marca al llegar"),
        // 4.1
        new("atajo", "Sigue una ruta tuya en grifo o skyscale y atájate un tramo largo", "Las paradas que te saltaste se dan por pasadas: no te manda atrás"),
        new("verruta", "Ajustes → Salud → Tus rutas → «Ver y anotar…»", "Sale el dibujo del mapa con las paradas numeradas"),
        new("nota", "Escribe una nota en una parada de una ruta tuya y síguela", "De camino a esa parada, el cuadro del juego enseña tu nota"),
    };

    private static double Lejos(EstadoJugador a, EstadoJugador b) => a.MapaId != b.MapaId ? 0 : Math.Sqrt(Math.Pow(a.ContX - b.ContX, 2) + Math.Pow(a.ContY - b.ContY, 2)) * EstadoJugador.MetrosPorUnidad;

    /// <summary>El siguiente sin responder en esta versión (los de otra versión se vuelven a probar).</summary>
    public static PasoPrueba? Siguiente(Progreso a, string version, ICollection<string>? luego = null) =>
        Pasos.FirstOrDefault(p => Resultado(a, p, version) is null && luego?.Contains(p.Id) != true);

    public static bool? Resultado(Progreso a, PasoPrueba p, string version) => a.PruebaJuego.GetValueOrDefault(p.Id)?.Split('|') is { Length: >= 2 } x && x[1] == version ? x[0] == "bien" : null;

    public static void Responder(Progreso a, PasoPrueba p, bool bien, string version, bool solo = false) { a.PruebaJuego[p.Id] = $"{(bien ? "bien" : "mal")}|{version}{(solo ? "|solo" : "")}"; a.Guardar(); }

    /// <summary>
    /// 4.1: el resultado para pegarlo en el chat: la versión, la cuenta y cada paso con lo que respondiste (y si se marcó solo).
    /// Nada tuyo: ni nombre, ni cuenta, ni dónde estabas.
    /// </summary>
    public static string Informe(Progreso a, string version)
    {
        var (bien, mal, faltan) = Cuenta(a, version);
        var l = new List<string> { $"Prueba de Alfa Wars {version}: {bien} bien, {mal.Count} mal, {faltan} sin probar" };
        for (int i = 0; i < Pasos.Length; i++)
        {
            var p = Pasos[i];
            var r = Resultado(a, p, version);
            bool solo = r is not null && a.PruebaJuego.GetValueOrDefault(p.Id)?.EndsWith("|solo", StringComparison.Ordinal) == true;
            l.Add($"{i + 1,2}. " + (r switch { true => "[bien]", false => "[MAL] ", _ => "[ ]   " }) + (solo ? " (solo)" : "") + $" {p.Id}: {p.Haz} → {p.Debe}");
        }
        return string.Join("\n", l);
    }
    /// <summary>«9 bien, 1 mal, 3 sin probar», y lo que salió mal.</summary>
    public static (int bien, List<PasoPrueba> mal, int faltan) Cuenta(Progreso a, string version)
    {
        var r = Pasos.Select(p => (p, v: Resultado(a, p, version))).ToList();
        return (r.Count(x => x.v == true), r.Where(x => x.v == false).Select(x => x.p).ToList(), r.Count(x => x.v is null));
    }
}
