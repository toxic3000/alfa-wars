using System.IO;
using System.Net.Http;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Guias;

namespace AlfaWars.Comercio;

/// <summary>
/// Una reventa: pones una orden de compra 1 c por encima de la mejor y, cuando se llena, lo vendes 1 c por debajo de la venta más
/// barata, sin pasar de un 25 % sobre la mejor compra (lo que de verdad se paga). <see cref="Beneficio"/> ya descuenta el 15 %.
/// </summary>
public sealed record Reventa(PrecioBazar Precio, int Pagar, int Poner, int Beneficio, int Cantidad)
{
    public int Id => Precio.Id;
    public double Roi => Pagar == 0 ? 0 : Beneficio / (double)Pagar;
    /// <summary>
    /// Lo que hace falta por unidad: la orden de compra y el 5 % de publicar que se paga al ponerlo a la venta (antes no se contaba,
    /// y un plan de 100 o necesitaba en realidad unos 106).
    /// </summary>
    public int CapitalPorUnidad => Pagar + Math.Max(1, (int)Math.Round(Poner * 0.05));
    public long Inversion => (long)CapitalPorUnidad * Cantidad;
    public long Ganancia => (long)Beneficio * Cantidad;
    /// <summary>Unidades que se piden y se ofrecen (la menor de las dos): cuánto mercado hay.</summary>
    public int Profundidad => Math.Min(Precio.Demanda, Precio.Oferta);
    public string Liquidez => Profundidad >= 1000 ? "alta" : Profundidad >= 250 ? "media" : "baja";
    public bool Floja => Profundidad < 250;
    /// <summary>Rendimiento contando el mercado: con menos de 1.000 unidades pedidas y ofrecidas, se llena más despacio.</summary>
    public double Puntos => Roi * Math.Min(1.0, Profundidad / 1000.0) * (Vendidos is int v ? Math.Min(1.0, 0.5 + v / (2.0 * Cantidad)) : 1.0);
    /// <summary>Unidades vendidas, aproximadas, desde la lectura anterior (la oferta que bajó; 0 si no cambió); null si no hay con qué comparar o subió.</summary>
    public int? Vendidos { get; init; }
}

/// <summary>Lo que ya revendiste tú: comprado y vendido el mismo objeto en los últimos 90 días.</summary>
public sealed record ReventaHecha(int Id, int Unidades, long Gastado, long Cobrado)
{
    public long Beneficio => Cobrado - Gastado;
}

/// <summary>Buscador de reventas en todo el Bazar (solo con la API oficial).</summary>
public static class Reventas
{
    public const int TopeUnidades = 250;
    /// <summary>En el plan, como mucho esta parte del presupuesto en un mismo objeto (para no jugártelo todo a uno).</summary>
    public const double TopePorObjeto = 0.2;

    private static readonly HttpClient Http = Api.HttpApi.Crear(30);
    private static List<int>? _todos;
    private static DateTime _todosFecha;

    /// <summary>Evalúa un objeto; null si no deja beneficio o no tiene compra y venta.</summary>
    public static Reventa? Evaluar(PrecioBazar p)
    {
        if (p.Compra <= 0 || p.Venta <= 0) return null;
        int pagar = p.Compra + 1;
        int poner = (int)Math.Min(p.Venta - 1L, (long)Math.Floor(p.Compra * PrecioBazar.HorquillaNormal));
        if (poner <= pagar) return null;
        int beneficio = (int)Math.Floor(poner * 0.85) - pagar;
        if (beneficio <= 0) return null;
        // Cuántas tiene sentido pedir: una parte pequeña de lo que se mueve, y nunca más de un montón
        int cantidad = Math.Clamp(Math.Min(p.Demanda, p.Oferta) / 20, 1, TopeUnidades);
        return new Reventa(p, pagar, poner, beneficio, cantidad);
    }

    /// <summary>
    /// Reparte un presupuesto entre las mejores reventas: primero las de más rendimiento con mercado de verdad,
    /// como mucho un 20 % del presupuesto en cada una. Las que no se vendieron nada desde la lectura anterior se saltan.
    /// </summary>
    public static List<Reventa> Plan(IEnumerable<Reventa> candidatas, long presupuesto, int maximo = 15)
    {
        var plan = new List<Reventa>();
        long queda = presupuesto;
        long tope = (long)(presupuesto * TopePorObjeto);
        foreach (var r in candidatas.Where(r => !r.Floja && r.Vendidos is not 0).OrderByDescending(r => r.Puntos).ThenByDescending(r => r.Profundidad))
        {
            if (plan.Count >= maximo) break;
            if (queda < r.CapitalPorUnidad) continue;   // no cabe: a por el siguiente (más barato)
            int n = (int)Math.Min(r.Cantidad, Math.Min(tope, queda) / r.CapitalPorUnidad);
            if (r.Vendidos is int v) n = Math.Min(n, Math.Max(1, v));   // no pedir más de lo que se vio venderse
            if (n < 1 || (long)n * r.Beneficio < presupuesto / 500) continue;   // restos que casi no dejan nada (menos del 0,2 % del presupuesto)
            plan.Add(r with { Cantidad = n });
            queda -= (long)n * r.CapitalPorUnidad;
        }
        return plan;
    }

    /// <summary>Tus reventas: objetos que compraste y vendiste en el historial (90 días). Cuenta las unidades que casan.</summary>
    public static List<ReventaHecha> Hechas(IEnumerable<Transaccion> historial)
    {
        var r = new List<ReventaHecha>();
        foreach (var g in historial.GroupBy(h => h.Id))
        {
            var compras = g.Where(h => h.Compra).ToList(); var ventas = g.Where(h => !h.Compra).ToList();
            int nc = compras.Sum(h => h.Cantidad), nv = ventas.Sum(h => h.Cantidad);
            int n = Math.Min(nc, nv);
            if (n == 0) continue;
            double pc = compras.Sum(h => (double)h.Precio * h.Cantidad) / nc, pv = ventas.Sum(h => (double)h.Precio * h.Cantidad) / nv;
            r.Add(new ReventaHecha(g.Key, n, (long)Math.Round(pc * n), (long)Math.Floor(pv * 0.85 * n)));
        }
        return r.OrderByDescending(x => x.Beneficio).ToList();
    }

    // ---------------- el Bazar entero ----------------

    /// <summary>Todos los objetos que se venden en el Bazar (se piden una vez cada 6 h; sin conexión, los que tengas guardados).</summary>
    public static async Task<List<int>> Todos()
    {
        if (_todos is not null && DateTime.Now - _todosFecha < TimeSpan.FromHours(6)) return _todos;
        if (Bazar.EnPausa) return _todos ?? Bazar.Guardados();   // el Bazar acaba de fallar: los que hay guardados
        try
        {
            var l = JsonSerializer.Deserialize<List<int>>(await Http.GetStringAsync("commerce/prices"));
            if (l is { Count: > 0 }) { _todos = l; _todosFecha = DateTime.Now; return l; }
        }
        catch (Exception ex) { Registro.Escribir("Bazar (lista completa): " + ex.Message); }
        return _todos ?? Bazar.Guardados();
    }

    /// <summary>Hora de la lectura con la que se compara el movimiento (null si aún no hay).</summary>
    public static DateTime? MovimientoDesde { get; private set; }

    /// <summary>Lee el Bazar entero y devuelve todas las reventas con beneficio, con lo que se vendió desde la lectura anterior.</summary>
    public static async Task<List<Reventa>> Buscar(IProgress<double>? avance = null)
    {
        var ids = await Todos();
        var precios = await Bazar.Precios(ids, avance);
        bool sinConexion = Bazar.SinConexion;
        // Leer y guardar la foto (~1 MB) y evaluar ~29.000 precios, fuera del hilo de la ventana: antes la congelaba un momento
        var (lista, desde) = await Task.Run(() =>
        {
            var foto = Foto.Leer();
            var ahora = DateTime.Now;
            var l = ConMovimiento(precios.Values, foto, ahora, sinConexion, out var d);
            // Nueva foto si no la había o si la que hay tiene más de 3 horas (así siempre hay una base de comparación de cierto tiempo)
            if (!sinConexion && (foto is null || ahora - foto.Fecha > TimeSpan.FromHours(3)))
                Foto.Guardar(new Foto(ahora, precios.Values.Where(p => p.Oferta > 0).ToDictionary(p => p.Id, p => p.Oferta)));
            return (l, d);
        });
        MovimientoDesde = desde;
        return lista;
    }

    /// <summary>
    /// Evalúa cada precio y, si se puede, le pone lo vendido desde la foto anterior. Se compara solo si la foto tiene entre 10 minutos
    /// y 1 día, hay conexión, y con precios leídos después de la foto: sin conexión los precios son los guardados (no cambian)
    /// y todo parecería «no se vendió ninguno».
    /// </summary>
    public static List<Reventa> ConMovimiento(IEnumerable<PrecioBazar> precios, Foto? foto, DateTime ahora, bool sinConexion, out DateTime? desde)
    {
        bool comparar = !sinConexion && foto is not null && ahora - foto.Fecha >= TimeSpan.FromMinutes(10) && ahora - foto.Fecha <= TimeSpan.FromDays(1);
        desde = comparar ? foto!.Fecha : null;
        var lista = new List<Reventa>();
        foreach (var p in precios)
        {
            if (Evaluar(p) is not { } r) continue;
            if (comparar && p.Fecha > foto!.Fecha.AddMinutes(1) && foto.Oferta.TryGetValue(p.Id, out int antes)) r = r with { Vendidos = antes > p.Oferta ? antes - p.Oferta : antes == p.Oferta ? 0 : null };   // 0.9.11: igual = ninguno (antes null, y salía el primero)
            lista.Add(r);
        }
        return lista;
    }

    /// <summary>Cuántos se ofrecían de cada objeto en una lectura del Bazar entero (para saber cuántos se vendieron después).</summary>
    public sealed record Foto(DateTime Fecha, Dictionary<int, int> Oferta)
    {
        private static string Ruta => Path.Combine(Rutas.Datos, "movimiento-bazar.json");
        public static Foto? Leer()
        {
            try { return ArchivoSeguro.Leer(Ruta, t => JsonSerializer.Deserialize<Foto>(t)); } catch { return null; }
        }
        public static void Guardar(Foto f)
        {
            try { ArchivoSeguro.Escribir(Ruta, JsonSerializer.Serialize(f)); } catch (Exception ex) { Registro.Escribir("movimiento-bazar.json: " + ex.Message); }
        }
    }
}
