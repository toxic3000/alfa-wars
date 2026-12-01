using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Objetivos;

/// <summary>
/// Una colección que puedes terminar comprando: lo que cuesta en oro, las monedas de tu cartera que pide (id → cantidad)
/// y las disciplinas que tendrías que subir (vacío si tus personajes ya llegan).
/// </summary>
public sealed record ColeccionConOro(Logro Logro, long Oro, int Pasos, Dictionary<int, long> Monedas, List<(string disciplina, int nivel)> Disciplinas)
{
    public bool SoloOro => Monedas.Count == 0 && Disciplinas.Count == 0;
}

/// <summary>
/// Colecciones sin terminar que se acaban comprando y fabricando: con oro, con las monedas que ya tienes (karma, laurel…)
/// o subiendo una disciplina de artesanía. De la más barata a la más cara. Sin históricos, repetibles ni las que ya tienes.
/// </summary>
public static class ColeccionesConOro
{
    public static List<ColeccionConOro> Calcular(Catalogo cat, DatosCuenta? cuenta, IReadOnlyDictionary<int, int> precios, HashSet<int>? faltanPrecios = null)
    {
        var cartera = cuenta?.Cartera.ToDictionary(c => c.id, c => (long)c.valor) ?? new();
        var r = new List<ColeccionConOro>();
        foreach (var l in cat.Logros)
        {
            if (!l.Coleccion || l.Repetible || l.Nombre.Length == 0 || cuenta?.LogrosHechos.Contains(l.Id) == true || PuntosLogro.Historico(cat, l)) continue;
            var g = new GeneradorRuta(cat, cuenta, null, precios);
            var ruta = g.GenerarLogro(l.Id);
            faltanPrecios?.UnionWith(g.PreciosQueFaltan);
            if (ruta.Hijos.All(h => h.Faltan <= 0)) continue;
            var pendientes = GeneradorRuta.Recorrer(ruta).Where(n => n != ruta && n.Faltan > 0).ToList();
            if (!pendientes.All(Comprable)) continue;
            // Monedas: que te alcancen (lo que pide cada vendedor, sumado)
            var monedas = GeneradorRuta.CosteVendedores(ruta).Where(k => k.Key > 1).ToDictionary(k => k.Key, k => k.Value);
            if (monedas.Any(k => cartera.GetValueOrDefault(k.Key) < k.Value)) continue;
            var disciplinas = pendientes.Where(n => n.SinDisciplina && n.Receta is not null)
                .SelectMany(n => n.Receta!.Disciplinas.Take(1).Select(d => (d, n.Receta.Nivel)))
                .GroupBy(x => x.d).Select(gr => (gr.Key, gr.Max(x => x.Nivel))).ToList();
            long oro = GeneradorRuta.OroRestante(ruta);
            if (oro <= 0 && monedas.Count == 0) continue;   // sin coste no es «comprando»: falta algo que la ruta no sabe comprar
            r.Add(new ColeccionConOro(l, oro, GeneradorRuta.Pasos(ruta).Count, monedas, disciplinas));
        }
        return r.OrderBy(x => x.Disciplinas.Count > 0 ? 1 : 0).ThenBy(x => x.Oro).ToList();
    }

    /// <summary>
    /// Se consigue pagando: Bazar con precio (alguien lo vende), vendedor que cobra solo en oro y monedas de la cartera,
    /// caja que también se compra, o receta / Forja (aunque haya que subir la disciplina).
    /// </summary>
    private static bool Comprable(NodoRuta n) => n.Fuente switch
    {
        Fuente.Bazar => n.Precio is > 0,
        Fuente.Vendedor => n.Venta is { } v && v.Coste.All(c => c.Moneda > 0),
        Fuente.Receta or Fuente.Forja => true,
        Fuente.Abrir => n.Hijos.Count > 0,
        Fuente.Tienes => true,
        _ when n.PorRegistrar => true,   // 0.9.16: ya lo tienes, solo falta registrarlo
        _ => false,
    };

    /// <summary>Con los precios del Bazar que falten pedidos antes (dos pasadas: la primera dice qué precios hacen falta).</summary>
    public static async Task<List<ColeccionConOro>> CalcularAsync(Catalogo cat, DatosCuenta? cuenta, IProgress<double>? avance = null)
    {
        var faltan = new HashSet<int>();
        var precios = new Dictionary<int, int>(Estado.Precios);
        await Task.Run(() => Calcular(cat, cuenta, precios, faltan));
        if (faltan.Count > 0)
            foreach (var (id, p) in await Comercio.Bazar.Precios(faltan, avance)) precios[id] = p.Venta;
        return await Task.Run(() => Calcular(cat, cuenta, precios));
    }

    /// <summary>Qué disciplina (y a qué nivel) abriría más colecciones: (disciplina, nivel, cuántas).</summary>
    public static List<(string disciplina, int nivel, int colecciones)> QueSubir(IEnumerable<ColeccionConOro> lista) =>
        lista.Where(x => x.Disciplinas.Count == 1).GroupBy(x => x.Disciplinas[0].disciplina)
            .Select(g => (g.Key, g.Max(x => x.Disciplinas[0].nivel), g.Count())).OrderByDescending(x => x.Item3).ToList();
}
