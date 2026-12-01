using AlfaWars.Api;
using AlfaWars.Objetivos;

namespace AlfaWars.Comercio;

/// <summary>Avisos de oro que revisa el panel cada minuto: precios vigilados, órdenes superadas y cambio de gemas.</summary>
public static class Avisos
{
    private static readonly HashSet<string> _yaAvisados = new();
    private static List<Orden> _ordenes = new();
    private static DateTime _ultimasOrdenes = DateTime.MinValue;
    /// <summary>Desde cuándo se miran compras y ventas nuevas en tu historial (al abrir la app: desde ese momento).</summary>
    private static DateTime? _historialDesde;

    /// <summary>Oro al abrir la app, para saber cuánto ganas en la sesión.</summary>
    public static long? OroInicial { get; private set; }

    /// <summary>Otra clave puede ser otra cuenta: el «oro de la sesión» empieza de nuevo.</summary>
    public static void OlvidarCuenta() => OroInicial = null;

    public static List<Orden> OrdenesSuperadas => _ordenes.Where(Bazar.Superada).ToList();

    /// <summary>Devuelve los avisos nuevos (cada uno solo una vez al día).</summary>
    public static async Task<List<string>> Revisar()
    {
        var nuevos = new List<string>();
        var cat = Estado.Catalogo;
        var a = Estado.Ajustes;
        // 0.9.11: no desde una lectura en la que falló la cartera (el oro sería 0 o el de otro día)
        if (Estado.Cuenta is { } c && !c.Errores.Any(e => e.StartsWith("account/wallet"))) OroInicial ??= c.Oro;
        string Nombre(int id) => cat?.Buscar(id)?.Nombre ?? $"objeto {id}";
        void Nuevo(string clave, string texto) { if (_yaAvisados.Add(DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + clave)) nuevos.Add(texto); }

        try
        {
            // Precios vigilados (y se guardan en el historial local)
            if (a.Vigilados.Count > 0)
            {
                var p = await Bazar.Precios(a.Vigilados.Select(v => v.Id));
                // 0.9.11: sin conexión son precios guardados (de hasta una semana): ni avisos ni historial con ellos
                foreach (var v in a.Vigilados)   // 0.9.16: basta la fecha de cada precio (el «sin conexión» general se quedaba puesto y no avisaba)
                {
                    if (!p.TryGetValue(v.Id, out var x) || DateTime.Now - x.Fecha > Bazar.Validez) continue;
                    Historial.AnotarPrecio(x);
                    if (v.Bajo > 0 && x.Venta > 0 && x.Venta <= v.Bajo) Nuevo($"bajo{v.Id}", $"📉 {Nombre(v.Id)} se vende a {GeneradorRuta.Moneda(x.Venta)} (tu aviso: {GeneradorRuta.Moneda(v.Bajo)})");
                    if (v.Sobre > 0 && x.Compra >= v.Sobre) Nuevo($"sobre{v.Id}", $"📈 Te pagan {GeneradorRuta.Moneda(x.Compra)} por {Nombre(v.Id)} (tu aviso: {GeneradorRuta.Moneda(v.Sobre)})");
                }
                Historial.Guardar();
            }

            // Órdenes superadas (cada 5 minutos, solo con la API key)
            if (Estado.Cuenta is not null && DateTime.Now - _ultimasOrdenes > TimeSpan.FromMinutes(5))
            {
                _ultimasOrdenes = DateTime.Now;
                try
                {
                    _ordenes = await Bazar.Ordenes();
                    await Bazar.Precios(_ordenes.Select(o => o.Id));
                    foreach (var o in OrdenesSuperadas)
                        Nuevo($"orden{o.Id}{o.Compra}{o.Precio}", TextoSuperada(o, Nombre(o.Id), Bazar.Precio(o.Id)));
                    // Órdenes que se llenaron y ventas hechas desde la última vez (con el historial del Bazar)
                    // «Desde» es la última operación que ya se vio (con la misma hora que da la API), no la hora del PC: el historial
                    // puede venir guardado de hace unos minutos y la API publica con retraso, y así se perdían avisos de ventas
                    var historial = await Bazar.Historial();
                    var ultima = historial.Count > 0 ? historial.Max(h => h.Fecha) : (DateTime?)null;
                    var desde = _historialDesde ?? ultima ?? DateTime.MinValue;
                    if (ultima is { } u && u > desde) _historialDesde = u; else _historialDesde ??= desde;
                    await Bazar.Precios(historial.Where(h => h.Fecha > desde).Select(h => h.Id));
                    foreach (var (clave, texto) in Llenadas(historial, desde, Nombre, Bazar.Precio)) Nuevo(clave, texto);
                }
                catch (InvalidOperationException) { /* sin permiso tradingpost: no se avisa */ }
                catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException) { /* sin conexión: se mira en 5 minutos (antes se anotaba un error cada minuto) */ }
            }

            // Cambio de gemas
            if (a.AvisoGemas > 0 && await Bazar.OroAGemas(1_000_000) is { } g)
            {
                Historial.AnotarGemas(g.cobrePorGema);
                if (g.cobrePorGema <= a.AvisoGemas) Nuevo("gemas", $"💎 Una gema cuesta {GeneradorRuta.Moneda(g.cobrePorGema)} (tu aviso: {GeneradorRuta.Moneda(a.AvisoGemas)})");
            }
        }
        catch (Exception ex) { Registro.Escribir("Avisos de oro: " + ex.Message); }
        return nuevos;
    }

    /// <summary>
    /// «Te superaron»: y, si es una orden de compra, si subirla aún deja beneficio al revender (y a cuánto).
    /// Si es de venta, a cuánto está la venta más barata.
    /// </summary>
    public static string TextoSuperada(Orden o, string nombre, PrecioBazar? p)
    {
        if (!o.Compra) return $"⚠ Alguien vende {nombre} más barato que tú" + (p is { Venta: > 0 } ? $" ({GeneradorRuta.Moneda(p.Venta)}; tú, {GeneradorRuta.Moneda(o.Precio)})" : "");
        var texto = $"⚠ Te superaron la orden de compra de {nombre}";
        if (p is null) return texto;
        return Reventas.Evaluar(p) is { } r
            ? texto + $": súbela a {GeneradorRuta.Moneda(r.Pagar)} y aún deja +{GeneradorRuta.Moneda(r.Beneficio)} c/u al revender"
            : texto + $" (la mejor oferta es {GeneradorRuta.Moneda(p.Compra)}; subirla ya no deja beneficio al revender)";
    }

    /// <summary>
    /// Compras y ventas de tu historial más nuevas que <paramref name="desde"/>, juntadas por objeto: «✔ se llenó tu orden de compra»
    /// (con a cuánto ponerlo a la venta para revenderlo) y «💰 vendiste» (lo que cobras ya sin el 15 %).
    /// </summary>
    public static List<(string clave, string texto)> Llenadas(IEnumerable<Transaccion> historial, DateTime desde, Func<int, string> nombre, Func<int, PrecioBazar?> precio)
    {
        var r = new List<(string, string)>();
        foreach (var g in historial.Where(h => h.Fecha > desde).GroupBy(h => (h.Id, h.Compra)))
        {
            int n = g.Sum(h => h.Cantidad);
            long total = g.Sum(h => (long)h.Precio * h.Cantidad);
            string clave = $"llena{g.Key.Id}{g.Key.Compra}{g.Max(h => h.Fecha):HHmmss}";
            if (g.Key.Compra)
            {
                var texto = $"✔ Se llenó tu orden de compra: {n:N0} × {nombre(g.Key.Id)} ({GeneradorRuta.Moneda(total)})";
                if (precio(g.Key.Id) is { } p && Reventas.Evaluar(p) is { } rv)
                    texto += $". Para revenderlo, ponlo a la venta a {GeneradorRuta.Moneda(rv.Poner)}";
                r.Add((clave, texto));
            }
            else
                r.Add((clave, $"💰 Vendiste {n:N0} × {nombre(g.Key.Id)}: te esperan {GeneradorRuta.Moneda((long)Math.Floor(total * 0.90))} en la entrega del Bazar (el 5 % de publicar ya lo pagaste al ponerlo)"));
        }
        return r;
    }

    /// <summary>Oro ganado (o gastado) desde que abriste la app.</summary>
    public static long? OroSesion => Estado.Cuenta is { } c && OroInicial is long i ? c.Oro - i : null;
}
