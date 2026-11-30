namespace AlfaWars.Datos;

/// <summary>
/// Modo para quien empieza (0.9.1): una explicación corta encima de cada pestaña la primera vez que la abres, que se quita con
/// «Entendido». Quien ya juega mucho no la ve (la puede activar en Ajustes).
/// </summary>
public static class Ayuda
{
    /// <summary>Lo que hace cada pestaña y por dónde empezar, en dos frases. La clave es la etiqueta de la pestaña.</summary>
    public static readonly IReadOnlyDictionary<string, string> Pestanas = new Dictionary<string, string>
    {
        ["Inicio"] = "Aquí ves de un vistazo lo más útil para hoy y cómo va tu objetivo. Si no sabes por dónde seguir, pulsa «Ir» en la primera línea de «Tu plan de hoy».",
        ["Hoy"] = "Lo que se reinicia cada día y cada semana: Bóveda del Brujo, jefes, artesanía diaria y más. Lo que ya hiciste se marca solo si conectaste tu clave.",
        ["Eventos"] = "Los jefes del mundo y los meta-eventos con su hora. Pulsa ☆ en los que te gusten y el panel del juego te avisa antes de que empiecen. ⧉ copia el punto de ruta para pegarlo en el chat del juego.",
        ["Cuenta"] = "Todo lo que tienes y dónde está (banco, materiales, personajes), con su valor en el Bazar. Busca un objeto para saber quién lo lleva.",
        ["Personajes"] = "Tus personajes con su nivel, profesión y equipo. Elige uno a la izquierda para ver más.",
        ["Logros"] = "Tus logros y colecciones. Mira los que tienes casi terminados: suelen ser los más fáciles de rematar. «Seguir» los pone en el panel del juego.",
        ["Oro"] = "Cuánto vale lo que tienes y cómo ganar oro: qué vender, qué fabricar con beneficio, qué revender en el Bazar. Al vender, el Bazar se queda un 15 %: los precios de aquí ya lo descuentan.",
        ["Enciclopedia"] = "Todos los objetos del juego. Busca cualquier cosa y pulsa «Seguir como objetivo»: Alfa Wars arma la ruta entera, con lo que ya tienes descontado.",
        ["Objetivos"] = "La ruta de lo que quieres conseguir: qué comprar, qué fabricar y qué hacer, en orden, con el oro que falta. El panel del juego te enseña el siguiente paso.",
        ["Guias"] = "Guías para completar mapas: puntos de ruta, vistas, corazones y desafíos, en el orden más corto. Ábrela con el juego abierto y el panel te lleva de uno a otro.",
        ["Ajustes"] = "Tu clave, colores, el panel del juego, copias de seguridad y el informe por si algo falla. Desde aquí puedes volver a ver estas explicaciones.",
    };

    public const string Novato = "novato";
    public const string Veterano = "veterano";

    /// <summary>
    /// Si se enseñan las explicaciones. Lo que elijas en Ajustes manda; si no, según el asistente («Estoy empezando»).
    /// Quien ya usaba Alfa Wars antes de la 0.9.1 no las ve (no eligió nada en el asistente): no le cambia nada.
    /// </summary>
    public static bool Mostrar(string? experiencia, bool? explicaciones) => explicaciones ?? experiencia == Novato;

    /// <summary>La explicación de una pestaña, o null si no toca (desactivadas, ya entendida o pestaña sin texto).</summary>
    public static string? De(string pestana, string? experiencia, bool? explicaciones, ICollection<string> vistas) =>
        Mostrar(experiencia, explicaciones) && !vistas.Contains(pestana) ? Pestanas.GetValueOrDefault(pestana) : null;
}
