using AlfaWars.Eventos;
using AlfaWars.Exploracion;

namespace AlfaWars.Datos;

/// <summary>Una cosa que hacer ahora: un evento, una misión, una ruta con flechas o algo de la ventana de Alfa Wars (Accion).</summary>
public sealed record Idea(string Clave, string Icono, string Color, string Titulo, string Porque, int Minutos, double Valor)
{
    public Cita? Evento { get; init; }
    public Mision? Mision { get; init; }
    public (TipoRuta modo, MapaInfo mapa)? Ruta { get; init; }
    public string? Accion { get; init; }
    /// <summary>3.8: los minutos salen de lo que tardas tú (si no, son estimados).</summary>
    public bool Medido { get; init; }
    /// <summary>«unos 15 min · tu media» o «unos 15 min · estimado».</summary>
    public string Cuanto => $"unos {Minutos} min · " + (Medido ? "tu media" : "estimado");
    /// <summary>Se hace en el juego, siguiendo las flechas.</summary>
    public bool ConFlechas => Accion is null;
}

/// <summary>Una ruta posible: qué, en qué mapa, cuántos quedan y si ya estás allí.</summary>
public sealed record RutaPosible(TipoRuta Modo, MapaInfo Mapa, int Quedan, bool Aqui);

/// <summary>3.4: «¿Qué hago ahora?». Dices cuánto tiempo tienes y sale UNA sola cosa, la que más te conviene. Aquí solo se elige.</summary>
public static class QueHago
{
    public static readonly int[] Tiempos = { 15, 30, 60 };

    /// <summary>Las ideas que caben en ese tiempo, la mejor primero.</summary>
    public static List<Idea> Ideas(int minutos, DateTime ahora, IEnumerable<Cita> eventos, ICollection<string> favoritos, Mision? mision, string mapaMision,
        IEnumerable<RutaPosible> rutas, IEnumerable<Tarea> tareas, Func<TipoRuta, (string icono, string color)>? visual = null,
        IReadOnlyDictionary<string, int>? elegidas = null, IReadOnlyDictionary<string, int>? saltadas = null,
        Func<int, double>? viaje = null, IReadOnlyDictionary<string, Medida>? tiempos = null, IReadOnlyDictionary<string, DateTime>? noInteresa = null)
    {
        viaje ??= _ => 0;
        visual ??= _ => ("⛰", "#8BE04E");
        var r = new List<Idea>();
        foreach (var c in eventos)
        {
            int espera = Math.Max(0, (int)Math.Ceiling((c.O.InicioUtc - ahora).TotalMinutes));
            if (espera > 15) continue;   // más tarde no es «ahora»
            bool fav = favoritos.Contains(c.O.Clave), jefe = c.O.Grupo.Id is "core-wb" or "core-hwb";
            int tarda = c.O.Minutos;
            // 3.8: lo que se tarda en llegar cuenta: lo mejor es lo que empieza poco después de que llegues. Lo que ya empezó, solo si
            // estás al lado; lo que se acaba antes de que llegues, ni se propone
            double ida = viaje(c.Mapa);
            if (c.O.FinUtc <= ahora.AddMinutes(ida + 1)) continue;
            double margen = (c.O.InicioUtc - ahora).TotalMinutes - ida;
            bool tarde = margen < -1.5;
            double ajuste = tarde ? -(8 + 4 * Math.Min(5, -margen)) : -Math.Max(0, margen) / 2;
            int hasta = Math.Max(espera, (int)Math.Ceiling(ida));
            // En las metas largas no hace falta estar todo el rato; en un jefe, sí
            r.Add(new("evento:" + c.O.Clave, "⚔", "#E0B04B", c.Nombre, $"{(espera == 0 ? "Acaba de empezar" : $"Empieza en {espera} min")} · {c.NombreMapa}" + (tarde ? " · llegas empezado" : ida >= 2 ? $" · llegas en {ida:0} min" : "") + (fav ? " · ★ tu favorito" : ""),
                hasta + Math.Min(25, jefe ? Math.Min(10, tarda) : tarda), (fav ? 100 : jefe ? 74 : 64) + ajuste) { Evento = c });
        }
        var (minMision, misionMedida) = Datos.Tiempos.De(tiempos, "mision", 25);
        if (mision is not null)
            r.Add(new("mision:" + mision.Id, visual(TipoRuta.Mision).icono, visual(TipoRuta.Mision).color, mision.Nombre, "Lo siguiente de tu historia" + (mapaMision.Length > 0 ? " · " + mapaMision : ""), Math.Max(1, (int)Math.Ceiling(minMision)), 66) { Mision = mision, Medido = misionMedida });
        foreach (var x in rutas.Where(x => x.Quedan > 0))
        {
            var (icono, color) = visual(x.Modo);
            double cerca = x.Aqui ? 10 : 0, ida = x.Aqui ? 0 : viaje(x.Mapa.Id);
            var (cada, medido) = Datos.Tiempos.De(tiempos, "ruta:" + x.Modo, x.Modo == TipoRuta.Todo ? 2 : 5);
            if (x.Modo == TipoRuta.Todo)
                r.Add(new($"ruta:{x.Modo}:{x.Mapa.Id}", icono, color, "Explora " + x.Mapa.Nombre, x.Quedan == 1 ? "Te queda 1 punto" : $"Te quedan {x.Quedan} puntos",
                    Math.Min(minutos, (int)Math.Ceiling(Math.Max(5, ida + x.Quedan * cada))), 40 + cerca) { Ruta = (x.Modo, x.Mapa), Medido = medido });
            else
            {
                int n = Math.Clamp((int)((minutos - ida) / cada), 1, x.Quedan);
                var tipo = x.Modo == TipoRuta.Dominio ? "dominio" : "héroe";
                r.Add(new($"ruta:{x.Modo}:{x.Mapa.Id}", icono, color, n == 1 ? $"Consigue 1 punto de {tipo}" : $"Consigue {n} puntos de {tipo}", x.Mapa.Nombre + (x.Aqui ? " · aquí mismo" : ""),
                    Math.Max(1, (int)Math.Ceiling(ida + n * cada)), (x.Modo == TipoRuta.Heroe ? 52 : 50) + cerca) { Ruta = (x.Modo, x.Mapa), Medido = medido });
            }
        }
        // Del plan de hoy: lo que se hace o se mira en la ventana (los eventos ya están arriba, con flechas)
        foreach (var t in tareas.Where(t => t.Accion is not null && t.Ir is not (Destino.Eventos or Destino.Clave or Destino.Enciclopedia)))
            r.Add(new("plan:" + (t.Clave ?? t.Titulo), t.Icono, "#FFB86B", t.Titulo, t.Detalle.Split(" · ")[0], t.Minutos,   // una frase, no una lista
               
                t.Clave?.EndsWith("-premio") == true ? 110 : t.Prioridad switch { <= 2 => 70, 3 => 46, 4 => 52, 5 => 44, 6 => 38, _ => 30 }) { Accion = t.Accion });
        // Lo que no cabe, fuera; y de lo que cabe, mejor lo que aprovecha el rato
        // 3.5: y lo que sueles elegir sube; lo que sueles saltar, baja (solo un poco: un favorito o un premio siguen delante)
        return r.Where(i => i.Minutos <= minutos && !NoInteresa(i, noInteresa, ahora)).OrderByDescending(i => i.Valor + 8.0 * i.Minutos / minutos + Gusto(Tipo(i), elegidas, saltadas)).ToList();
    }

    /// <summary>3.5: de qué tipo es una idea, para aprender: «evento», «mision», «plan» o «ruta:Heroe»…</summary>
    public static string Tipo(Idea i)
    {
        var p = i.Clave.Split(':');
        return p[0] == "ruta" && p.Length > 1 ? "ruta:" + p[1] : p[0];
    }

    /// <summary>3.8: qué se deja de proponer con «No me interesa»: ese evento o esa tarea; en lo demás, el tipo entero.</summary>
    public static string ClaveNo(Idea i) => i.Evento is not null || i.Accion is not null ? i.Clave : Tipo(i);
    public const int DiasSinProponer = 30;
    public static bool NoInteresa(Idea i, IReadOnlyDictionary<string, DateTime>? no, DateTime ahora) =>
        no is not null && no.TryGetValue(ClaveNo(i), out var desde) && ahora - desde < TimeSpan.FromDays(DiasSinProponer);

    /// <summary>3.8: cada 30 días, lo que elegiste y saltaste antes pesa la mitad (tus gustos de hace meses ya no mandan). Devuelve la fecha nueva.</summary>
    public static DateTime Envejecer(DateTime desde, DateTime ahora, params Dictionary<string, int>[] cuentas)
    {
        if (desde == default || desde > ahora) return ahora;
        int veces = (int)((ahora - desde).TotalDays / 30);
        if (veces <= 0) return desde;
        foreach (var d in cuentas)
            foreach (var k in d.Keys.ToList())
                if ((d[k] >>= Math.Min(veces, 31)) == 0) d.Remove(k);
        return desde.AddDays(30 * veces);
    }

    /// <summary>3.5: cuánto sube o baja un tipo según lo que elegiste («Llévame») y lo que saltaste («Otra idea»). Entre −12 y +12.
    /// 3.8: «Otra idea» baja poco (a lo mejor solo estabas mirando); para lo que no quieres está «No me interesa».</summary>
    public static double Gusto(string tipo, IReadOnlyDictionary<string, int>? elegidas, IReadOnlyDictionary<string, int>? saltadas)
    {
        int e = elegidas?.GetValueOrDefault(tipo) ?? 0, s = saltadas?.GetValueOrDefault(tipo) ?? 0;
        return Math.Clamp(4 * Math.Log(1 + e) - 1.5 * Math.Log(1 + s), -12, 12);
    }

    /// <summary>
    /// 3.5: el plan de una sesión: hasta 3 cosas distintas con flechas que caben juntas en el rato (un jefe, tu historia, una ruta…).
    /// Lo que tiene hora va primero; al acabar una, las flechas pasan a la siguiente.
    /// </summary>
    public static List<Idea> Plan(List<Idea> ideas, int minutos)
    {
        var r = new List<Idea>(); int total = 0; var tipos = new HashSet<string>();
        foreach (var i in ideas.Where(i => i.ConFlechas))
        {
            if (total + i.Minutos > minutos || !tipos.Add(Tipo(i).Split(':')[0])) continue;
            r.Add(i); total += i.Minutos;
            if (r.Count == 3) break;
        }
        return r.OrderBy(i => i.Evento is null ? 1 : 0).ThenBy(i => i.Mision is null ? 1 : 0).ToList();
    }

    /// <summary>La que sigue a esa («Otra idea»); al acabarse, vuelve a la primera.</summary>
    public static Idea? Siguiente(List<Idea> ideas, string? clave) =>
        ideas.Count == 0 ? null : ideas[(ideas.FindIndex(i => i.Clave == clave) + 1) % ideas.Count];

    /// <summary>La misma de antes si sigue valiendo; si no, la mejor.</summary>
    public static Idea? Actual(List<Idea> ideas, string? clave) => ideas.FirstOrDefault(i => i.Clave == clave) ?? ideas.FirstOrDefault();
}
