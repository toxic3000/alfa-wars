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

public sealed record Valoracion(long Oro, long Rapido, long Venta, int Ligados, Dictionary<string, long> PorLugar, List<ValorObjeto> Objetos, long EnBazar = 0)
{
    /// <summary>
    /// Oro + lo que te darían si vendieras todo ya (después de la comisión) + lo que tienes en el Bazar (0.9.11: antes no contaba,
    /// y poner 500 o en órdenes de compra bajaba el valor 500 o; recoger lo vendido lo subía como si fuera nuevo).
    /// </summary>
    public long Total => Oro + Rapido + EnBazar;
}

public sealed record VentaSugerida(ValorObjeto Valor, int Sobran, string Motivo);

/// <summary>
/// Una receta que deja beneficio. <see cref="NetoVenta"/> es lo que te llevas poniéndolo a la venta a un precio que se paga
/// (como mucho un 25 % sobre la mejor oferta de compra); <see cref="NetoListado"/>, al precio de venta más barato de ahora.
/// </summary>
public sealed record Rentable(Receta Receta, Objeto Salida, long Coste, long NetoVenta, long NetoRapido, int Puedes, string Disciplina, bool PocaDemanda,
    bool MercadoFlojo = false, long Oportunidad = 0, long NetoListado = 0, bool HorquillaAncha = false)
{
    /// <summary>Intermedios que sale más barato fabricar que comprar (lingotes, tablones…), con su nombre.</summary>
    public IReadOnlyList<string> Fabricados { get; init; } = Array.Empty<string>();
    /// <summary>Coste comprando los ingredientes con órdenes de compra (1 c sobre la mejor): más barato, pero hay que esperar.</summary>
    public long CosteConOrdenes { get; init; }
    public long BeneficioConOrdenes => NetoVenta - CosteConOrdenes;
    /// <summary>Hoja que enseña la receta, si tu cuenta aún no la conoce (0 si no hace falta).</summary>
    public int Hoja { get; init; }
    /// <summary>Tu cuenta no conoce la receta y no tiene hoja: se descubre en la estación.</summary>
    public bool PorDescubrir { get; init; }
    /// <summary>Cuántas tiene sentido hacer de una vez: una parte pequeña de lo que se pide en el Bazar (como mucho 250).</summary>
    public int Tanda => Objetivos.GeneradorRuta.UnaVezAlDia.Contains(Salida.Id) ? 1 : Math.Clamp(Precio is { } p ? p.Demanda / 20 : 1, 1, 250);   // 0.9.14: 1 al día
    public PrecioBazar? Precio { get; init; }

    /// <summary>Si usas tus propios materiales: lo que ganas fabricando frente a venderlos tal cual.</summary>
    public long FrenteAVender => NetoVenta - Oportunidad;
    public long Beneficio => NetoVenta - Coste;
    public long BeneficioRapido => NetoRapido - Coste;
    public double Margen => Coste == 0 ? 0 : Beneficio / (double)Coste;
}

public sealed record ValorMoneda(int Moneda, string Nombre, string Icono, long Tienes, double CobrePorUnidad, string MejorCompra)
{
    /// <summary>Las mejores formas de convertirla en oro (hasta 10 objetos distintos), de más a menos oro por unidad.</summary>
    public IReadOnlyList<Conversion> Opciones { get; init; } = Array.Empty<Conversion>();
    /// <summary>La mejor que puedes pagar con lo que tienes (si no llega para ninguna, la mejor de todas).</summary>
    public Conversion? Mejor => Opciones.FirstOrDefault(o => o.Compras(Tienes) > 0) ?? Opciones.FirstOrDefault();
}

/// <summary>
/// Comprar <see cref="Cantidad"/> de un objeto a un vendedor por <see cref="Moneda"/> unidades de una moneda (y <see cref="Oro"/> de oro)
/// y venderlo a la mejor oferta de compra del Bazar. <see cref="CobrePorUnidad"/>: oro que te queda por cada unidad de moneda.
/// </summary>
public sealed record Conversion(int Id, string Nombre, int Moneda, int Oro, int Cantidad, double CobrePorUnidad, int Demanda)
{
    /// <summary>Cuántas compras puedes hacer con lo que tienes, sin vender más de 1 de cada 10 que se piden en el Bazar (para no hundir el precio).</summary>
    public long Compras(long tienes) => Math.Min(Math.Min(tienes / Math.Max(1, Moneda), Math.Max(1, Demanda / 10) / Math.Max(1, Cantidad)), Limite ?? long.MaxValue);

    /// <summary>1.2: las veces que aún se puede comprar (las ofertas de la Bóveda tienen límite); null si no tiene.</summary>
    public int? Limite { get; init; }
}

/// <summary>
/// Lo más barato que sale conseguir un objeto para fabricar: comprarlo en el Bazar (al instante o con orden de compra),
/// a un vendedor por oro, o fabricarlo (si sus ingredientes salen más baratos que comprarlo hecho). Hasta 3 niveles.
/// </summary>
public sealed class CosteFabricar
{
    private readonly Catalogo _cat;
    private readonly IReadOnlyDictionary<int, PrecioBazar> _precios;
    private readonly Func<Receta, bool> _puede;
    private readonly Dictionary<(int, bool), (long? coste, Receta? receta)> _memo = new();
    private readonly HashSet<int> _enCurso = new();

    public CosteFabricar(Catalogo cat, IReadOnlyDictionary<int, PrecioBazar> precios, Func<Receta, bool> puede) { _cat = cat; _precios = precios; _puede = puede; }

    public long? Coste(int id, bool conOrdenes) => Mejor(id, conOrdenes, 0).coste;

    /// <summary>Los intermedios que conviene fabricar para conseguir este objeto (nombres).</summary>
    /// <remarks>
    /// Con lo ya visitado: una receta en bucle que da más de lo que gasta (A → A, o A ↔ B) hacía que esto se llamara a sí mismo
    /// sin fin y la app se cerraba de golpe (desbordamiento de pila).
    /// </remarks>
    public IEnumerable<string> Fabricados(int id) => Fabricados(id, new HashSet<int>());

    private IEnumerable<string> Fabricados(int id, HashSet<int> vistos)
    {
        if (!vistos.Add(id) || Mejor(id, false, 0).receta is not { } r) yield break;
        yield return _cat.Buscar(id)?.Nombre ?? "";
        foreach (var i in r.Ingredientes) foreach (var x in Fabricados(i.Id, vistos)) yield return x;
    }

    private (long? coste, Receta? receta) Mejor(int id, bool conOrdenes, int prof) => MejorConCorte(id, conOrdenes, prof).r;

    /// <summary>
    /// El mejor coste y si el resultado quedó «cortado» (por profundidad o por un bucle) y por tanto no es definitivo. Antes lo
    /// cortado se guardaba como definitivo: un intermedio visto primero a 3 niveles quedaba como «no se puede» para siempre y
    /// «Fabricar para ganar» se saltaba recetas según el orden en que las miraba.
    /// </summary>
    private ((long? coste, Receta? receta) r, bool cortado) MejorConCorte(int id, bool conOrdenes, int prof)
    {
        if (_memo.TryGetValue((id, conOrdenes), out var ya)) return (ya, false);
        long? mejor = null;
        if (_precios.TryGetValue(id, out var p))
        {
            if (p.Venta > 0) mejor = p.Venta;
            if (conOrdenes && p.Compra > 0 && p.Compra + 1 < (mejor ?? long.MaxValue)) mejor = p.Compra + 1;
        }
        var oro = _cat.Vendedores.GetValueOrDefault(id)?.Where(v => v.Oro > 0).Select(v => (long?)v.Oro).Min();   // ya es por unidad
        if (oro is long o && (mejor is null || o < mejor)) mejor = o;
        Receta? receta = null;
        bool tieneRecetas = _cat.RecetasDe.TryGetValue(id, out var recetas) && recetas.Count > 0;
        bool cortado = false;
        if (prof < 3 && _enCurso.Add(id))
        {
            foreach (var r in recetas ?? new())
            {
                if (!_puede(r)) continue;
                long suma = 0; bool ok = true;
                foreach (var i in r.Ingredientes)
                {
                    var (sub, subCortado) = MejorConCorte(i.Id, conOrdenes, prof + 1);
                    cortado |= subCortado;
                    if (sub.coste is not long u) { ok = false; break; }
                    suma += u * i.Cantidad;
                }
                if (!ok) continue;
                long unidad = (long)Math.Ceiling(suma / (double)Math.Max(1, r.Cantidad));
                if (unidad > 0 && (mejor is null || unidad < mejor)) { mejor = unidad; receta = r; }
            }
            _enCurso.Remove(id);
        }
        else if (tieneRecetas) cortado = true;   // tiene recetas que no se miraron (demasiado hondo, o ya se está calculando)
        var res = (mejor, receta);
        if (!cortado) _memo[(id, conOrdenes)] = res;
        return (res, cortado);
    }
}

/// <summary>
/// Qué se compra con cada moneda de la cartera (contenido/tiendas-monedas.json, sacado de la wiki con tools/extraer_monedas.py).
/// Viene con la app: no hace falta la wiki para saber cuánto oro vale tu cartera.
/// </summary>
public static class TiendasMonedas
{
    public sealed record Oferta(int Moneda, int Id, int Valor, int Oro, int Cantidad);
    private static List<Oferta>? _ofertas;

    public static List<Oferta> Ofertas()
    {
        if (_ofertas is not null) return _ofertas;
        var r = new List<Oferta>();
        try
        {
            var ruta = Guias.Rutas.Contenido("tiendas-monedas.json");
            if (System.IO.File.Exists(ruta)) r = Leer(System.IO.File.ReadAllText(ruta));
        }
        catch (Exception ex) { Registro.Escribir("tiendas-monedas.json: " + ex.Message); }
        return _ofertas = r;
    }

    /// <summary>{ moneda: [[objeto, moneda, oro, cantidad], …] }</summary>
    public static List<Oferta> Leer(string json)
    {
        var r = new List<Oferta>();
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        foreach (var m in doc.RootElement.EnumerateObject())
            foreach (var f in m.Value.EnumerateArray())
                r.Add(new Oferta(int.Parse(m.Name), f[0].GetInt32(), f[1].GetInt32(), f[2].GetInt32(), Math.Max(1, f[3].GetInt32())));
        return r;
    }
}

/// <summary>Cálculos de oro sobre la cuenta, el catálogo y los precios del Bazar.</summary>
public static class Analisis
{
    // ---------------- valor de la cuenta ----------------

    public static async Task<Valoracion?> Valorar(IProgress<double>? avance = null)
    {
        var c = Estado.Cuenta; var cat = Estado.Catalogo;
        if (c is null || cat is null) return null;
        var precios = await Bazar.Precios(c.Objetos.Keys, avance);
        // 3.8: de lo que tienes mucho, las ofertas de verdad (la mejor puede ser de 10 unidades)
        await Bazar.LeerOfertas(c.Objetos.Where(x => precios.ContainsKey(x.Key)).Select(x => (precios[x.Key], x.Value - c.NoVendibles(x.Key))));
        var porLugar = new Dictionary<string, long>();
        var objetos = new List<ValorObjeto>();
        int ligados = 0;
        foreach (var (id, total) in c.Objetos)
        {
            var o = cat.Buscar(id);
            if (o is null) continue;
            // Lo que llevas puesto y la armería legendaria no cuentan como «para vender»
            int n = total - c.NoVendibles(id);
            // Todo ligado al usarlo (y nada puesto): cuenta como «ligado» en el aviso de lo que no se valora
            if (n <= 0) { if ((c.Ubicaciones.GetValueOrDefault(id) ?? new()).Any(l => l.lugar.EndsWith(Api.DatosCuenta.Ligado))) ligados++; continue; }
            if (o.Ligado || !precios.TryGetValue(id, out var p) || p.Compra == 0 && p.Venta == 0) { ligados++; continue; }
            var lugares = (c.Ubicaciones.GetValueOrDefault(id) ?? new()).Where(l => !Api.DatosCuenta.NoSeVende(l.lugar)).ToList();
            objetos.Add(new ValorObjeto(o, n, p, string.Join(" · ", lugares.Select(l => $"{l.lugar} ×{l.n}"))));
            foreach (var (lugar, k) in lugares) porLugar[lugar] = porLugar.GetValueOrDefault(lugar) + p.NetoRapido(k);
        }
        var (enBazar, bazarLeido) = await EnElBazar(c);
        var v = new Valoracion(c.Oro, objetos.Sum(x => x.Rapido), objetos.Sum(x => x.Venta), ligados,
            porLugar.OrderByDescending(x => x.Value).ToDictionary(x => x.Key, x => x.Value), objetos.OrderByDescending(x => x.Rapido).ToList(), enBazar);
        // Si faltó algún precio o tus órdenes (sin conexión), no se apunta en tu historial: antes bajaba el valor del día y «ESTA SEMANA» salía en negativo
        if (!Bazar.SinConexion && bazarLeido) { if (c.Cuenta.Length > 0) Historial.DeLaCuenta(c.Cuenta); Historial.AnotarValor(v.Total); }
        return v;
    }

    /// <summary>
    /// 0.9.11: lo que tienes en el Bazar: el oro de tus órdenes de compra, lo que te darán tus ventas (ya pagaste el 5 % al ponerlas:
    /// queda el 10 %) y el oro por recoger. <c>leido</c> es false si no se pudo consultar (sin conexión): así no se apunta un valor a medias.
    /// Sin permiso «tradingpost» cuenta 0 y sí se apunta (siempre será 0).
    /// </summary>
    internal static async Task<(long valor, bool leido)> EnElBazar(DatosCuenta c)
    {
        long r = c.BazarOroPorRecoger;
        try { return (r + EnOrdenes(await Bazar.Ordenes()), true); }
        catch (InvalidOperationException) { return (r, true); }
        catch (System.Net.Http.HttpRequestException e) when (e.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden) { return (r, true); }
        catch (Exception ex) { Registro.Escribir("Valor (órdenes del Bazar): " + ex.Message); return (r, false); }
    }

    internal static long EnOrdenes(IEnumerable<Orden> ordenes) =>
        ordenes.Sum(o => o.Compra ? (long)o.Precio * o.Cantidad : (long)Math.Floor((long)o.Precio * o.Cantidad * 0.90));

    /// <summary>Valor del almacén de materiales por categoría (Materiales comunes, de cocina, ascendidos…).</summary>
    public static async Task<List<(string categoria, long valor, int objetos)>> PorCategoriaDeMaterial(Valoracion v)
    {
        // La cuenta de antes de esperar: si se relee mientras tanto y un objeto ya no está, no falla (antes: «No se pudo calcular»)
        var cuenta = Estado.Cuenta;
        var categorias = await CategoriasMateriales();
        var almacen = v.Objetos.Where(x => x.Lugares.Contains("Almacén de materiales")).ToList();
        int EnAlmacen(int id) => (cuenta?.Ubicaciones.GetValueOrDefault(id) ?? new()).Where(l => l.lugar == "Almacén de materiales").Sum(l => l.n);
        return almacen.GroupBy(x => categorias.GetValueOrDefault(x.Objeto.Id, "Otros"))
            .Select(g => (g.Key, g.Sum(x => x.Precio.NetoRapido(EnAlmacen(x.Objeto.Id))), g.Count()))
            .OrderByDescending(x => x.Item2).ToList();
    }

    private static Dictionary<int, string>? _categoriasMat;

    private static async Task<Dictionary<int, string>> CategoriasMateriales()
    {
        if (_categoriasMat is not null) return _categoriasMat;
        var r = new Dictionary<int, string>();
        try
        {
            using var http = Api.HttpApi.Crear(20);   // 3.8: la conexión compartida (reintenta si la API está ocupada)
            using var doc = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync("materials?ids=all&lang=es"));
            foreach (var c in doc.RootElement.EnumerateArray())
                foreach (var i in c.GetProperty("items").EnumerateArray()) r[i.GetInt32()] = c.GetProperty("name").GetString() ?? "";
        }
        catch (Exception ex) { Registro.Escribir("Categorías de materiales: " + ex.Message); return new(); }   // 3.8: un fallo no se recuerda (todo salía como «Otros» hasta reiniciar)
        return _categoriasMat = r;
    }

    /// <summary>Objetos repartidos entre varios personajes (para juntarlos y liberar huecos).</summary>
    public static List<ValorObjeto> Duplicados(Valoracion v) =>
        v.Objetos.Where(x => (Estado.Cuenta!.Ubicaciones.GetValueOrDefault(x.Objeto.Id) ?? new())
                .Count(l => Estado.Cuenta.Personajes.Any(p => p.Nombre == l.lugar)) > 1).ToList();

    // ---------------- qué vender ----------------

    /// <summary>Lo que tus metas necesitan de cada objeto que ya tienes (para no sugerir venderlo).</summary>
    public static Dictionary<int, int> Reservado()
    {
        var r = new Dictionary<int, int>();
        foreach (var o in Estado.Ajustes.Objetivos.Where(o => !Estado.Ajustes.Conseguidos.Contains(o)))
            if (Estado.Ruta(o) is { } ruta)
                // Lo que sale de un sobrante o marcaste a mano no ocupa inventario (antes se apartaba igual y no se sugería vender nada)
                foreach (var n in GeneradorRuta.Recorrer(ruta).Where(n => n.Id > 0 && n.Tienes > 0 && !n.Reutilizado && !n.Manual && !n.Registrado))   // 0.9.14: también el propio objetivo (antes, siguiendo 250 monedas místicas, sugería vender las 120 que llevabas)
                    r[n.Id] = r.GetValueOrDefault(n.Id) + n.Tienes;
        return r;
    }

    /// <summary>Lo que conviene vender: comerciable, que no piden tus metas y que no marcaste como «no vender».</summary>
    /// <summary>
    /// A cuánto ponerlo a la venta para que se venda: 1 c por debajo de la venta más barata, pero nunca más de un 25 % sobre la mejor
    /// oferta de compra (lo que de verdad se paga) ni por debajo de ella.
    /// </summary>
    public static int PrecioPoner(PrecioBazar p)
    {
        if (p.Venta <= 0) return (int)Math.Floor(p.Compra * PrecioBazar.HorquillaNormal);
        if (p.Compra <= 0) return Math.Max(1, p.Venta - 1);
        return Math.Max(p.Compra + 1, (int)Math.Min(p.Venta - 1L, (long)Math.Floor(p.Compra * PrecioBazar.HorquillaNormal)));
    }

    /// <summary>
    /// Qué hacer con lo que te sobra, con precios: «véndelo ya: te pagan X c/u» o «ponlo a la venta a X c/u» (y cuánto más te da).
    /// Antes solo decía «ponerlo a la venta te da bastante más», sin decir a cuánto.
    /// </summary>
    public static string MotivoVenta(PrecioBazar p, int guardar, int n)
    {
        string M(long c) => Objetivos.GeneradorRuta.Moneda(c);
        int poner = PrecioPoner(p);
        // 0.9.16: las dos cuentas con las mismas unidades (vender ya cuenta como mucho lo que piden desde la 0.9.11; antes salía
        // «ponlo a la venta: ~82.800 c más» comparando 120 con 1.000)
        int m = Math.Max(1, Math.Min(n, p.Demanda));
        long ya = p.NetoRapido(m), aLaVenta = (long)Math.Floor(poner * 0.85) * m;
        var guarda = guardar > 0 ? $"guardas {guardar} para tus metas · " : "";
        if (p.Compra <= 0) return guarda + $"nadie pide ahora: ponlo a la venta a {M(poner)} c/u";
        if (p.PocaDemanda) return guarda + $"poca demanda: ponlo a la venta a {M(poner)} c/u";
        if (p.HorquillaAncha) return guarda + $"ponlo a la venta a {M(poner)} c/u (piden {M(p.Venta)}, pero casi nadie lo paga)";
        if (aLaVenta - ya > p.Compra * 0.1 * m) return guarda + $"ponlo a la venta a {M(poner)} c/u: ~{M(aLaVenta - ya)} más que venderlo ya";
        // 3.8: la media de verdad al vender esa cantidad, si la mejor oferta no da para todo
        long media = (long)Math.Round(ya / 0.85 / m);
        return guarda + (media < p.Compra * 0.97 ? $"véndelo ya: la mejor oferta es {M(p.Compra)}, pero por {m:N0} sale a ~{M(media)} c/u" : $"véndelo ya: te pagan {M(p.Compra)} c/u");
    }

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
            long valor = Math.Max(x.Precio.NetoRapido(sobran), x.Precio.Compra <= 0 ? x.Precio.NetoRealista(sobran) : 0);
            if (valor < minimo) continue;
            r.Add(new VentaSugerida(x with { Cantidad = sobran }, sobran, MotivoVenta(x.Precio, guardar, sobran)));
        }
        return r.OrderByDescending(x => x.Valor.Rapido).ToList();
    }

    // ---------------- fabricar para ganar oro ----------------

    /// <summary>
    /// Recetas que tus personajes pueden fabricar y que dejan beneficio: venta (menos 15 %) menos lo que cuestan sus ingredientes
    /// comprados al instante (o en un vendedor por oro, si sale más barato).
    /// </summary>
    /// <summary>«Sastre / Peletero 400»; con más de 3 disciplinas, «cualquier disciplina (9) 400» (antes salía la lista entera de nueve).</summary>
    public static string TextoDisciplinas(IReadOnlyCollection<string> disciplinas, int nivel) =>
        (disciplinas.Count > 3 ? $"cualquier disciplina ({disciplinas.Count})" : string.Join(" / ", disciplinas.Select(d => Interfaz.Textos.Disciplinas.GetValueOrDefault(d, d)))) + $" {nivel}";

    public static async Task<List<Rentable>> Rentables(bool todas, IProgress<double>? avance = null)
    {
        var cat = Estado.Catalogo; var c = Estado.Cuenta;
        if (cat is null) return new();
        var recetas = cat.Recetas.Where(r => !r.Forja && r.Ingredientes.Length > 0 && cat.Buscar(r.Salida) is { Ligado: false }
                                            && (todas || c is null || r.Disciplinas.Any(d => c.MejorNivel(d) >= r.Nivel))).ToList();
        bool PuedeHacer(Receta x) => !x.Forja && x.Ingredientes.Length > 0 && (todas || c is null || x.Disciplinas.Any(d => c.MejorNivel(d) >= x.Nivel));
        // Precios de los ingredientes y de los de sus intermedios (hasta 3 niveles: mineral → lingote → pieza → objeto)
        var ids = new HashSet<int>(recetas.SelectMany(r => r.Ingredientes.Select(i => i.Id).Append(r.Salida)));
        var nivel = ids.ToList();
        for (int n = 0; n < 3 && nivel.Count > 0; n++)
        {
            var sig = nivel.SelectMany(id => cat.RecetasDe.GetValueOrDefault(id) ?? new()).Where(PuedeHacer)
                .SelectMany(x => x.Ingredientes.Select(i => i.Id)).Where(ids.Add).ToList();
            nivel = sig;
        }
        var precios = await Bazar.Precios(ids, avance);
        // El cálculo (miles de recetas con sus intermedios) va fuera del hilo de la ventana: antes la congelaba al abrir
        // «Fabricar para ganar» o el resumen de Oro
        var reservado = c is null ? new Dictionary<int, int>() : Reservado();   // en el hilo de la ventana (usa las rutas)
        return await Task.Run(() => CalcularRentables(cat, c, recetas, precios, PuedeHacer, reservado));
    }

    private static List<Rentable> CalcularRentables(Catalogo cat, DatosCuenta? c, List<Receta> recetas, Dictionary<int, PrecioBazar> precios, Func<Receta, bool> PuedeHacer,
        IReadOnlyDictionary<int, int> reservado)
    {
        // Un intermedio solo cuenta como fabricable si tu cuenta ya conoce la receta o no hace falta hoja (se descubre o es automática)
        var conocidas = c?.RecetasConocidas;
        var calc = new CosteFabricar(cat, precios, x => PuedeHacer(x) && (conocidas is null || conocidas.Contains(x.Id) || !cat.HojaDeReceta.ContainsKey(x.Id)));
        long? Coste(int id) => calc.Coste(id, false);
        var r = new List<Rentable>();
        foreach (var rec in recetas)
        {
            if (!precios.TryGetValue(rec.Salida, out var ps) || ps.Venta == 0) continue;
            long coste = 0, conOrdenes = 0; bool ok = true;
            var fabricados = new List<string>();
            foreach (var i in rec.Ingredientes)
            {
                if (Coste(i.Id) is not long u) { ok = false; break; }
                coste += u * i.Cantidad;
                conOrdenes += (calc.Coste(i.Id, true) ?? u) * i.Cantidad;
                fabricados.AddRange(calc.Fabricados(i.Id));
            }
            if (!ok || coste <= 0) continue;
            // Antes contaba todo lo que tienes: «Fabrica lingotes, 125 veces» con el mineral que aparta tu legendaria
            int puedes = c is null ? 0 : rec.Ingredientes.Min(i => Math.Max(0, c.Cantidad(i.Id) - c.NoVendibles(i.Id) - reservado.GetValueOrDefault(i.Id)) / Math.Max(1, i.Cantidad));
            string disc = TextoDisciplinas(rec.Disciplinas, rec.Nivel);
            // Mercado flojo: casi nadie compra, o el precio de venta dobla al de compra (el beneficio sería de papel)
            bool flojo = ps.PocaDemanda || ps.Compra == 0 || ps.Venta > ps.Compra * 2;
            // Coste de oportunidad: lo que te darían hoy tus materiales si los vendieras a la mejor oferta (menos el 15 %)
            long oportunidad = rec.Ingredientes.Sum(i => precios.TryGetValue(i.Id, out var pi) ? pi.NetoRapido(i.Cantidad) : 0);
            // ¿La cuenta conoce la receta? Si no, con qué hoja se aprende (o si se descubre en la estación)
            int hoja = 0; bool descubrir = false;
            if (rec.Id > 0 && conocidas is not null && !conocidas.Contains(rec.Id))
            {
                if (cat.HojaDeReceta.TryGetValue(rec.Id, out var h)) hoja = h;
                else descubrir = cat.RecetasPorDescubrir.Contains(rec.Id);
            }
            r.Add(new Rentable(rec, cat.Buscar(rec.Salida)!, coste, ps.NetoRealista(rec.Cantidad), ps.NetoRapido(rec.Cantidad), puedes, disc, ps.PocaDemanda, flojo, oportunidad,
                ps.NetoVenta(rec.Cantidad), ps.HorquillaAncha)
            { Fabricados = fabricados.Distinct().ToList(), CosteConOrdenes = Math.Min(coste, conOrdenes), Hoja = hoja, PorDescubrir = descubrir, Precio = ps });
        }
        return r.Where(x => x.Beneficio > 0).OrderByDescending(x => x.Beneficio).ToList();
    }

    // ---------------- monedas ----------------

    /// <summary>
    /// Cuánto oro vale cada moneda de tu cartera: la mejor compra en un vendedor (solo por esa moneda) de algo que se vende en el Bazar.
    /// </summary>
    // El valor de la cartera se usa en Resumen y en Gemas y monedas: se calcula una vez cada 5 minutos (o si cambia la cuenta)
    private static (DateTime fecha, DatosCuenta cuenta, List<ValorMoneda> lista)? _monedas;

    public static async Task<List<ValorMoneda>> ValorMonedas(IProgress<double>? avance = null)
    {
        var cat = Estado.Catalogo; var c = Estado.Cuenta;
        if (cat is null || c is null) return new();
        if (_monedas is { } ya && ReferenceEquals(ya.cuenta, c) && DateTime.Now - ya.fecha < Bazar.Validez) return ya.lista;
        var lista = await CalcularMonedas(cat, c, avance);
        _monedas = (DateTime.Now, c, lista);
        return lista;
    }

    private static async Task<List<ValorMoneda>> CalcularMonedas(Catalogo cat, DatosCuenta c, IProgress<double>? avance)
    {
        var monedas = ClienteGw2.MonedasCache ?? await ClienteGw2.Monedas();
        // Ofertas: las tiendas de cada moneda que vienen con la app (de la wiki) + los vendedores consultados para tus rutas
        var candidatos = TiendasMonedas.Ofertas()
            .Concat(cat.Vendedores.SelectMany(kv => kv.Value
                .Where(v => v.Coste.Length is 1 or 2 && v.Coste.Count(p => p.Moneda > 1) == 1 && v.Coste.All(p => p.Moneda >= 1))
                .Select(v => new TiendasMonedas.Oferta(v.Coste.First(p => p.Moneda > 1).Moneda, kv.Key, v.Coste.First(p => p.Moneda > 1).Valor,
                    v.Coste.FirstOrDefault(p => p.Moneda == 1)?.Valor ?? 0, Math.Max(1, v.Cantidad)))))
            .Where(x => x.Valor > 0 && cat.Buscar(x.Id) is { Ligado: false } && c.Cartera.Any(w => w.id == x.Moneda))
            .Distinct().ToList();
        // 1.2: la aclamación astral (63) se convierte en la tienda de la Bóveda, con lo que te queda por comprar de cada oferta
        // (solo tu tienda de verdad: las ofertas de aclamación de la wiki pueden ser de otras temporadas)
        var boveda = AclamacionComoOfertas(cat, c);
        candidatos.RemoveAll(x => x.Moneda == AclamacionAstral);
        candidatos.AddRange(boveda.Keys);
        var precios = await Bazar.Precios(candidatos.Select(x => x.Id), avance);
        var r = new List<ValorMoneda>();
        // Sin oro ni gemas (el cambio de gemas tiene su propia sección)
        foreach (var (id, tienes) in c.Cartera.Where(w => w.id is not 1 and not 4 && w.valor > 0))
        {
            var opciones = OpcionesMoneda(candidatos.Where(x => x.Moneda == id), precios, i => cat.Buscar(i)?.Nombre ?? "");
            var m = monedas.GetValueOrDefault(id);
            if (id == AclamacionAstral)
            {
                // Con lo que te queda por comprar de cada oferta; el valor es lo que sacarías de verdad con tu aclamación, de mejor a
                // peor (una oferta de 1 compra no puede dar valor a 1.300 puntos)
                opciones = opciones.Select(o => o with { Limite = boveda.Where(b => b.Key.Id == o.Id && b.Key.Valor == o.Moneda && b.Key.Cantidad == o.Cantidad).Sum(b => b.Value) })
                    .Where(o => o.Limite > 0).ToList();
                var (cobre, usada) = ValorAclamacion(opciones, tienes);
                r.Add(new ValorMoneda(id, m?.Nombre ?? $"Moneda {id}", m?.Icono ?? "", tienes, usada > 0 ? cobre / usada : 0, opciones.FirstOrDefault()?.Nombre ?? "")
                    { Opciones = opciones.Take(10).ToList() });
                continue;
            }
            // El valor de referencia es la mediana de las 5 mejores: un solo objeto con datos raros no dispara el valor
            var top = opciones.DistinctBy(o => o.Id).Take(5).ToList();
            var mediana = top.Count == 0 ? null : top[top.Count / 2];
            r.Add(new ValorMoneda(id, m?.Nombre ?? $"Moneda {id}", m?.Icono ?? "", tienes, mediana?.CobrePorUnidad ?? 0, mediana?.Nombre ?? "")
                { Opciones = opciones.DistinctBy(o => o.Id).Take(10).ToList() });
        }
        return r.OrderByDescending(x => x.CobrePorUnidad * x.Tienes).ToList();
    }

    public const int AclamacionAstral = 63;

    /// <summary>1.2: el cobre que sacarías gastando «tienes» de mejor a peor oferta (con sus límites) y la aclamación que usarías.</summary>
    internal static (double cobre, long usada) ValorAclamacion(IEnumerable<Conversion> opciones, long tienes)
    {
        double cobre = 0; long usada = 0;
        foreach (var o in opciones.OrderByDescending(x => x.CobrePorUnidad))
        {
            long veces = o.Compras(tienes - usada);
            if (veces <= 0) continue;
            usada += veces * o.Moneda; cobre += veces * o.Moneda * o.CobrePorUnidad;
        }
        return (cobre, usada);
    }

    /// <summary>
    /// 1.2: las ofertas de la Bóveda que aún puedes comprar y no quedan ligadas, como ofertas de la moneda 63, con las veces que quedan.
    /// </summary>
    internal static Dictionary<TiendasMonedas.Oferta, int> AclamacionComoOfertas(Catalogo cat, DatosCuenta c)
    {
        var r = new Dictionary<TiendasMonedas.Oferta, int>();
        foreach (var o in c.TiendaBoveda.Where(o => o.Quedan > 0 && o.Coste > 0 && o.Cantidad > 0 && cat.Buscar(o.Objeto) is { Ligado: false }))
        {
            var k = new TiendasMonedas.Oferta(AclamacionAstral, o.Objeto, o.Coste, 0, o.Cantidad);
            r[k] = r.GetValueOrDefault(k) + Math.Min(o.Quedan, 1_000);   // sin límite: Quedan es enorme; con 1.000 basta
        }
        return r;
    }

    /// <summary>Una forma de ganar oro hoy (Oro → Resumen): cuánto da, cuándo lo cobras y en qué sección se hace.</summary>
    public sealed record Idea(string Icono, string Titulo, string Detalle, long Oro, string Cuando, string? Seccion);

    /// <summary>Oro que puedes sacar de verdad de una moneda: con lo que tienes y sin vender más de 1 de cada 10 que se piden.</summary>
    public static long Convertible(ValorMoneda m) => m.Mejor is { } b ? (long)(Math.Min(m.Tienes, b.Compras(m.Tienes) * (long)b.Moneda) * b.CobrePorUnidad) : 0;

    /// <summary>
    /// Las conversiones de una moneda que dejan oro, de mejor a peor. Solo mercados de verdad: al menos 100 pedidos y una venta que no
    /// dobla la compra. El oro que cobra el vendedor se descuenta; lo que se vende, a la mejor oferta de compra y sin el 15 %.
    /// </summary>
    public static List<Conversion> OpcionesMoneda(IEnumerable<TiendasMonedas.Oferta> ofertas, IReadOnlyDictionary<int, PrecioBazar> precios, Func<int, string> nombre) =>
        ofertas.Select(o => precios.TryGetValue(o.Id, out var p) && p.Compra > 0 && p.Demanda >= 100 && p.Venta <= p.Compra * 2
                ? new Conversion(o.Id, nombre(o.Id), o.Valor, o.Oro, o.Cantidad, (Math.Floor(p.Compra * 0.85) * o.Cantidad - o.Oro) / o.Valor, p.Demanda)
                : null)
            .OfType<Conversion>().Where(x => x.CobrePorUnidad > 0)
            .OrderByDescending(x => x.CobrePorUnidad).ToList();
}

/// <summary>Una oferta de la tienda de la Bóveda con el oro que te da por cada punto de aclamación astral.</summary>
public sealed record OroBoveda(OfertaBoveda Oferta, Objeto? Objeto, long OroPorCompra, double OroPorAclamacion, string Como);

public static class TiendaBoveda
{
    public sealed record Pista(int Id, int Unidades, int Aclamacion, long Ahorro);

    /// <summary>
    /// De lo que te falta comprar en el Bazar (id, unidades, precio), lo que puedes sacar de la tienda de la Bóveda con la aclamación
    /// que tienes, empezando por lo que más oro ahorra por cada punto. Respeta lo que te queda por comprar de cada oferta.
    /// </summary>
    public static List<Pista> Ahorro(DatosCuenta c, IEnumerable<(int id, int faltan, int precio)> compras)
    {
        int aclamacion = Aclamacion(c);
        return Ahorro(c, compras, ref aclamacion, new Dictionary<OfertaBoveda, int>());
    }

    public static int Aclamacion(DatosCuenta c) => (int)Math.Min(int.MaxValue, c.Cartera.FirstOrDefault(w => w.id == 63).valor);

    /// <summary>
    /// Igual, pero con la aclamación y las compras de cada oferta que ya se llevaron otros objetivos de más prioridad
    /// (antes cada objetivo contaba con toda tu aclamación: dos objetivos podían «gastar» 189 + 450 de 450).
    /// </summary>
    public static List<Pista> Ahorro(DatosCuenta c, IEnumerable<(int id, int faltan, int precio)> compras, ref int aclamacion, Dictionary<OfertaBoveda, int> usadas)
    {
        var r = new List<Pista>();
        var opciones = compras.SelectMany(x => c.TiendaBoveda.Where(o => o.Objeto == x.id && o.Quedan - usadas.GetValueOrDefault(o) > 0 && o.Coste > 0 && o.Cantidad > 0)
                .Select(o => (x, o, porPunto: (double)x.precio * o.Cantidad / o.Coste)))
            .OrderByDescending(t => t.porPunto).ToList();
        var hechos = new HashSet<int>();
        foreach (var (x, o, _) in opciones)
        {
            if (hechos.Contains(x.id)) continue;   // una oferta por objeto (la mejor que te alcance)
            int veces = Math.Min(Math.Min(o.Quedan - usadas.GetValueOrDefault(o), aclamacion / o.Coste), (x.faltan + o.Cantidad - 1) / o.Cantidad);
            // Antes se daba el objeto por visto aunque no alcanzara, y otra oferta más pequeña del mismo nunca se miraba
            if (veces <= 0) continue;
            hechos.Add(x.id);
            int unidades = Math.Min(x.faltan, veces * o.Cantidad);
            r.Add(new Pista(x.id, unidades, veces * o.Coste, (long)unidades * x.precio));
            aclamacion -= veces * o.Coste;
            usadas[o] = usadas.GetValueOrDefault(o) + veces;
        }
        return r;
    }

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
            // Se cuentan como mucho 1 de cada 10 que se piden: 250 unidades de algo que piden 3 no se venden (antes contaban todas)
            if (obj is { Ligado: false } && precios.TryGetValue(o.Objeto, out var p) && p.Compra > 0)
            {
                int vendibles = Math.Min(o.Cantidad, Math.Max(1, p.Demanda / 10));
                oro = p.NetoRapido(vendibles);
                como = vendibles < o.Cantidad ? $"vendiéndolo ya en el Bazar (solo {vendibles} de {o.Cantidad}: hay poca demanda)" : "vendiéndolo ya en el Bazar";
            }
            else if (obj is not null && OfertaBoveda.OroDeSaco(obj.Nombre) is long s) { oro = s * o.Cantidad; como = "oro directo"; }
            else continue;
            r.Add(new OroBoveda(o, obj, oro, oro / (double)o.Coste, como));
        }
        return r.OrderByDescending(x => x.OroPorAclamacion).ToList();
    }
}
