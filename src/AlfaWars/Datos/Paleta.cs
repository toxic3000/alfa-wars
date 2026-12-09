namespace AlfaWars.Datos;

/// <summary>Una cosa que se puede hacer desde la paleta Ctrl+K: ir a una pestaña, una acción, un objetivo tuyo o una palabra del glosario.</summary>
/// <param name="Id">Lo que entiende la ventana para hacerlo («tab:Oro», «accion:copia», «objetivo:123», «glosario:karma», «buscar:texto»).</param>
/// <param name="Otras">Otras palabras con las que la gente lo busca (en inglés, sinónimos).</param>
public sealed record Comando(string Icono, string Texto, string Grupo, string Id, string Otras = "", string? Explicacion = null)
{
    public override string ToString() => $"{Texto}, {Grupo}";   // lo que lee el lector de pantalla
}

/// <summary>La paleta «¿Qué quieres hacer?» (Ctrl+K): para quien no sabe dónde está algo y para quien quiere llegar sin ratón.</summary>
public static class Paleta
{
    public static readonly Comando[] Fijos =
    {
        new("✦", "Ahora: para ti", "Ir a", "tab:Inicio", "home principal resumen plan de hoy inicio qué hago ahora"),
        new("☀", "Ahora: hoy (tareas diarias y semanales)", "Ir a", "tab:Hoy", "daily weekly diarias bóveda artesania jefes"),
        new("⏰", "Eventos y jefes del mundo", "Ir a", "tab:Eventos", "events world boss meta temporizador horario"),
        new("🛡", "Mi cuenta: inventario y cartera", "Ir a", "tab:Cuenta", "account bank banco inventario materiales cartera wallet"),
        new("⚔", "Personajes", "Ir a", "tab:Personajes", "characters equipo build"),
        new("🏆", "Logros y colecciones", "Ir a", "tab:Logros", "achievements collections puntos"),
        new("◉", "Oro: resumen", "Ir a", "tab:Oro", "gold dinero valor"),
        new("💰", "Oro: qué vender", "Ir a", "oro:Vender", "sell vender limpiar inventario"),
        new("⚒", "Oro: fabricar para ganar", "Ir a", "oro:Fabricar", "craft profit fabricar beneficio"),
        new("⇄", "Oro: revender en el Bazar", "Ir a", "oro:Reventa", "flip reventa flipping"),
        new("📋", "Oro: tus órdenes e historial", "Ir a", "oro:Bazar", "orders trading post tp ordenes historial"),
        new("👁", "Oro: precios que vigilas", "Ir a", "oro:Seguimiento", "watch alerta aviso precio"),
        new("💎", "Oro: gemas y monedas", "Ir a", "oro:Gemas", "gems cambio de gemas"),
        new("⏱", "Oro: sesión de farmeo (oro por hora)", "Ir a", "oro:Sesion", "farm session gold per hour tracker sesion farmeo"),
        new("📖", "Enciclopedia: buscar un objeto", "Ir a", "tab:Enciclopedia", "items objetos recetas wiki"),
        new("💡", "Metas: ideas (hacer oro, subir de nivel, legendarias)", "Ir a", "tab:Metas", "metas ideas hacer oro subir de nivel legendarias colecciones"),
        new("🎯", "Metas: mis metas", "Ir a", "tab:Objetivos", "goals ruta legendaria objetivos mis objetivos"),
        new("🧭", "Metas: rutas por los mapas", "Ir a", "tab:Guias", "guides map completion exploracion mapa vistas guias guías"),
        new("🎓", "Tus maestrías: lo que llevas y para qué te llegan los puntos", "Ir a", "cuenta:MAESTRÍAS", "mastery masteries maestria puntos de maestria entrenar montura planeo"),
        new("🏆", "Logros que dan puntos de maestría: los que tienes más cerca", "Ir a", "cuenta:MAESTRÍAS#logros", "mastery points achievements logros puntos de maestria conseguir donde"),
        new("⚜", "Tu armería legendaria: huecos que te faltan y la legendaria que tienes más cerca", "Ir a", "cuenta:ARMERÍA LEGENDARIA", "legendary armory legendarias armeria legendaria siguiente cual fabricar"),
        new("⚙", "Ajustes", "Ir a", "tab:Ajustes", "settings opciones configuracion"),

        new("⟳", "Actualizar tu cuenta ahora", "Hacer", "accion:actualizar", "refresh f5 recargar leer"),
        new("🔑", "Conectar o cambiar la clave de API", "Hacer", "accion:clave", "api key token permisos"),
        new("⬇", "Descargar o actualizar la enciclopedia", "Hacer", "accion:descargar", "download catalogo datos"),
        new("💾", "Hacer una copia de seguridad", "Hacer", "accion:copia", "backup guardar"),
        new("♻", "Restaurar una copia de seguridad", "Hacer", "accion:restaurar", "restore recuperar"),
        new("✨", "Ver las novedades de esta versión", "Hacer", "accion:novedades", "changelog cambios version"),
        new("📄", "Abrir el registro de errores", "Hacer", "accion:registro", "log errores"),
        new("🎓", "Volver a ver el asistente de bienvenida (y qué juegas)", "Hacer", "accion:asistente", "tutorial ayuda empezar novato asistente que juegas modo mcm jcj plegar"),
        // 0.9.15: lo de cómo funciona con el juego también se encuentra aquí
        new("⌨", "Atajos de teclado del juego (Ctrl+Alt+…)", "Ir a", "accion:atajos", "hotkeys teclas atajos ctrl alt"),
        new("▣", "Abrir el menú dentro del juego (Ctrl+Alt+O)", "Hacer", "accion:panel", "overlay panel ocultar mostrar"),
        new("🖥", "Iniciar Alfa Wars con Windows (sí / no)", "Hacer", "accion:windows", "startup arranque inicio automatico abrir solo"),
        new("⏻", "Salir de Alfa Wars", "Hacer", "accion:salir", "quit exit cerrar"),
    };

    /// <summary>Palabras del juego explicadas en una frase (escritas para Alfa Wars), para quien empieza.</summary>
    public static readonly Comando[] Glosario =
    {
        G("Clave de API", "api key", "Un código que creas en tu cuenta de ArenaNet para que Alfa Wars pueda LEER lo que tienes. No sirve para entrar en tu cuenta ni para cambiar nada."),
        G("Bazar (Trading Post)", "tp trading post lion", "El mercado entre jugadores. Puedes comprar al momento (al precio de venta) o dejar una orden más barata y esperar. Al vender, el Bazar se queda un 15 %."),
        G("Orden de compra", "buy order", "Ofreces un precio por algo y esperas a que alguien te lo venda. Sale más barato que comprar al momento, pero tarda."),
        G("Ligado a la cuenta / al usar", "account bound soulbound ligado", "Objetos que no se pueden vender en el Bazar: o nacen ligados o se ligan al equiparlos. Alfa Wars los marca «(ligado)» y nunca te dice que los vendas."),
        G("Forja Mística", "mystic forge", "Un altar del Arco del León donde se combinan 4 cosas para obtener otra. Ahí se hacen las armas legendarias y muchas recetas especiales."),
        G("Legendario", "legendary", "La rareza más alta. Se fabrica con muchos pasos (o, en algunos casos, se consigue jugando) y te deja cambiar sus estadísticas cuando quieras."),
        G("Ascendido", "ascended", "La rareza justo por debajo de legendario, con las mejores estadísticas. Muchos objetos ascendidos se fabrican con materiales que solo se pueden hacer una vez al día."),
        G("Artesanía diaria", "daily crafting time gated", "Materiales (como el trozo de mitrilio o el carrete de hilo de seda) que cada cuenta solo puede fabricar una vez al día. Hoy te dice cuáles te quedan."),
        G("Bóveda del Brujo", "wizard's vault astral acclaim", "Tareas diarias, semanales y especiales que dan aclamación astral, con la que se canjean premios en su tienda."),
        G("Aclamación astral", "astral acclaim", "La moneda de la Bóveda del Brujo. Se gana con sus tareas y se gasta en su tienda."),
        G("Karma", "karma", "Una moneda que se gana haciendo eventos y corazones. Se gasta en vendedores de karma, por ejemplo en materiales para legendarios."),
        G("Laureles", "laurels", "Una moneda antigua que ahora se consigue sobre todo en la Bóveda del Brujo. Sirve para comprar cosas como abalorios ascendidos."),
        G("Punto de ruta", "waypoint wp", "Un punto azul del mapa al que puedes viajar pagando unas monedas. Copia su código en el chat y haz clic para verlo en el mapa."),
        G("Vista", "vista", "Un punto alto del mapa con una pequeña escena. Cuenta para completar el mapa; muchas piden saltar un poco para llegar."),
        G("Corazón (tarea de renombre)", "heart renown", "Una zona con un PNJ que pide ayuda. Al llenar la barra te da karma y desbloquea su vendedor."),
        G("Desafío de héroe", "hero point", "Un punto que te da puntos de héroe para desbloquear especializaciones. Algunos son combates en grupo."),
        G("Maestría", "mastery", "Habilidades de cuenta (planear, monturas…) que se suben con experiencia y puntos de maestría."),
        G("Jefe del mundo", "world boss", "Un enemigo enorme que aparece a horas fijas y se derrota entre muchos jugadores. Su cofre se puede abrir una vez al día."),
        G("Meta-evento", "meta event", "Una cadena de eventos de todo un mapa con un final grande y cofres. Cada uno tiene su horario: míralo en Eventos."),
        G("Reinicio diario / semanal", "reset", "Las tareas diarias se reinician a las 00:00 UTC (las 01:00 en España en invierno). Las semanales, los lunes a las 07:30 UTC."),
        G("Ecto (pegote de ectoplasma)", "ectoplasm ecto", "Un material muy usado en recetas caras. Se saca sobre todo reciclando equipo exótico o raro."),
        G("Trébol místico", "mystic clover", "Ingrediente de casi todos los legendarios. Sale de la Forja Mística con una receta que a veces falla."),
        G("Don (gift)", "gift", "Un paso intermedio de un legendario que junta muchos materiales. Por ejemplo, el Don de la Maestría o el Don de la Fortuna."),
        G("Especialización de élite", "elite specialization", "Una variante de tu profesión con nuevas habilidades y arma. Se desbloquea con puntos de héroe."),
        G("Reciclar", "salvage", "Romper un objeto con un kit para sacar sus materiales. A veces vale más reciclar que vender."),
    };

    private static Comando G(string termino, string otras, string explicacion) =>
        new("📘", termino, "Qué es", "glosario:" + termino, otras, explicacion);

    /// <summary>
    /// Lo que coincide con lo que escribes, lo mejor primero. Coinciden todas las palabras (sin tildes ni mayúsculas) en el texto o en
    /// sus sinónimos. Sin texto: las pestañas y las acciones.
    /// </summary>
    public static List<Comando> Filtrar(IEnumerable<Comando> todos, string texto, int maximo = 12)
    {
        var palabras = Buscador.Normalizar(texto ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        // «qué es …»: solo el glosario (con «qué es» a secas, entero)
        bool glosario = palabras.Length >= 2 && palabras[0] == "que" && palabras[1] == "es";
        if (glosario) { palabras = palabras[2..]; todos = todos.Where(c => c.Explicacion is not null); maximo = Math.Max(maximo, 40); }
        if (palabras.Length == 0) return todos.Where(c => glosario || c.Explicacion is null).Take(maximo).ToList();
        var r = new List<(Comando c, int puntos)>();
        foreach (var c in todos)
            if (Puntos(c.Texto, c.Otras, palabras) is int puntos and >= 0) r.Add((c, puntos));
        return r.OrderByDescending(x => x.puntos).ThenBy(x => x.c.Grupo == "Qué es" ? 1 : 0).Select(x => x.c).Take(maximo).ToList();
    }

    /// <summary>
    /// Apunta lo que acabas de usar al principio de «Recientes» (sin repetir, como mucho 5). Las palabras del glosario y las búsquedas no
    /// se apuntan: son de una vez.
    /// </summary>
    public static List<Comando> Recordar(IEnumerable<Comando>? recientes, Comando usado, int maximo = 5)
    {
        var r = (recientes ?? Enumerable.Empty<Comando>()).Where(c => c.Id != usado.Id).ToList();
        // Las monedas tampoco: lo que tienes cambia y el reciente enseñaría una cantidad vieja
        if (usado.Explicacion is null && !usado.Id.StartsWith("buscar:", StringComparison.Ordinal) && !usado.Id.StartsWith("moneda:", StringComparison.Ordinal)
            && !usado.Id.EndsWith("#pista", StringComparison.Ordinal))   // 2.7: una pista con su avance («Planeo · 3/5») quedaría vieja
            r.Insert(0, usado with { Grupo = "Reciente" });
        return r.Take(maximo).ToList();
    }

    /// <summary>Las palabras de lo escrito (sin tildes ni mayúsculas). Vacío si es «qué es…» (eso es solo para el glosario).</summary>
    public static string[] Palabras(string texto)
    {
        var p = Buscador.Normalizar(texto ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return p.Length >= 2 && p[0] == "que" && p[1] == "es" ? Array.Empty<string>() : p;
    }

    /// <summary>
    /// Cuánto se parece un nombre a lo escrito: -1 si falta alguna palabra; más cuanto más al principio están.
    /// <paramref name="otras"/> son sinónimos (cuentan menos).
    /// </summary>
    public static int Puntos(string texto, string otras, IReadOnlyList<string> palabras)
    {
        var nombre = Buscador.Normalizar(texto);
        var resto = otras.Length == 0 ? "" : Buscador.Normalizar(otras);
        int puntos = 0;
        foreach (var p in palabras)
        {
            if (nombre.StartsWith(p, StringComparison.Ordinal)) puntos += 4;
            else if ((" " + nombre).Contains(" " + p, StringComparison.Ordinal)) puntos += 3;
            else if (nombre.Contains(p, StringComparison.Ordinal)) puntos += 2;
            else if (resto.Length > 0 && (" " + resto).Contains(" " + p, StringComparison.Ordinal)) puntos += 1;
            else return -1;
        }
        if (nombre == string.Join(' ', palabras)) puntos += 10;   // el nombre exacto, el primero
        return puntos;
    }

    /// <summary>Los <paramref name="cuantos"/> nombres que mejor encajan con lo escrito (sin repetir nombre), el mejor primero.</summary>
    public static List<T> Mejores<T>(IEnumerable<T> todos, Func<T, string> nombre, IReadOnlyList<string> palabras, int cuantos, Func<T, string>? otras = null)
    {
        if (palabras.Count == 0) return new();
        return todos.Select(x => (x, n: nombre(x), p: Puntos(nombre(x), otras?.Invoke(x) ?? "", palabras)))
            .Where(t => t.p >= 0 && t.n.Length > 0)
            .GroupBy(t => t.n, StringComparer.OrdinalIgnoreCase).Select(g => g.First())
            .OrderByDescending(t => t.p).ThenBy(t => t.n.Length).Take(cuantos).Select(t => t.x).ToList();
    }
}
