using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Comercio;

public sealed record ValorObjeto(Objeto Objeto, int Cantidad, PrecioBazar Precio, string Lugares)
{
    public long Rapido => Precio.NetoRapido(Cantidad);
    /// <summary>Poniéndolo a la venta a un precio que de verdad se paga (ver <see cref="PrecioBazar.VentaRealista"/>).</summary>
    public long Venta => Precio.NetoRealista(Cantidad);
}

public sealed record Valoracion(long Oro, long Rapido, long Venta, int Ligados, Dictionary<string, long> PorLugar, List<ValorObjeto> Objetos)
{
    /// <summary>Oro + lo que te darían si vendieras todo ya (después de la comisión).</summary>
    public long Total => Oro + Rapido;
}

public sealed record VentaSugerida(ValorObjeto Valor, int Sobran, string Motivo);

/// <summary>
/// Una receta que deja beneficio. <see cref="NetoVenta"/> es lo que te llevas poniéndolo a la venta a un precio que se paga
/// (como mucho un 25 % sobre la mejor oferta de compra); <see cref="NetoListado"/>, al precio de venta más barato de ahora.
/// </summary>
public sealed record Rentable(Receta Receta, Objeto Salida, long Coste, long NetoVenta, long NetoRapido, int Puedes, string Disciplina, bool PocaDemanda,
    bool MercadoFlojo = false, long Oportunidad = 0, long NetoListado = 0, bool HorquillaAncha = false)
{
    /// <summary>Si usas tus propios materiales: lo que ganas fabricando frente a venderlos tal cual.</summary>
    public long FrenteAVender => NetoVenta - Oportunidad;
    public long Beneficio => NetoVenta - Coste;
    public long BeneficioRapido => NetoRapido - Coste;
    public double Margen => Coste == 0 ? 0 : Beneficio / (double)Coste;
}

public sealed record ValorMoneda(int Moneda, string Nombre, string Icono, long Tienes, double CobrePorUnidad, string MejorCompra);

/// <summary>Cálculos de oro sobre la cuenta, el catálogo y los precios del Bazar.</summary>
public static class Analisis
{
    // ---------------- valor de la cuenta ----------------

    public static async Task<Valoracion?> Valorar(IProgress<double>? avance = null)
    {
        var c = Estado.Cuenta; var cat = Estado.Catalogo;
        if (c is null || cat is null) return null;
        var precios = await Bazar.Precios(c.Objetos.Keys, avance);
        var porLugar = new Dictionary<string, long>();
        var objetos = new List<ValorObjeto>();
        int ligados = 0;
        foreach (var (id, total) in c.Objetos)
        {
            var o = cat.Buscar(id);
            if (o is null) continue;
            // Lo que llevas puesto y la armería legendaria no cuentan como «para vender»
            int n = total - c.NoVendibles(id);
            if (n <= 0) continue;
            if (o.Ligado || !precios.TryGetValue(id, out var p) || p.Compra == 0 && p.Venta == 0) { ligados++; continue; }
            var lugares = (c.Ubicaciones.GetValueOrDefault(id) ?? new()).Where(l => !Api.DatosCuenta.NoSeVende(l.lugar)).ToList();
            objetos.Add(new ValorObjeto(o, n, p, string.Join(" · ", lugares.Select(l => $"{l.lugar} ×{l.n}"))));
            foreach (var (lugar, k) in lugares) porLugar[lugar] = porLugar.GetValueOrDefault(lugar) + p.NetoRapido(k);
        }
        var v = new Valoracion(c.Oro, objetos.Sum(x => x.Rapido), objetos.Sum(x => x.Venta), ligados,
            porLugar.OrderByDescending(x => x.Value).ToDictionary(x => x.Key, x => x.Value), objetos.OrderByDescending(x => x.Rapido).ToList());
        Historial.AnotarValor(v.Total);
        return v;
    }

    /// <summary>Valor del almacén de materiales por categoría (Materiales comunes, de cocina, ascendidos…).</summary>
    public static async Task<List<(string categoria, long valor, int objetos)>> PorCategoriaDeMaterial(Valoracion v)
    {
        var categorias = await CategoriasMateriales();
        var almacen = v.Objetos.Where(x => x.Lugares.Contains("Almacén de materiales")).ToList();
        return almacen.GroupBy(x => categorias.GetValueOrDefault(x.Objeto.Id, "Otros"))
            .Select(g => (g.Key, g.Sum(x => x.Precio.NetoRapido(Estado.Cuenta!.Ubicaciones[x.Objeto.Id].Where(l => l.lugar == "Almacén de materiales").Sum(l => l.n))), g.Count()))
            .OrderByDescending(x => x.Item2).ToList();
    }

    private static Dictionary<int, string>? _categoriasMat;

    private static async Task<Dictionary<int, string>> CategoriasMateriales()
    {
        if (_categoriasMat is not null) return _categoriasMat;
        var r = new Dictionary<int, string>();
        try
        {
            using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            using var doc = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync("https://api.guildwars2.com/v2/materials?ids=all&lang=es"));
            foreach (var c in doc.RootElement.EnumerateArray())
                foreach (var i in c.GetProperty("items").EnumerateArray()) r[i.GetInt32()] = c.GetProperty("name").GetString() ?? "";
        }
        catch (Exception ex) { Registro.Escribir("Categorías de materiales: " + ex.Message); }
        return _categoriasMat = r;
    }

    /// <summary>Objetos repartidos entre varios personajes (para juntarlos y liberar huecos).</summary>
    public static List<ValorObjeto> Duplicados(Valoracion v) =>
        v.Objetos.Where(x => (Estado.Cuenta!.Ubicaciones.GetValueOrDefault(x.Objeto.Id) ?? new())
                .Count(l => Estado.Cuenta.Personajes.Any(p => p.Nombre == l.lugar)) > 1).ToList();

    // ---------------- qué vender ----------------

    /// <summary>Lo que tus objetivos necesitan de cada objeto que ya tienes (para no sugerir venderlo).</summary>
    public static Dictionary<int, int> Reservado()
    {
        var r = new Dictionary<int, int>();
        foreach (var o in Estado.Ajustes.Objetivos)
            if (Estado.Ruta(o) is { } ruta)
                foreach (var n in GeneradorRuta.Recorrer(ruta).Where(n => n.Id > 0 && n.Tienes > 0 && n.Profundidad > 0))
                    r[n.Id] = r.GetValueOrDefault(n.Id) + n.Tienes;
        return r;
    }

    /// <summary>Lo que conviene vender: comerciable, que no piden tus objetivos y que no marcaste como «no vender».</summary>
    public static List<VentaSugerida> QueVender(Valoracion v, long minimo = 1000)
    {
        var reservado = Reservado();
        var noVender = Estado.Ajustes.NoVender.ToHashSet();
        var r = new List<VentaSugerida>();
        foreach (var x in v.Objetos)
        {
            if (noVender.Contains(x.Objeto.Id)) continue;
            int guardar = reservado.GetValueOrDefault(x.Objeto.Id);
            int sobran = x.Cantidad - guardar;   // x.Cantidad ya no incluye lo puesto ni la armería
            if (sobran <= 0) continue;
            long valor = x.Precio.NetoRapido(sobran);
            if (valor < minimo) continue;
            string motivo = guardar > 0 ? $"guardas {guardar} para tus objetivos" :
                x.Precio.PocaDemanda ? "poca demanda: mejor ponerlo a la venta" :
                x.Precio.HorquillaAncha ? "ponlo a la venta, pero sin pasarte: casi nadie paga lo que piden los demás" :
                x.Precio.NetoRealista(1) - x.Precio.NetoRapido(1) > x.Precio.Compra * 0.1 ? "ponerlo a la venta te da bastante más" : "véndelo ya a la mejor oferta";
            r.Add(new VentaSugerida(x with { Cantidad = sobran }, sobran, motivo));
        }
        return r.OrderByDescending(x => x.Valor.Rapido).ToList();
    }

    // ---------------- fabricar para ganar oro ----------------

    /// <summary>
    /// Recetas que tus personajes pueden fabricar y que dejan beneficio: venta (menos 15 %) menos lo que cuestan sus ingredientes
    /// comprados al instante (o en un vendedor por oro, si sale más barato).
    /// </summary>
    public static async Task<List<Rentable>> Rentables(bool todas, IProgress<double>? avance = null)
    {
        var cat = Estado.Catalogo; var c = Estado.Cuenta;
        if (cat is null) return new();
        var recetas = cat.Recetas.Where(r => !r.Forja && r.Ingredientes.Length > 0 && cat.Buscar(r.Salida) is { Ligado: false }
                                            && (todas || c is null || r.Disciplinas.Any(d => c.MejorNivel(d) >= r.Nivel))).ToList();
        var ids = recetas.SelectMany(r => r.Ingredientes.Select(i => i.Id).Append(r.Salida)).Distinct();
        var precios = await Bazar.Precios(ids, avance);
        long? Coste(int id)
        {
            long? mejor = precios.TryGetValue(id, out var p) && p.Venta > 0 ? p.Venta : null;
            var oro = cat.Vendedores.GetValueOrDefault(id)?.Where(v => v.Oro > 0).Select(v => (long?)v.Oro).Min();
            if (oro is long o && (mejor is null || o < mejor)) mejor = o;
            return mejor;
        }
        var r = new List<Rentable>();
        foreach (var rec in recetas)
        {
            if (!precios.TryGetValue(rec.Salida, out var ps) || ps.Venta == 0) continue;
            long coste = 0; bool ok = true;
            foreach (var i in rec.Ingredientes)
            {
                if (Coste(i.Id) is not long u) { ok = false; break; }
                coste += u * i.Cantidad;
            }
            if (!ok || coste <= 0) continue;
            int puedes = c is null ? 0 : rec.Ingredientes.Min(i => c.Cantidad(i.Id) / Math.Max(1, i.Cantidad));
            string disc = string.Join(" / ", rec.Disciplinas.Select(d => Interfaz.Textos.Disciplinas.GetValueOrDefault(d, d))) + $" {rec.Nivel}";
            // Mercado flojo: casi nadie compra, o el precio de venta dobla al de compra (el beneficio sería de papel)
            bool flojo = ps.PocaDemanda || ps.Compra == 0 || ps.Venta > ps.Compra * 2;
            // Coste de oportunidad: lo que te darían hoy tus materiales si los vendieras a la mejor oferta (menos el 15 %)
            long oportunidad = rec.Ingredientes.Sum(i => precios.TryGetValue(i.Id, out var pi) ? pi.NetoRapido(i.Cantidad) : 0);
            r.Add(new Rentable(rec, cat.Buscar(rec.Salida)!, coste, ps.NetoRealista(rec.Cantidad), ps.NetoRapido(rec.Cantidad), puedes, disc, ps.PocaDemanda, flojo, oportunidad,
                ps.NetoVenta(rec.Cantidad), ps.HorquillaAncha));
        }
        return r.Where(x => x.Beneficio > 0).OrderByDescending(x => x.Beneficio).ToList();
    }

    // ---------------- monedas ----------------

    /// <summary>
    /// Cuánto oro vale cada moneda de tu cartera: la mejor compra en un vendedor (solo por esa moneda) de algo que se vende en el Bazar.
    /// </summary>
    public static async Task<List<ValorMoneda>> ValorMonedas(IProgress<double>? avance = null)
    {
        var cat = Estado.Catalogo; var c = Estado.Cuenta;
        if (cat is null || c is null) return new();
        var monedas = ClienteGw2.MonedasCache ?? await ClienteGw2.Monedas();
        var candidatos = cat.Vendedores
            .SelectMany(kv => kv.Value.Where(v => v.Coste.Length == 1 && v.Coste[0].Moneda > 1).Select(v => (id: kv.Key, moneda: v.Coste[0].Moneda, coste: v.Coste[0].Valor / (double)Math.Max(1, v.Cantidad))))
            .Where(x => x.coste > 0 && cat.Buscar(x.id) is { Ligado: false } && c.Cartera.Any(w => w.id == x.moneda))
            .ToList();
        var precios = await Bazar.Precios(candidatos.Select(x => x.id), avance);
        var r = new List<ValorMoneda>();
        // Sin oro ni gemas; tampoco karma: los precios en karma de la wiki (ingredientes de cocinero) no cuadran con el juego
        foreach (var (id, valor) in c.Cartera.Where(w => w.id is not 1 and not 2 and not 4 && w.valor > 0))
        {
            // Mediana de las 5 mejores compras con demanda real: un solo objeto con datos raros no dispara el valor.
            var opciones = candidatos.Where(x => x.moneda == id && precios.TryGetValue(x.id, out var p) && p.Compra > 0 && p.Demanda >= 100 && p.Venta <= p.Compra * 2)
                .Select(x => (x.id, porUnidad: precios[x.id].Compra * 0.85 / x.coste))
                .OrderByDescending(x => x.porUnidad).Take(5).ToList();
            var mejor = opciones.Count == 0 ? default : opciones[opciones.Count / 2];
            var m = monedas.GetValueOrDefault(id);
            r.Add(new ValorMoneda(id, m?.Nombre ?? $"Moneda {id}", m?.Icono ?? "", valor, mejor.porUnidad,
                mejor.id == 0 ? "" : cat.Buscar(mejor.id)?.Nombre ?? ""));
        }
        return r.OrderByDescending(x => x.CobrePorUnidad * x.Tienes).ToList();
    }
}

/// <summary>Una oferta de la tienda de la Bóveda con el oro que te da por cada punto de aclamación astral.</summary>
public sealed record OroBoveda(OfertaBoveda Oferta, Objeto? Objeto, long OroPorCompra, double OroPorAclamacion, string Como);

public static class TiendaBoveda
{
    /// <summary>
    /// Las ofertas que aún puedes comprar y te dan oro: lo que se vende en el Bazar (a la mejor oferta de compra, ya sin el 15 %)
    /// y los sacos de monedas. De más a menos oro por aclamación.
    /// </summary>
    public static async Task<List<OroBoveda>> ParaOro(Catalogo cat, IEnumerable<OfertaBoveda> tienda)
    {
        var abiertas = tienda.Where(o => o.Quedan > 0 && o.Coste > 0).ToList();
        var precios = await Bazar.Precios(abiertas.Where(o => cat.Buscar(o.Objeto) is { Ligado: false }).Select(o => o.Objeto));
        return Calcular(cat, abiertas, precios);
    }

    internal static List<OroBoveda> Calcular(Catalogo cat, IEnumerable<OfertaBoveda> abiertas, IReadOnlyDictionary<int, PrecioBazar> precios)
    {
        var r = new List<OroBoveda>();
        foreach (var o in abiertas)
        {
            var obj = cat.Buscar(o.Objeto);
            long oro; string como;
            if (obj is { Ligado: false } && precios.TryGetValue(o.Objeto, out var p) && p.Compra > 0) { oro = p.NetoRapido(o.Cantidad); como = "vendiéndolo ya en el Bazar"; }
            else if (obj is not null && OfertaBoveda.OroDeSaco(obj.Nombre) is long s) { oro = s * o.Cantidad; como = "oro directo"; }
            else continue;
            r.Add(new OroBoveda(o, obj, oro, oro / (double)o.Coste, como));
        }
        return r.OrderByDescending(x => x.OroPorAclamacion).ToList();
    }
}
