using AlfaWars.Api;

namespace AlfaWars.Datos;

/// <summary>Una recomendación: qué, por qué, cuánto llevas (0..1, o null) y adónde lleva (un comando de IrAComando).</summary>
public sealed record Recomendacion(string Tipo, string Titulo, string Detalle, double? Avance, string Accion, string Icono = "", int Orden = 0);

/// <summary>
/// 3.1: recomendaciones para ti, a partir de lo que ya tienes: objetos de tu inventario que son un paso de una colección que no has
/// terminado, precursores de legendarias que ya guardas y colecciones a punto de acabar. Lo que ya completaste no sale (y lo que
/// se puede repetir, solo si se repite). Todo es de la API y la enciclopedia: no se inventa nada.
/// </summary>
public static class Recomendaciones
{
    /// <summary>
    /// Objetos que tienes y son un paso de una colección que no has terminado (y ese paso aún no lo has hecho): «Tienes X: es un paso
    /// de la colección Y (llevas 3 de 8). Regístralo». Sin colecciones históricas ni las que ya completaste.
    /// </summary>
    public static List<Recomendacion> PasosQueTienes(Catalogo cat, DatosCuenta c, int maximo = 6)
    {
        var r = new List<Recomendacion>();
        // Sin ocultas (sería destripar) ni las que aún no puedes empezar («RequiresUnlock» o con logros previos sin hacer)
        foreach (var l in cat.Logros.Where(l => l.Coleccion && l.Pedidos.Length > 0 && !c.LogrosHechos.Contains(l.Id) && !PuntosLogro.Historico(cat, l) && !l.Oculto
                     && l.Flags?.Contains("RequiresUnlock") != true && (l.Previos is null || l.Previos.All(c.LogrosHechos.Contains))))
        {
            var hechos = c.PasosHechos.GetValueOrDefault(l.Id);
            for (int i = 0; i < l.Pedidos.Length; i++)
            {
                var p = l.Pedidos[i];
                if (p.Id <= 0 || hechos?.Contains(i) == true || c.Cantidad(p.Id) <= 0) continue;
                var o = cat.Buscar(p.Id);
                int llevas = hechos?.Count ?? 0;
                r.Add(new Recomendacion("paso", $"Tienes «{o?.Nombre ?? p.Texto}»: es un paso de «{l.Nombre}»",
                    $"Llevas {llevas} de {l.Pedidos.Length}. Regístralo en el juego (panel de héroe → Logros → la colección) y avanzas un paso.",
                    l.Pedidos.Length > 0 ? llevas / (double)l.Pedidos.Length : null, "logro:" + l.Id, o?.Icono ?? "", 10 + llevas));
                break;   // una por colección
            }
        }
        return r.OrderByDescending(x => x.Avance ?? 0).Take(maximo).ToList();
    }

    /// <summary>
    /// Precursores (o piezas grandes) de legendarias que ya tienes: un objeto exótico o mejor que guardas y que es ingrediente de una
    /// legendaria que no tienes. «Tienes X: es parte de la legendaria Y. ¿Quieres completarla?»
    /// </summary>
    public static List<Recomendacion> Precursores(Catalogo cat, DatosCuenta c, ISet<int> legendariasTuyas, int maximo = 4)
    {
        var r = new List<Recomendacion>();
        foreach (var (id, n) in c.Objetos)
        {
            if (n <= 0 || cat.Buscar(id) is not { } o || o.Rareza is not ("Exotic" or "Ascended") || o.Tipo is not ("Weapon" or "Armor" or "Trinket" or "Back")) continue;
            if (!cat.SeUsaPara.TryGetValue(id, out var usos)) continue;
            var leg = usos.Select(cat.Buscar).OfType<Objeto>().FirstOrDefault(x => x.Rareza == "Legendary" && !legendariasTuyas.Contains(x.Id) && c.Cantidad(x.Id) == 0);
            if (leg is null) continue;
            r.Add(new Recomendacion("precursor", $"¿Quieres completar «{leg.Nombre}»?", $"Ya tienes «{o.Nombre}», que es parte de ella. Su ruta te dice lo que falta.",
                null, "objeto:" + leg.Id, leg.Icono, 30));
        }
        return r.DistinctBy(x => x.Accion).Take(maximo).ToList();
    }

    /// <summary>Colecciones a medias que tienes casi (al menos la mitad), las más avanzadas primero. Sin históricas ni terminadas.</summary>
    public static List<Recomendacion> ColeccionesCasi(Catalogo cat, DatosCuenta c, int maximo = 4) =>
        cat.Logros.Where(l => l.Coleccion && !c.LogrosHechos.Contains(l.Id) && !PuntosLogro.Historico(cat, l) && !l.Oculto
                && c.AvanceLogros.TryGetValue(l.Id, out var a) && a.total > 1 && a.hechos * 2 >= a.total && a.hechos < a.total)
            .Select(l => (l, a: c.AvanceLogros[l.Id]))
            .OrderByDescending(x => x.a.hechos / (double)x.a.total).ThenBy(x => x.a.total - x.a.hechos)
            .Take(maximo)
            .Select(x => new Recomendacion("coleccion", $"Te falta poco para «{x.l.Nombre}»", $"Llevas {x.a.hechos} de {x.a.total}. Su ruta te dice cómo conseguir lo que falta.",
                x.a.hechos / (double)x.a.total, "logro:" + x.l.Id, x.l.Icono, 20))
            .ToList();
}

/// <summary>3.1: tu meta de oro: cuánto te falta y de dónde puede salir (vender, fabricar, farmear a tu ritmo), con un tiempo estimado.</summary>
public sealed record PlanOro(long Meta, long Tienes, long Falta, List<(string paso, string detalle, long oro, string accion)> Pasos, double? Horas, string? Ritmo)
{
    public bool Conseguida => Falta <= 0;
}

public static class MetaOro
{
    /// <summary>
    /// El plan para llegar a <paramref name="meta"/> (en cobre): primero vender lo que no necesitas (lo que te darían ya), luego fabricar
    /// lo rentable que puedes (hasta 3 recetas) y el resto farmeando a tu ritmo (la media de tus sesiones de farmeo, si tienes).
    /// </summary>
    public static PlanOro Calcular(long meta, long tienes, long vendible, IEnumerable<(string nombre, long neto)> fabricar, (string nombre, long porHora)? ritmo)
    {
        long falta = Math.Max(0, meta - tienes);
        var pasos = new List<(string, string, long, string)>();
        long resto = falta;
        if (resto > 0 && vendible > 0)
        {
            long v = Math.Min(vendible, resto);
            pasos.Add(("Vende lo que no necesitas", "Lo que tienes guardado y no piden tus objetivos, a la mejor oferta del Bazar.", v, "oro:Vender"));
            resto -= v;
        }
        foreach (var (nombre, neto) in fabricar.Where(f => f.neto > 0).Take(3))
        {
            if (resto <= 0) break;
            long v = Math.Min(neto, resto);
            pasos.Add(($"Fabrica y vende: {nombre}", "Lo que ganas fabricándolo con tus materiales, frente a venderlos tal cual (ya sin la comisión del Bazar).", v, "oro:Fabricar"));
            resto -= v;
        }
        double? horas = null;
        if (resto > 0 && ritmo is { porHora: > 0 } r)
        {
            horas = resto / (double)r.porHora;
            pasos.Add(($"Farmea: {r.nombre}", $"A {Objetivos.GeneradorRuta.Moneda(r.porHora)} por hora: la media de tus sesiones ahí, tu mejor sitio.", resto, "oro:Sesion"));
            resto = 0;
        }
        return new PlanOro(meta, tienes, falta, pasos, horas, ritmo is { } rr ? $"{rr.nombre}: {Objetivos.GeneradorRuta.Moneda(rr.porHora)}/h" : null);
    }
}

/// <summary>3.1: subir de nivel con lo que ya tienes: tomos de conocimiento y escritos de experiencia de tu cuenta, y quién los necesita.</summary>
public static class MetaNivel
{
    public static readonly string[] Consumibles = { "Tomo de conocimiento", "Escrito de experiencia" };

    /// <summary>Lo que tienes para subir de nivel (por nombre en la enciclopedia, sumando todo lo que guardas).</summary>
    public static List<(string nombre, int cuantos, string icono)> LoQueTienes(Catalogo cat, DatosCuenta c) =>
        Consumibles.Select(n => (n, ids: cat.Objetos.Where(o => o.Nombre == n).Select(o => (o.Id, o.Icono)).ToList()))
            .Select(x => (x.n, x.ids.Sum(i => c.Cantidad(i.Id)), x.ids.FirstOrDefault().Icono ?? ""))
            .Where(x => x.Item2 > 0).ToList();
}
