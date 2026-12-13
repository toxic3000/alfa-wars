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

    // 3.9: lo que se hace por partes (los puntos de una ruta, las vueltas de un farmeo): cuántas se proponen, cuántas quedan, lo que
    // se tarda en llegar y en cada una, y cómo se dice con otro número. Así un plan puede recortarlo al rato que sobra.
    public int Partes { get; init; }
    public int Quedan { get; init; }
    public double Ida { get; init; }
    public double Cada { get; init; }
    public Func<int, (string titulo, string porque)>? Decir { get; init; }
    public bool PorPartes => Partes > 0 && Cada > 0 && Decir is not null;
    /// <summary>3.9: farmear un material de tu meta.</summary>
    public (int objeto, Objetivos.Farmeo.Opcion opcion, int faltan)? Farmeo { get; init; }
}

/// <summary>Una ruta posible: qué, en qué mapa, cuántos quedan y si ya estás allí.</summary>
public sealed record RutaPosible(TipoRuta Modo, MapaInfo Mapa, int Quedan, bool Aqui);

/// <summary>3.9: un metaevento que da algo que le falta a tu meta.</summary>
public sealed record ParaMeta(string Meta, string Objeto, int Faltan);

/// <summary>3.9: un material de tu meta que se puede farmear (EnMarcha: es el farmeo que ya sigues).</summary>
public sealed record FarmeoPosible(int Objeto, string Nombre, Objetivos.Farmeo.Opcion Opcion, int Faltan, string Meta, bool EnMarcha);

/// <summary>3.4: «¿Qué hago ahora?». Dices cuánto tiempo tienes y sale UNA sola cosa, la que más te conviene. Aquí solo se elige.</summary>
public static class QueHago
{
    public static readonly int[] Tiempos = { 15, 30, 60 };
    /// <summary>3.9: en un plan, lo que va por partes ocupa al menos esto y luego se estira con lo que sobre.</summary>
    public const int MinimoPartes = 10;

    /// <summary>Las ideas que caben en ese tiempo, la mejor primero.</summary>
    /// <param name="metaEventos">3.9: los eventos (clave «grupo:fase») que dan algo que le falta a tu meta.</param>
    /// <param name="farmeos">3.9: los materiales de tu meta que se pueden farmear.</param>
    /// <param name="juegas">3.9: lo que marcaste en «¿Qué juegas?» (null: aún no contestaste, todo vale).</param>
    /// <param name="viajeEvento">3.9: minutos hasta el sitio de un evento, contando lo que se anda.</param>
    public static List<Idea> Ideas(int minutos, DateTime ahora, IEnumerable<Cita> eventos, ICollection<string> favoritos, Mision? mision, string mapaMision,
        IEnumerable<RutaPosible> rutas, IEnumerable<Tarea> tareas, Func<TipoRuta, (string icono, string color)>? visual = null,
        IReadOnlyDictionary<string, int>? elegidas = null, IReadOnlyDictionary<string, int>? saltadas = null,
        Func<int, double>? viaje = null, IReadOnlyDictionary<string, Medida>? tiempos = null, IReadOnlyDictionary<string, DateTime>? noInteresa = null,
        IReadOnlyDictionary<string, ParaMeta>? metaEventos = null, IEnumerable<FarmeoPosible>? farmeos = null, IReadOnlyCollection<string>? juegas = null,
        Func<Cita, double>? viajeEvento = null)
    {
        viaje ??= _ => 0;
        visual ??= _ => ("⛰", "#8BE04E");
        bool abierto = juegas is null || juegas.Contains("abierto");
        var r = new List<Idea>();
        foreach (var c in eventos)
        {
            int espera = Math.Max(0, (int)Math.Ceiling((c.O.InicioUtc - ahora).TotalMinutes));
            if (espera > 15) continue;   // más tarde no es «ahora»
            bool fav = favoritos.Contains(c.O.Clave), jefe = c.O.Grupo.Id is "core-wb" or "core-hwb";
            ParaMeta? meta = metaEventos?.GetValueOrDefault(c.O.Clave);
            // 3.9: si no juegas mundo abierto, solo tus favoritos y lo que pide tu meta
            if (!abierto && !fav && meta is null) continue;
            int tarda = c.O.Minutos;
            // 3.8: lo que se tarda en llegar cuenta: lo mejor es lo que empieza poco después de que llegues. Lo que ya empezó, solo si
            // estás al lado; lo que se acaba antes de que llegues, ni se propone. 3.9: con lo que se anda desde el punto de ruta
            double ida = viajeEvento?.Invoke(c) ?? viaje(c.Mapa);
            if (c.O.FinUtc <= ahora.AddMinutes(ida + 1)) continue;
            double margen = (c.O.InicioUtc - ahora).TotalMinutes - ida;
            bool tarde = margen < -1.5;
            double ajuste = tarde ? -(8 + 4 * Math.Min(5, -margen)) : -Math.Max(0, margen) / 2;
            int hasta = Math.Max(espera, (int)Math.Ceiling(ida));
            // En las metas largas no hace falta estar todo el rato; en un jefe, sí
            r.Add(new("evento:" + c.O.Clave, "⚔", "#E0B04B", c.Nombre, $"{(espera == 0 ? "Acaba de empezar" : $"Empieza en {espera} min")} · {c.NombreMapa}" + (tarde ? " · llegas empezado" : ida >= 2 ? $" · llegas en {ida:0} min" : "") + (fav ? " · ★ tu favorito" : "")
                    + (meta is null ? "" : $" · 🎯 para «{meta.Meta}» te faltan {meta.Faltan:N0} × {meta.Objeto}"),
                hasta + Math.Min(25, jefe ? Math.Min(10, tarda) : tarda), (fav ? 100 : jefe ? 74 : 64) + (meta is null ? 0 : 30) + ajuste) { Evento = c });
        }
        var (minMision, misionMedida) = Datos.Tiempos.De(tiempos, "mision", 25);
        if (mision is not null)
            r.Add(new("mision:" + mision.Id, visual(TipoRuta.Mision).icono, visual(TipoRuta.Mision).color, mision.Nombre, "Lo siguiente de tu historia" + (mapaMision.Length > 0 ? " · " + mapaMision : ""), Math.Max(1, (int)Math.Ceiling(minMision)), 66) { Mision = mision, Medido = misionMedida });
        foreach (var x in rutas.Where(x => x.Quedan > 0 && abierto))   // 3.9: explorar es mundo abierto
        {
            var (icono, color) = visual(x.Modo);
            double cerca = x.Aqui ? 10 : 0, ida = x.Aqui ? 0 : viaje(x.Mapa.Id);
            var (cada, medido) = Datos.Tiempos.De(tiempos, "ruta:" + x.Modo, x.Modo == TipoRuta.Todo ? 2 : 5);
            int n = Math.Clamp((int)((minutos - ida) / cada), 1, x.Quedan);
            Func<int, (string, string)> decir;
            if (x.Modo == TipoRuta.Todo)
            {
                var todos = x.Quedan == 1 ? "Te queda 1 punto" : $"Te quedan {x.Quedan} puntos";
                decir = k => ("Explora " + x.Mapa.Nombre, k >= x.Quedan ? todos : $"{k} de los {x.Quedan} puntos que te quedan");
            }
            else
            {
                var tipo = x.Modo == TipoRuta.Dominio ? "dominio" : "héroe";
                decir = k => (k == 1 ? $"Consigue 1 punto de {tipo}" : $"Consigue {k} puntos de {tipo}", x.Mapa.Nombre + (x.Aqui ? " · aquí mismo" : ""));
            }
            var (titulo, porque) = decir(n);
            r.Add(new($"ruta:{x.Modo}:{x.Mapa.Id}", icono, color, titulo, porque, Minutos(ida, n, cada, x.Modo == TipoRuta.Todo ? 5 : 1),
                (x.Modo switch { TipoRuta.Heroe => 52, TipoRuta.Dominio => 50, _ => 40 }) + cerca)
                { Ruta = (x.Modo, x.Mapa), Medido = medido, Partes = n, Quedan = x.Quedan, Ida = ida, Cada = cada, Decir = decir });
        }
        // 3.9: farmear lo que le falta a tu meta (el que ya sigues, delante)
        foreach (var f in farmeos ?? Enumerable.Empty<FarmeoPosible>())
        {
            if (!abierto && !f.EnMarcha) continue;
            var ruta = f.Opcion.Ruta;
            int vueltas = Objetivos.Farmeo.Vueltas(f.Faltan, f.Opcion.PorVuelta);
            if (vueltas <= 0) continue;
            double ida = viaje(ruta.Mapa);
            int n = Math.Clamp((int)((minutos - ida) / ruta.Minutos), 1, vueltas);
            Func<int, (string, string)> decir = k => ($"Farmea {f.Nombre}", $"{ruta.Nombre} · {(k == 1 ? "1 vuelta" : $"{k} vueltas")} · para «{f.Meta}» te faltan {f.Faltan:N0}");
            var (titulo, porque) = decir(n);
            r.Add(new($"farmeo:{f.Objeto}:{ruta.Clave}", "🌾", "#C9A86A", titulo, porque, Minutos(ida, n, ruta.Minutos), f.EnMarcha ? 72 : 58)
                { Farmeo = (f.Objeto, f.Opcion, f.Faltan), Partes = n, Quedan = vueltas, Ida = ida, Cada = ruta.Minutos, Decir = decir });
        }
        // 3.9: lo que marcaste que juegas y no es mundo abierto, en la ventana
        if (juegas is not null)
        {
            if (juegas.Contains("grupo")) r.Add(new("modo:grupo", "🛡", "#62A4DA", "Fractales del día", "Lo que juegas: los de hoy y lo que te falta", 30, 56) { Accion = "hoy:FRACTALES DE HOY" });
            if (juegas.Contains("mcm")) r.Add(new("modo:mcm", "🏰", "#E0674B", "Mundo contra Mundo", "Lo que juegas: tu equipo, tu rango y lo que te falta del viaje semanal", 30, 54) { Accion = "hoy:MUNDO CONTRA MUNDO" });
            if (juegas.Contains("jcj")) r.Add(new("modo:jcj", "⚔", "#B57BFF", "Unas partidas de JcJ", "Lo que juegas: tu temporada y tus partidas", 15, 52) { Accion = "cuenta:JcJ" });
        }
        // Del plan de hoy: lo que se hace o se mira en la ventana (los eventos ya están arriba, con flechas)
        foreach (var t in tareas.Where(t => t.Accion is not null && t.Ir is not (Destino.Eventos or Destino.Clave or Destino.Enciclopedia)))
            r.Add(new("plan:" + (t.Clave ?? t.Titulo), t.Icono, "#FFB86B", t.Titulo, t.Detalle.Split(" · ")[0], t.Minutos,   // una frase, no una lista
                t.Clave?.EndsWith("-premio") == true ? 110 : t.Clave?.StartsWith("paso:") == true ? 62   // 3.9: el paso de tu meta, por delante de lo de siempre
                : t.Prioridad switch { <= 2 => 70, 3 => 46, 4 => 52, 5 => 44, 6 => 38, _ => 30 }) { Accion = t.Accion });
        // Lo que no cabe, fuera; y de lo que cabe, mejor lo que aprovecha el rato
        // 3.5: y lo que sueles elegir sube; lo que sueles saltar, baja (solo un poco: un favorito o un premio siguen delante)
        return r.Where(i => i.Minutos <= minutos && !NoInteresa(i, noInteresa, ahora)).OrderByDescending(i => i.Valor + 8.0 * i.Minutos / minutos + Gusto(Tipo(i), elegidas, saltadas)).ToList();
    }

    private static int Minutos(double ida, int partes, double cada, double minimo = 1) => (int)Math.Ceiling(Math.Max(minimo, ida + partes * cada));

    /// <summary>3.9: la misma idea con otro número de partes (puntos o vueltas).</summary>
    public static Idea ConPartes(Idea i, int partes)
    {
        if (!i.PorPartes) return i;
        partes = Math.Clamp(partes, 1, Math.Max(1, i.Quedan));
        var (titulo, porque) = i.Decir!(partes);
        return i with { Titulo = titulo, Porque = porque, Partes = partes, Minutos = Minutos(i.Ida, partes, i.Cada, i.Ruta?.modo == TipoRuta.Todo ? 5 : 1) };
    }

    /// <summary>Cuántas partes caben en esos minutos (al menos 1).</summary>
    public static int PartesEn(Idea i, double minutos) => Math.Clamp((int)((minutos - i.Ida) / i.Cada), 1, Math.Max(1, i.Quedan));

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
    /// 3.9: lo que va por partes (una ruta, un farmeo) entra con lo mínimo y luego se estira con lo que sobre. Antes cada ruta llenaba
    /// la hora entera y no cabía nada más: el plan casi nunca salía.
    /// </summary>
    public static List<Idea> Plan(List<Idea> ideas, int minutos)
    {
        var r = new List<Idea>(); int total = 0; var tipos = new HashSet<string>();
        foreach (var i in ideas.Where(i => i.ConFlechas))
        {
            var tipo = Tipo(i).Split(':')[0];
            if (tipos.Contains(tipo)) continue;
            var x = i.PorPartes ? ConPartes(i, Math.Min(i.Partes, PartesEn(i, i.Ida + MinimoPartes))) : i;
            if (total + x.Minutos > minutos) continue;
            tipos.Add(tipo); r.Add(x); total += x.Minutos;
            if (r.Count == 3) break;
        }
        int k = r.FindIndex(x => x.PorPartes);
        if (k >= 0)
        {
            var x = r[k];
            var mas = ConPartes(x, PartesEn(x, x.Minutos + (minutos - total)));
            if (mas.Partes > x.Partes && total - x.Minutos + mas.Minutos <= minutos) r[k] = mas;
        }
        return r.OrderBy(i => i.Evento is null ? 1 : 0).ThenBy(i => i.Mision is null ? 1 : 0).ToList();
    }

    /// <summary>La que sigue a esa («Otra idea»); al acabarse, vuelve a la primera.</summary>
    public static Idea? Siguiente(List<Idea> ideas, string? clave) =>
        ideas.Count == 0 ? null : ideas[(ideas.FindIndex(i => i.Clave == clave) + 1) % ideas.Count];

    /// <summary>La misma de antes si sigue valiendo; si no, la mejor.</summary>
    public static Idea? Actual(List<Idea> ideas, string? clave) => ideas.FirstOrDefault(i => i.Clave == clave) ?? ideas.FirstOrDefault();
}
