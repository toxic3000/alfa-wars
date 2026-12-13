using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Guias;

namespace AlfaWars.Comercio;

/// <summary>Precio en el Bazar: la mejor oferta de compra, la venta más barata y cuántos hay de cada lado.</summary>
public sealed record PrecioBazar(int Id, int Compra, int Venta, int Demanda, int Oferta, DateTime Fecha)
{
    /// <summary>Lo que te llevas si vendes ya a la mejor oferta (menos el 15 % de comisión).</summary>
    // 0.9.11: como mucho lo que piden (antes 1.000 trofeos con 120 pedidos se contaban como si se vendieran los 1.000 a la mejor oferta)
    /// <remarks>3.8: si se leyeron las ofertas (cantidades grandes), recorriéndolas de la mejor a la peor; si no, todo a la mejor.</remarks>
    public long NetoRapido(int n) => n > 1 && Bazar.Ofertas(Id) is { } o ? Bazar.VenderYa(o, n).neto : (long)Math.Floor((long)Compra * Math.Min(n, Math.Max(0, Demanda)) * 0.85);
    /// <summary>Lo que te llevas si pones a la venta al precio más barato (menos el 15 %).</summary>
    public long NetoVenta(int n) => (long)Math.Floor((long)Venta * n * 0.85);
    /// <summary>
    /// Beneficio de comprar con orden y revender, por unidad, a un precio que de verdad se paga (<see cref="VentaRealista"/>):
    /// en un mercado con mucha distancia entre compra y venta, el precio más bajo que se pide no es el que se paga.
    /// </summary>
    public int Margen => Compra <= 0 || Venta <= 0 ? 0 : (int)Math.Floor(VentaRealista * 0.85) - Compra;
    /// <summary>Lo mismo, pero vendiendo al precio más bajo que se pide ahora (el «de papel» si la distancia es grande).</summary>
    public int MargenListado => (int)Math.Floor(Venta * 0.85) - Compra;
    public bool PocaDemanda => Demanda < 50;

    /// <summary>
    /// En un mercado sano la venta más barata está poco por encima de la mejor compra (5-15 %). Si está mucho más arriba,
    /// ese precio lo pide alguien, pero no es lo que se paga: se cuenta como mucho un 25 % sobre la mejor oferta de compra.
    /// </summary>
    public const double HorquillaNormal = 1.25;
    /// <summary>La venta más barata está a más de un 25 % de la mejor compra: venderlo a ese precio puede tardar mucho.</summary>
    public bool HorquillaAncha => Compra > 0 && Venta > Compra * HorquillaNormal;
    /// <summary>Precio de venta con el que contar: la venta más barata, sin pasar de un 25 % sobre la mejor compra.</summary>
    public int VentaRealista => Venta == 0 ? Compra : Compra == 0 ? Venta : (int)Math.Min(Venta, Math.Floor(Compra * HorquillaNormal));
    /// <summary>Lo que te llevas poniéndolo a la venta a un precio que de verdad se paga (menos el 15 %).</summary>
    public long NetoRealista(int n) => (long)Math.Floor((long)VentaRealista * n * 0.85);
}

public sealed record Orden(int Id, int Precio, int Cantidad, DateTime Creada, bool Compra);
public sealed record Transaccion(int Id, int Precio, int Cantidad, DateTime Fecha, bool Compra);

/// <summary>Cliente del Bazar: precios en lotes de 200 con caché de 5 minutos, órdenes, historial y cambio de gemas.</summary>
public static class Bazar
{
    private static readonly HttpClient Http = Api.HttpApi.Crear(30);
    private static readonly Dictionary<int, PrecioBazar> _precios = CargarGuardados();
    private static DateTime _guardado = DateTime.MinValue;
    /// <summary>¿La última consulta falló? (se están usando los precios guardados)</summary>
    public static bool SinConexion { get; private set; }

    /// <summary>
    /// Cortocircuito: si el Bazar falla (sin red, caído, 5xx), no se vuelve a intentar hasta pasado 1 minuto.
    /// Sin esto, leer el Bazar entero sin conexión eran 145 consultas fallando una tras otra (y, si la API se cuelga, 30 s cada una).
    /// </summary>
    private static DateTime _caidoHasta = DateTime.MinValue;
    public static bool EnPausa => DateTime.UtcNow < _caidoHasta;   // 0.9.12: UTC (con el cambio de hora, 1 minuto eran 61)
    private static void Fallo() { SinConexion = true; _caidoHasta = DateTime.UtcNow.AddMinutes(1); }

    private static string RutaGuardados => Path.Combine(Rutas.Datos, "precios-bazar.json");

    /// <summary>
    /// Plan B: los últimos precios buenos se guardan en el PC. Al arrancar se leen (para no esperar a la API) y, si la API
    /// falla, se siguen usando, con su hora. Solo se guardan los de los últimos 7 días.
    /// </summary>
    private static Dictionary<int, PrecioBazar> CargarGuardados()
    {
        try
        {
            var l = ArchivoSeguro.LeerBytes(RutaGuardados, LeerCompacto);
            var r = new Dictionary<int, PrecioBazar>(l?.Count ?? 0);
            var limite = DateTime.Now.AddDays(-7);
            if (l is not null) foreach (var p in l) if (p.Fecha > limite) r.TryAdd(p.Id, p);
            return r;
        }
        catch { return new(); }
    }

    /// <summary>
    /// Formato en disco: una fila de 6 números por objeto [id, compra, venta, piden, ofrecen, minuto] (con el Bazar entero
    /// son ~28.000 objetos: 1 MB en vez de 6). También lee el formato de la 0.5.6 (lista de objetos con nombre).
    /// </summary>
    public static List<PrecioBazar>? LeerCompacto(string t) => LeerCompacto(System.Text.Encoding.UTF8.GetBytes(t));

    /// <summary>
    /// Se lee con <see cref="Utf8JsonReader"/> sobre los bytes, sin JsonDocument: con el Bazar entero (29.000 precios),
    /// JsonDocument dejaba ~10 MB retenidos en búferes alquilados; así se queda en lo que ocupan los precios.
    /// </summary>
    public static List<PrecioBazar>? LeerCompacto(byte[] bytes)
    {
        int i = 0;
        while (i < bytes.Length && (bytes[i] is (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t' or 0xEF or 0xBB or 0xBF)) i++;
        if (i < bytes.Length && bytes[i] == (byte)'[') return JsonSerializer.Deserialize<List<PrecioBazar>>(bytes.AsSpan(i));   // formato de la 0.5.6
        var r = new List<PrecioBazar>(32_000);
        var lector = new Utf8JsonReader(bytes.AsSpan(i));   // sin el BOM ni los espacios del principio
        Span<long> f = stackalloc long[6];
        // Busca la propiedad «p» y lee cada fila [id, compra, venta, piden, ofrecen, minuto]
        while (lector.Read())
            if (lector.TokenType == JsonTokenType.PropertyName && lector.ValueTextEquals("p")) break;
        if (!lector.Read() || lector.TokenType != JsonTokenType.StartArray) return null;
        while (lector.Read() && lector.TokenType == JsonTokenType.StartArray)
        {
            int n = 0;
            while (lector.Read() && lector.TokenType == JsonTokenType.Number) { if (n < 6) f[n] = lector.GetInt64(); n++; }
            if (n >= 6) r.Add(new PrecioBazar((int)f[0], (int)f[1], (int)f[2], (int)f[3], (int)f[4], DateTime.UnixEpoch.AddMinutes(f[5]).ToLocalTime()));
        }
        return r;
    }

    public static string EscribirCompacto(IEnumerable<PrecioBazar> precios)
    {
        var sb = new System.Text.StringBuilder("{\"v\":2,\"p\":[");
        bool primero = true;
        foreach (var p in precios)
        {
            if (!primero) sb.Append(',');
            primero = false;
            long minuto = (long)(p.Fecha.ToUniversalTime() - DateTime.UnixEpoch).TotalMinutes;
            sb.Append('[').Append(p.Id).Append(',').Append(p.Compra).Append(',').Append(p.Venta).Append(',').Append(p.Demanda).Append(',').Append(p.Oferta).Append(',').Append(minuto).Append(']');
        }
        return sb.Append("]}").ToString();
    }

    /// <summary>Al arrancar: las rutas usan ya los precios guardados (luego se renuevan con la API).</summary>
    public static int SembrarRutas()
    {
        lock (_precios)
        {
            foreach (var p in _precios.Values) if (p.Venta > 0) Estado.Precios.TryAdd(p.Id, p.Venta);
            return _precios.Count;
        }
    }

    /// <summary>Guarda los precios en el PC (como mucho una vez por minuto, sin frenar la ventana).</summary>
    private static void Guardar()
    {
        if (DateTime.Now - _guardado < TimeSpan.FromMinutes(1)) return;
        _guardado = DateTime.Now;
        List<PrecioBazar> copia;
        lock (_precios) copia = _precios.Values.ToList();
        _ = Task.Run(() =>
        {
            try { ArchivoSeguro.Escribir(RutaGuardados, EscribirCompacto(copia)); }
            catch (Exception ex) { Registro.Escribir("precios-bazar.json: " + ex.Message); }
        });
    }
    private static readonly SemaphoreSlim Turno = new(4);
    public static readonly TimeSpan Validez = TimeSpan.FromMinutes(5);

    public static PrecioBazar? Precio(int id) { lock (_precios) return _precios.GetValueOrDefault(id); }
    /// <summary>Los objetos de los que hay precio guardado (plan B si no se puede pedir la lista del Bazar).</summary>
    public static List<int> Guardados() { lock (_precios) return _precios.Keys.ToList(); }
    public static DateTime? UltimaActualizacion { get { lock (_precios) return _precios.Count == 0 ? null : _precios.Values.Max(p => p.Fecha); } }

    /// <summary>Pide los precios que falten o estén viejos (lotes de 200, 4 a la vez). Lo que no se vende queda con 0.</summary>
    public static async Task<Dictionary<int, PrecioBazar>> Precios(IEnumerable<int> ids, IProgress<double>? avance = null)
    {
        var lista = ids.Where(i => i > 0).Distinct().ToList();
        List<int> pedir;
        lock (_precios) pedir = lista.Where(i => !_precios.TryGetValue(i, out var p) || DateTime.Now - p.Fecha > Validez).ToList();
        int hechos = 0, bien = 0;
        var lotes = pedir.Chunk(200).ToList();
        await Task.WhenAll(lotes.Select(async lote =>
        {
            await Turno.WaitAsync();
            try
            {
                if (EnPausa) { SinConexion = true; return; }   // ya falló hace poco: se usan los guardados
                using var res = await Http.GetAsync("commerce/prices?ids=" + string.Join(',', lote));
                var ahora = DateTime.Now;
                // 200/206: lo que no viene no se vende; 404: ninguno se vende. Cualquier otro error (la API caída, 500, 503…):
                // NO se toca nada y se siguen usando los precios que ya había (antes se ponían todos a 0, como si no se vendieran)
                bool respuesta = res.IsSuccessStatusCode || (int)res.StatusCode is 206 or 404;
                if (!respuesta) { Fallo(); return; }
                var leidos = new List<PrecioBazar>();
                if (res.IsSuccessStatusCode || (int)res.StatusCode == 206)
                {
                    using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                    foreach (var p in doc.RootElement.EnumerateArray())
                    {
                        if (!p.TryGetProperty("buys", out var b) || !p.TryGetProperty("sells", out var s) || !p.TryGetProperty("id", out var idp)) continue;
                        int id = idp.GetInt32();
                        leidos.Add(new PrecioBazar(id, b.GetProperty("unit_price").GetInt32(), s.GetProperty("unit_price").GetInt32(),
                            b.GetProperty("quantity").GetInt32(), s.GetProperty("quantity").GetInt32(), ahora));
                    }
                }
                lock (_precios)
                {
                    foreach (var i in lote) _precios[i] = new PrecioBazar(i, 0, 0, 0, 0, ahora);   // lo que no viene no se vende
                    foreach (var p in leidos) _precios[p.Id] = p;
                }
                Interlocked.Increment(ref bien);
            }
            catch (Exception ex) { bool ya = EnPausa; Fallo(); if (!ya) Registro.Escribir("Bazar (precios): " + ex.Message); }
            finally { Turno.Release(); avance?.Report(Interlocked.Increment(ref hechos) / (double)Math.Max(1, lotes.Count)); }
        }));
        // «Sin conexión» se decide al final con todos los lotes (antes lo decidía el último que acabara, aunque otros fallaran)
        if (lotes.Count > 0) SinConexion = bien < lotes.Count;
        if (pedir.Count > 0) Guardar();
        // También alimentan la caché que usan las rutas
        lock (_precios)
        {
            foreach (var i in lista) if (_precios.TryGetValue(i, out var p)) Estado.Precios[i] = p.Venta;
            return lista.Where(_precios.ContainsKey).ToDictionary(i => i, i => _precios[i]);
        }
    }

    // ---- 3.8: ofertas de compra de verdad, para cantidades grandes
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, (DateTime fecha, List<(int precio, int cantidad)> ofertas)> _ofertas = new();
    private static readonly TimeSpan ValenOfertas = TimeSpan.FromMinutes(15);
    /// <summary>Las ofertas de compra leídas hace poco (null: no se han leído).</summary>
    public static List<(int precio, int cantidad)>? Ofertas(int id) => _ofertas.TryGetValue(id, out var x) && DateTime.UtcNow - x.fecha < ValenOfertas ? x.ofertas : null;
    internal static void PonerOfertas(int id, List<(int precio, int cantidad)> l) => _ofertas[id] = (DateTime.UtcNow, l);

    /// <summary>Lo que te dan vendiendo <paramref name="n"/> ahora mismo, ya sin el 15 %: llena la mejor oferta, luego la siguiente… Y cuántos se venden.</summary>
    public static (long neto, int vendidos) VenderYa(IEnumerable<(int precio, int cantidad)> ofertas, int n)
    {
        long bruto = 0; int quedan = n;
        foreach (var (precio, cantidad) in ofertas.OrderByDescending(o => o.precio))
        {
            if (quedan <= 0) break;
            int k = Math.Min(quedan, cantidad);
            bruto += (long)precio * k; quedan -= k;
        }
        return ((long)Math.Floor(bruto * 0.85), n - Math.Max(0, quedan));
    }

    /// <summary>De cuáles merece la pena leer las ofertas: varios de algo y que, a la mejor oferta, valgan al menos 1 de oro.</summary>
    internal static List<int> ParaMirarOfertas(IEnumerable<(PrecioBazar precio, int n)> l) =>
        l.Where(x => x.n >= 10 && (long)x.precio.Compra * Math.Min(x.n, x.precio.Demanda) >= 10_000).OrderByDescending(x => (long)x.precio.Compra * Math.Min(x.n, x.precio.Demanda))
            .Select(x => x.precio.Id).Distinct().Take(400).ToList();

    /// <summary>Lee las ofertas de las cantidades grandes (de 200 en 200). Si falla, se queda la cuenta de siempre.</summary>
    public static async Task LeerOfertas(IEnumerable<(PrecioBazar precio, int n)> l)
    {
        foreach (var lote in ParaMirarOfertas(l).Where(id => Ofertas(id) is null).Chunk(200))
        {
            if (EnPausa) return;
            try
            {
                using var doc = JsonDocument.Parse(await Http.GetStringAsync("commerce/listings?ids=" + string.Join(",", lote)));
                foreach (var e in doc.RootElement.EnumerateArray())
                    PonerOfertas(e.GetProperty("id").GetInt32(), e.GetProperty("buys").EnumerateArray().Select(x => (x.GetProperty("unit_price").GetInt32(), x.GetProperty("quantity").GetInt32())).ToList());
            }
            catch (Exception ex) { Registro.Escribir("Bazar (ofertas): " + ex.Message); return; }
        }
    }

    /// <summary>Las órdenes más cercanas de compra y de venta de un objeto (profundidad del mercado).</summary>
    public static async Task<(List<(int precio, int cantidad)> compras, List<(int precio, int cantidad)> ventas)> Profundidad(int id)
    {
        try
        {
            using var doc = JsonDocument.Parse(await Http.GetStringAsync($"commerce/listings/{id}"));
            static List<(int, int)> Leer(JsonElement e) => e.EnumerateArray().Take(6).Select(x => (x.GetProperty("unit_price").GetInt32(), x.GetProperty("quantity").GetInt32())).ToList();
            return (Leer(doc.RootElement.GetProperty("buys")), Leer(doc.RootElement.GetProperty("sells")));
        }
        catch { return (new(), new()); }
    }

    // ---------------- cuenta (necesita la API key con permiso tradingpost) ----------------

    private static async Task<JsonDocument> PedirCuenta(string ruta)
    {
        var clave = AlmacenClave.Cargar() ?? throw new InvalidOperationException("Falta tu clave de API: conéctala en Ajustes → 🔑 Clave de API");
        using var req = new HttpRequestMessage(HttpMethod.Get, ruta);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
        req.Headers.Add("X-Schema-Version", "2022-03-23T19:00:00.000Z");
        using var res = await Http.SendAsync(req);
        if ((int)res.StatusCode == 403) throw new InvalidOperationException("Tu clave de API no tiene el permiso «tradingpost» (el del Bazar). Crea otra con ese permiso en account.arena.net/applications y pégala en Ajustes → 🔑 Clave de API.");
        res.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await res.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// Todas las páginas de una lista de la API (de 200 en 200). Sin esto, la API da solo las primeras 50:
    /// quien tiene muchas órdenes o mucho historial veía las cifras cortadas.
    /// </summary>
    internal static async Task<List<T>> TodasLasPaginas<T>(Func<int, Task<List<T>>> pagina, int tamano = 200, int maximo = 50)
    {
        var r = new List<T>();
        for (int i = 0; i < maximo; i++)
        {
            var lote = await pagina(i);
            r.AddRange(lote);
            if (lote.Count < tamano) break;
        }
        return r;
    }

    private static Task<List<T>> Paginas<T>(string ruta, Func<JsonElement, T> leer) => TodasLasPaginas(async i =>
    {
        try
        {
            using var doc = await PedirCuenta($"{ruta}?page_size=200&page={i}");
            return doc.RootElement.EnumerateArray().Select(leer).ToList();
        }
        // Pasarse de la última página da 400/404: eso es el final. Otro error (429, 503, sin red) ya no se toma por «no hay más»:
        // antes cortaba tus órdenes e historial sin avisar y la lista corta se guardaba
        catch (HttpRequestException e) when (i > 0 && e.StatusCode is System.Net.HttpStatusCode.BadRequest or System.Net.HttpStatusCode.NotFound) { return new List<T>(); }
    });

    // Órdenes (1 minuto) e historial (5 minutos): volver a la sección no repite las consultas (antes ~1 s cada vez)
    private static (DateTime fecha, List<Orden> lista)? _ordenes;
    private static (DateTime fecha, List<Transaccion> lista)? _historial;

    /// <summary>1.9: la próxima vez, tus órdenes del Bazar se piden de nuevo (sin tocar el resto de lo que se recuerda de la cuenta).</summary>
    public static void OlvidarOrdenes() => _ordenes = null;

    public static async Task<List<Orden>> Ordenes()
    {
        if (_ordenes is { } ya && DateTime.Now - ya.fecha < TimeSpan.FromMinutes(1)) return ya.lista;
        // Sin conexión: la última lista buena (si la hay), con su hora en OrdenesDe
        if (EnPausa && _ordenes is { } viejas) return viejas.lista;
        // Compras y ventas a la vez
        var partes = await Task.WhenAll(new[] { ("commerce/transactions/current/buys", true), ("commerce/transactions/current/sells", false) }
            .Select(x => Paginas(x.Item1, o => new Orden(o.GetProperty("item_id").GetInt32(), o.GetProperty("price").GetInt32(),
                o.GetProperty("quantity").GetInt32(), o.GetProperty("created").GetDateTime(), x.Item2))));
        var r = partes.SelectMany(x => x).ToList();
        _ordenes = (DateTime.Now, r);
        return r;
    }

    /// <summary>Hora de las órdenes e historial que se están enseñando (para avisar si son de antes de quedarse sin conexión).</summary>
    public static DateTime? OrdenesDe => _ordenes?.fecha;

    /// <summary>Lo que compraste y vendiste en los últimos 90 días.</summary>
    public static async Task<List<Transaccion>> Historial()
    {
        if (_historial is { } ya && DateTime.Now - ya.fecha < TimeSpan.FromMinutes(5)) return ya.lista;
        if (EnPausa && _historial is { } viejo) return viejo.lista;
        var partes = await Task.WhenAll(new[] { ("commerce/transactions/history/buys", true), ("commerce/transactions/history/sells", false) }
            .Select(x => Paginas(x.Item1, o => new Transaccion(o.GetProperty("item_id").GetInt32(), o.GetProperty("price").GetInt32(),
                o.GetProperty("quantity").GetInt32(), o.GetProperty("purchased").GetDateTime(), x.Item2))));
        var r = partes.SelectMany(x => x).OrderByDescending(t => t.Fecha).ToList();
        _historial = (DateTime.Now, r);
        return r;
    }

    /// <summary>Olvida órdenes e historial guardados (al cambiar de clave o pulsar «Actualizar ahora»).</summary>
    public static void OlvidarCuenta() { _ordenes = null; _historial = null; Avisos.OlvidarCuenta(); }

    /// <summary>Una orden propia que ya no es la mejor (te superaron).</summary>
    public static bool Superada(Orden o) => Precio(o.Id) is { } p && (o.Compra ? p.Compra > o.Precio : p.Venta > 0 && p.Venta < o.Precio);

    // ---------------- gemas ----------------

    /// <summary>Cuántas gemas te dan por un oro dado, y a cuánto sale cada gema (cobre).</summary>
    // El cambio de gemas se guarda 1 minuto por consulta (antes, 3 consultas cada vez que se abría Gemas y monedas)
    private static readonly Dictionary<string, (DateTime fecha, long cantidad, int porGema)> _cambio = new();

    private static async Task<(long cantidad, int porGema)?> Cambio(string ruta)
    {
        lock (_cambio) if (_cambio.TryGetValue(ruta, out var ya) && DateTime.Now - ya.fecha < TimeSpan.FromMinutes(1)) return (ya.cantidad, ya.porGema);
        try
        {
            using var doc = JsonDocument.Parse(await Http.GetStringAsync(ruta));
            var r = (doc.RootElement.GetProperty("quantity").GetInt64(), doc.RootElement.GetProperty("coins_per_gem").GetInt32());
            lock (_cambio) _cambio[ruta] = (DateTime.Now, r.Item1, r.Item2);
            return r;
        }
        catch { return null; }
    }

    public static async Task<(int gemas, int cobrePorGema)?> OroAGemas(long cobre)
    {
        if (cobre <= 0) return null;
        return await Cambio($"commerce/exchange/coins?quantity={cobre}") is { } x ? ((int)x.cantidad, x.porGema) : null;
    }

    /// <summary>Cuánto oro (cobre) te dan por unas gemas, y a cuánto se paga cada gema.</summary>
    public static async Task<(long cobre, int cobrePorGema)?> GemasAOro(int gemas) =>
        await Cambio($"commerce/exchange/gems?quantity={gemas}") is { } x ? (x.cantidad, x.porGema) : null;
}

/// <summary>Historial local (en tu PC) del valor de la cuenta, el cambio de gemas y los precios que vigilas.</summary>
public static class Historial
{
    private static string Ruta => Path.Combine(Rutas.Datos, "historial-oro.json");
    private static Datos? _d;

    public sealed class Datos
    {
        public SortedDictionary<string, long> ValorCuenta { get; set; } = new();     // fecha → cobre
        /// <summary>
        /// Fecha → con qué forma de contar se calculó ese valor (0.9.4). Los días sin apuntar son de antes: no se comparan con los de
        /// ahora (en la 0.8.8 lo ligado dejó de contar como vendible y el valor bajó sin que perdieras nada).
        /// </summary>
        public Dictionary<string, int> MetodoValor { get; set; } = new();
        public SortedDictionary<string, int> Gemas { get; set; } = new();            // fecha → cobre por gema (comprando)
        /// <summary>0.9.15: de qué cuenta son los valores (una huella del nombre, no el nombre). Null en archivos de antes.</summary>
        public string? Cuenta { get; set; }
        /// <summary>0.9.16: fecha → huella de la cuenta de ese valor (los de antes no la tienen: cuentan como de la cuenta actual).</summary>
        public Dictionary<string, string> CuentaDia { get; set; } = new();
        public Dictionary<int, SortedDictionary<string, int[]>> Precios { get; set; } = new(); // id → fecha → [compra, venta]
    }

    public static Datos D
    {
        get
        {
            if (_d is not null) return _d;
            _d = AlfaWars.Datos.ArchivoSeguro.Leer(Ruta, t => JsonSerializer.Deserialize<Datos>(t)) ?? new();
            return _d;
        }
    }

    private static string Hoy => DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public static void Guardar()
    {
        try
        {
            foreach (var s in D.Precios.Values) while (s.Count > 90) s.Remove(s.Keys.First());
            while (D.ValorCuenta.Count > 365) D.ValorCuenta.Remove(D.ValorCuenta.Keys.First());
            foreach (var viejo in D.MetodoValor.Keys.Where(k => !D.ValorCuenta.ContainsKey(k)).ToList()) D.MetodoValor.Remove(viejo);
            foreach (var viejo in D.CuentaDia.Keys.Where(k => !D.ValorCuenta.ContainsKey(k)).ToList()) D.CuentaDia.Remove(viejo);
            while (D.Gemas.Count > 365) D.Gemas.Remove(D.Gemas.Keys.First());
            AlfaWars.Datos.ArchivoSeguro.Escribir(Ruta, JsonSerializer.Serialize(D));
        }
        catch (Exception ex) { Registro.Escribir("historial-oro.json: " + ex.Message); }
    }

    /// <summary>La forma de contar el valor de ahora. Súbelo si cambia qué cuenta (así no se compara con días contados de otra forma).</summary>
    public const int MetodoActual = 3;   // 3 (0.9.11): con lo que tienes en el Bazar y «vender ya» como mucho lo que piden

    /// <summary>
    /// 0.9.15: si cambiaste de clave a otra cuenta, los días de la otra no se comparan con esta («desde ayer», «esta semana»): antes
    /// salía una subida o bajada enorme que no era tuya. No se borran: se marcan como contados de otra forma.
    /// </summary>
    public static void DeLaCuenta(string nombre)
    {
        var h = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("alfa:" + nombre)))[..16];
        // 0.9.17: al cambiar de cuenta, los días que aún no dicen de cuál son (de la 0.9.15 o antes) son de la anterior
        if (D.Cuenta is { } antes && antes != h)
            foreach (var dia in D.ValorCuenta.Keys) D.CuentaDia.TryAdd(dia, antes);
        D.Cuenta = h;   // 0.9.16: ya no se borra nada: cada día dice de qué cuenta es (ver Metodos)
    }

    public static void AnotarValor(long cobre) { D.ValorCuenta[Hoy] = cobre; D.MetodoValor[Hoy] = MetodoActual; if (D.Cuenta is { } c) D.CuentaDia[Hoy] = c; Guardar(); }

    /// <summary>0.9.16: la forma de contar de cada día, con 0 en los días de otra cuenta (así no se comparan con la de ahora).</summary>
    public static IReadOnlyDictionary<string, int> Metodos
    {
        get
        {
            var r = new Dictionary<string, int>(D.MetodoValor);
            if (D.Cuenta is { } actual) foreach (var (dia, h) in D.CuentaDia) if (h != actual) r[dia] = 0;
            return r;
        }
    }

    /// <summary>
    /// Cuánto cambió el valor de tu cuenta desde el último día anterior a <paramref name="hoy"/> que se apuntó (null si aún no hay dos días).
    /// <c>dias</c> es cuántos días hace de aquel valor (1 = ayer).
    /// </summary>
    public static (long cambio, int dias)? Cambio(SortedDictionary<string, long> serie, IReadOnlyDictionary<string, int> metodos, DateTime hoy)
    {
        var clave = hoy.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        if (!serie.TryGetValue(clave, out var ahora) || metodos.GetValueOrDefault(clave) != MetodoActual) return null;
        // Solo con días contados igual que hoy
        var antes = serie.Where(x => string.CompareOrdinal(x.Key, clave) < 0 && metodos.GetValueOrDefault(x.Key) == MetodoActual)
            .Select(x => (KeyValuePair<string, long>?)x).LastOrDefault();
        if (antes is not { } a || !DateTime.TryParseExact(a.Key, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var fecha)) return null;
        return (ahora - a.Value, (int)(hoy.Date - fecha.Date).TotalDays);
    }
    /// <summary>
    /// 1.7: el cambio de cada día frente al día anterior apuntado, solo entre días contados de la forma actual (y de esta cuenta):
    /// la diferencia de un día en que cambió la forma de contar no es oro ganado ni perdido.
    /// </summary>
    public static List<(string dia, long cambio)> CambiosDiarios(IReadOnlyList<KeyValuePair<string, long>> dias, IReadOnlyDictionary<string, int> metodos, int actual)
    {
        var r = new List<(string, long)>();
        for (int i = 1; i < dias.Count; i++)
            if (metodos.GetValueOrDefault(dias[i].Key) == actual && metodos.GetValueOrDefault(dias[i - 1].Key) == actual
                && AlfaWars.Datos.Fechas.TryDia(dias[i].Key, out var hoy) && AlfaWars.Datos.Fechas.TryDia(dias[i - 1].Key, out var ayer) && (hoy - ayer).TotalDays == 1)   // días seguidos: no 5 días sin abrir como si fueran uno
                r.Add((dias[i].Key, dias[i].Value - dias[i - 1].Value));
        return r;
    }

    public static void AnotarGemas(int cobrePorGema) { D.Gemas[Hoy] = cobrePorGema; Guardar(); }

    public static void AnotarPrecio(PrecioBazar p)
    {
        var s = D.Precios.TryGetValue(p.Id, out var x) ? x : D.Precios[p.Id] = new();
        s[Hoy] = new[] { p.Compra, p.Venta };
    }

    /// <summary>Cuánto cambió un valor respecto a hace unos días (null si no hay datos de entonces).</summary>
    public static long? Diferencia(SortedDictionary<string, long> serie, int dias, IReadOnlyDictionary<string, int>? metodos = null)
    {
        // 0.9.5: solo días contados igual que hoy (como «desde ayer» en Inicio); si no, la semana salía con una bajada que no era real
        if (metodos is not null)
            serie = new SortedDictionary<string, long>(serie.Where(x => metodos.GetValueOrDefault(x.Key) == MetodoActual).ToDictionary(x => x.Key, x => x.Value));
        if (serie.Count < 2) return null;
        var limite = DateTime.Now.AddDays(-dias).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var antes = serie.Where(x => string.CompareOrdinal(x.Key, limite) <= 0).Select(x => (long?)x.Value).LastOrDefault();
        return antes is long a ? serie.Last().Value - a : null;
    }
}
