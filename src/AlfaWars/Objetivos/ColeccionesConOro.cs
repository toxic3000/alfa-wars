using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Objetivos;

/// <summary>Una colección que puedes terminar solo con oro: lo que cuesta y cuántos pasos quedan.</summary>
public sealed record ColeccionConOro(Logro Logro, long Oro, int Pasos);

/// <summary>
/// Colecciones sin terminar que se acaban solo comprando y fabricando (Bazar con precio, vendedores por oro, cajas que se compran),
/// de la más barata a la más cara. Sin históricos, repetibles ni las que ya tienes.
/// </summary>
public static class ColeccionesConOro
{
    public static List<ColeccionConOro> Calcular(Catalogo cat, DatosCuenta? cuenta, IReadOnlyDictionary<int, int> precios, HashSet<int>? faltanPrecios = null)
    {
        var r = new List<ColeccionConOro>();
        foreach (var l in cat.Logros)
        {
            if (!l.Coleccion || l.Repetible || l.Nombre.Length == 0 || cuenta?.LogrosHechos.Contains(l.Id) == true || PuntosLogro.Historico(cat, l)) continue;
            var g = new GeneradorRuta(cat, cuenta, null, precios);
            var ruta = g.GenerarLogro(l.Id);
            faltanPrecios?.UnionWith(g.PreciosQueFaltan);
            if (ruta.Hijos.All(h => h.Faltan <= 0) || !GeneradorRuta.SoloConOro(ruta)) continue;
            long oro = GeneradorRuta.OroRestante(ruta);
            if (oro <= 0) continue;   // sin coste no es «con oro»: falta algo que la ruta no sabe comprar
            r.Add(new ColeccionConOro(l, oro, GeneradorRuta.Pasos(ruta).Count));
        }
        return r.OrderBy(x => x.Oro).ToList();
    }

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
}
