using AlfaWars.Api;
using AlfaWars.Objetivos;

namespace AlfaWars.Comercio;

/// <summary>Avisos de oro que revisa el panel cada minuto: precios vigilados, órdenes superadas y cambio de gemas.</summary>
public static class Avisos
{
    private static readonly HashSet<string> _yaAvisados = new();
    private static List<Orden> _ordenes = new();
    private static DateTime _ultimasOrdenes = DateTime.MinValue;

    /// <summary>Oro al abrir la app, para saber cuánto ganas en la sesión.</summary>
    public static long? OroInicial { get; private set; }

    public static List<Orden> OrdenesSuperadas => _ordenes.Where(Bazar.Superada).ToList();

    /// <summary>Devuelve los avisos nuevos (cada uno solo una vez al día).</summary>
    public static async Task<List<string>> Revisar()
    {
        var nuevos = new List<string>();
        var cat = Estado.Catalogo;
        var a = Estado.Ajustes;
        if (Estado.Cuenta is { } c) OroInicial ??= c.Oro;
        string Nombre(int id) => cat?.Buscar(id)?.Nombre ?? $"objeto {id}";
        void Nuevo(string clave, string texto) { if (_yaAvisados.Add(DateTime.Now.ToString("yyyy-MM-dd") + clave)) nuevos.Add(texto); }

        try
        {
            // Precios vigilados (y se guardan en el historial local)
            if (a.Vigilados.Count > 0)
            {
                var p = await Bazar.Precios(a.Vigilados.Select(v => v.Id));
                foreach (var v in a.Vigilados)
                {
                    if (!p.TryGetValue(v.Id, out var x)) continue;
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
                        Nuevo($"orden{o.Id}{o.Compra}{o.Precio}", o.Compra ? $"⚠ Te superaron la orden de compra de {Nombre(o.Id)}" : $"⚠ Alguien vende {Nombre(o.Id)} más barato que tú");
                }
                catch (InvalidOperationException) { /* sin permiso tradingpost: no se avisa */ }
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

    /// <summary>Oro ganado (o gastado) desde que abriste la app.</summary>
    public static long? OroSesion => Estado.Cuenta is { } c && OroInicial is long i ? c.Oro - i : null;
}
