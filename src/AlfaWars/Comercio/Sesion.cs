using System.IO;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Guias;

namespace AlfaWars.Comercio;

/// <summary>
/// 1.1: una sesión de farmeo. Al empezar se guarda una foto de tu cuenta (objetos, cartera y lo que tienes en el Bazar); después, con
/// cada lectura de la API, se compara con la de ahora: lo que ha entrado y salido, cuánto vale (ya sin el 15 %) y el oro por hora.
/// Se guarda en el disco: si se cierra el juego o Alfa Wars, al volver sigue donde estaba. El tiempo solo cuenta con el juego abierto.
/// </summary>
public sealed class SesionFarmeo
{
    public string Nombre { get; set; } = "";
    /// <summary>De qué cuenta es (no se compara con otra si cambias de clave). Solo en tu PC; no se enseña.</summary>
    public string Cuenta { get; set; } = "";
    public DateTime Inicio { get; set; }          // UTC
    public DateTime? Fin { get; set; }            // UTC
    /// <summary>Segundos jugados: solo con el juego abierto (dejarla abierta de noche no estropea el oro por hora).</summary>
    public double Segundos { get; set; }
    public DateTime? UltimoTic { get; set; }      // UTC
    public Dictionary<int, int> Objetos0 { get; set; } = new();
    public Dictionary<int, long> Cartera0 { get; set; } = new();
    /// <summary>Lo que tenías en el Bazar al empezar (órdenes de compra y de venta, y oro por recoger).</summary>
    public long Bazar0 { get; set; }
    // Al terminar: el resultado, para el historial
    public long? Total { get; set; }
    public long? TotalListado { get; set; }
    public long? Oro { get; set; }
    /// <summary>3.8: terminada, a la espera de una lectura que ya vea lo último que conseguiste.</summary>
    public bool Cerrando { get; set; }
    /// <summary>4.1: lo que valdrían las monedas que sacaste, convertidas en algo que se vende (estimado; no está en Total).</summary>
    public long? Monedas { get; set; }

    public TimeSpan Duracion => TimeSpan.FromSeconds(Segundos);
    public long? PorHora => Total is long t && Segundos >= Balance.MinimoPorHora.TotalSeconds ? (long)(t / (Segundos / 3600)) : null;
}

/// <summary>Un objeto que entró (cantidad positiva) o salió (negativa) y lo que vale.</summary>
public sealed record CambioObjeto(int Id, int Cantidad, long ValorYa, long ValorListado, bool SinPrecio);

/// <summary>El balance de una sesión hasta ahora.</summary>
public sealed record Balance(TimeSpan Duracion, long Oro, long ObjetosYa, long ObjetosListado, List<CambioObjeto> Objetos, List<(int id, long cantidad)> Monedas)
{
    /// <summary>Oro + objetos vendiéndolos ya a la mejor oferta (ya sin el 15 %).</summary>
    public long Total => Oro + ObjetosYa;
    public long TotalListado => Oro + ObjetosListado;
    /// <summary>3.8: 15 minutos (antes 3): la API va unos 5 min por detrás, y con menos la cifra engañaba.</summary>
    public static readonly TimeSpan MinimoPorHora = TimeSpan.FromMinutes(15);
    /// <summary>Por hora (null: aún midiendo).</summary>
    public long? PorHora => Duracion >= MinimoPorHora ? (long)(Total / Duracion.TotalHours) : null;
    public int SinPrecio => Objetos.Count(o => o.SinPrecio);
}

public static class Sesiones
{
    private sealed class Archivo
    {
        public SesionFarmeo? Activa { get; set; }
        public List<SesionFarmeo> Hechas { get; set; } = new();
    }

    private static string Ruta => Path.Combine(Rutas.Datos, "sesiones.json");
    private static Archivo? _a;
    private static Archivo A
    {
        get
        {
            if (_a is not null) return _a;
            _a = ArchivoSeguro.Leer(Ruta, t => JsonSerializer.Deserialize<Archivo>(t)) ?? new();
            ClienteGw2.PersonajesAlDia = _a.Activa is not null;
            return _a;
        }
    }

    /// <summary>
    /// 1.7: las sesiones agrupadas por nombre (sin mayúsculas ni espacios de más): cuántas, el oro por hora medio (el total entre las horas,
    /// no la media de las medias), la mejor y las horas. De más a menos oro por hora; las que no tienen datos, al final.
    /// </summary>
    public static List<(string nombre, int sesiones, long? media, long? mejor, double horas)> PorNombre(IEnumerable<SesionFarmeo> hechas) =>
        hechas.GroupBy(h => h.Nombre.Trim().ToLowerInvariant())
            .Select(g =>
            {
                var con = g.Where(h => h.Total is not null && h.Segundos > 0).ToList();
                double horas = g.Sum(h => h.Segundos) / 3600.0;
                double horasCon = con.Sum(h => h.Segundos) / 3600.0;
                long? media = horasCon >= Balance.MinimoPorHora.TotalHours ? (long)(con.Sum(h => h.Total!.Value) / horasCon) : null;
                return (g.First().Nombre.Trim(), g.Count(), media, g.Select(h => h.PorHora).Where(x => x is not null).Max(), horas);
            })
            .OrderByDescending(x => x.Item3 ?? long.MinValue).ToList();

    /// <summary>
    /// 4.1: lo que valen las monedas que ganaste (no las que gastaste), con el valor de cada una en oro (cobre por unidad, del Bazar
    /// a través de lo que compra en un vendedor). Sale aparte, como estimado: para cobrarlo hay que comprar y vender. Sin oro ni gemas.
    /// </summary>
    public static (long cobre, int conValor, int sinValor) ValorDeMonedas(IEnumerable<(int id, long cantidad)> monedas, IReadOnlyDictionary<int, double> cobrePorUnidad)
    {
        long cobre = 0; int con = 0, sin = 0;
        foreach (var (id, n) in monedas.Where(x => x.cantidad > 0 && x.id is not 1 and not 4))
        {
            if (cobrePorUnidad.GetValueOrDefault(id) is double v && v > 0) { cobre += (long)Math.Floor(v * n); con++; }
            else sin++;
        }
        return (cobre, con, sin);
    }

    public static SesionFarmeo? Activa => A.Activa;
    public static IReadOnlyList<SesionFarmeo> Hechas => A.Hechas;
    /// <summary>El último balance fiable de la sesión activa (el panel lo enseña; se calcula con cada lectura de la cuenta).</summary>
    public static Balance? Ultimo { get; private set; }
    private static DateTime _guardada;

    private static Dictionary<int, long> Cartera(DatosCuenta c) => c.Cartera.GroupBy(x => x.id).ToDictionary(g => g.Key, g => (long)g.Sum(x => x.valor));

    /// <summary>
    /// Una lectura con la que se puede comparar: de la API ahora (no la guardada en el PC, que puede ser de ayer), sin partes que hayan
    /// fallado sin rellenar (saldrían como pérdidas enormes) y de la misma cuenta que la sesión.
    /// </summary>
    public static bool Fiable(DatosCuenta c, SesionFarmeo? s = null) =>
        !c.Guardada && (c.Errores.Count == 0 || c.Completada) && (s is null || s.Cuenta.Length == 0 || s.Cuenta == c.Cuenta);

    /// <summary>
    /// Empieza con una lectura nueva de tu cuenta (con las bolsas de los personajes al día). Devuelve por qué no se pudo, o null.
    /// </summary>
    public static async Task<string?> Empezar(string nombre)
    {
        if (A.Activa is not null) return null;
        ClienteGw2.PersonajesAlDia = true;
        // Durante la sesión, las bolsas se leen al día (si no, llegan hasta 5 min tarde)
        Bazar.OlvidarOrdenes();   // 1.9: y tus órdenes de ahora (si pusiste una hace menos de un minuto, contaba como oro ganado)
        try { await Estado.Actualizar(); } catch (Exception ex) { Registro.Escribir("Sesión de farmeo (leer): " + ex.Message); }
        string? NoSe(string por) { ClienteGw2.PersonajesAlDia = false; return por; }
        if (Estado.Cuenta is not { } c) return NoSe("Conecta tu clave de API para medir una sesión.");
        if (!Fiable(c)) return NoSe("Aún no hay una lectura nueva y completa de tu cuenta: prueba otra vez en un minuto.");
        var (bazar, leido) = await Analisis.EnElBazar(c);
        if (!leido) return NoSe("No se pudieron leer tus órdenes del Bazar: prueba otra vez en un minuto.");
        A.Activa = new SesionFarmeo
        {
            Nombre = nombre.Trim().Length > 0 ? nombre.Trim() : $"Sesión del {DateTime.Now:dd/MM HH:mm}",
            Cuenta = c.Cuenta,
            Inicio = DateTime.UtcNow,
            UltimoTic = DateTime.UtcNow,
            Objetos0 = new Dictionary<int, int>(c.Objetos),
            Cartera0 = Cartera(c),
            Bazar0 = bazar,
        };
        Ultimo = null;
        Guardar();
        return null;
    }

    /// <summary>Lo que cambió entre dos fotos de objetos (sin los que se quedaron igual).</summary>
    public static Dictionary<int, int> Diferencia(IReadOnlyDictionary<int, int> antes, IReadOnlyDictionary<int, int> ahora)
    {
        var r = new Dictionary<int, int>();
        foreach (var id in antes.Keys.Union(ahora.Keys))
        {
            int d = ahora.GetValueOrDefault(id) - antes.GetValueOrDefault(id);
            if (d != 0) r[id] = d;
        }
        return r;
    }

    /// <summary>El valor de un cambio con un precio: lo ligado o sin precio cuenta 0 (y se marca).</summary>
    public static CambioObjeto Valorar(int id, int cantidad, PrecioBazar? p, bool ligado)
    {
        if (ligado || p is null || (p.Compra <= 0 && p.Venta <= 0)) return new CambioObjeto(id, cantidad, 0, 0, true);
        int n = Math.Abs(cantidad), signo = Math.Sign(cantidad);
        // Por unidad (no con el tope de lo que piden): un botín pequeño se vende entero; uno enorme ya lo dice «Qué vender»
        long ya = (long)Math.Floor(p.Compra * 0.85) * n, listado = (long)Math.Floor(p.VentaRealista * 0.85) * n;
        return new CambioObjeto(id, cantidad, signo * ya, signo * listado, false);
    }

    /// <summary>El balance con la cuenta de ahora; null si esta lectura no es fiable (se sigue enseñando el último bueno).</summary>
    public static async Task<Balance?> Calcular(SesionFarmeo s, DatosCuenta c, Catalogo? cat)
    {
        if (!Fiable(c, s)) return null;
        var (bazar, leido) = await Analisis.EnElBazar(c);
        if (!leido) return null;   // sin tus órdenes, faltaría lo que tienes en el Bazar y saldría como pérdida
        var cartera = Cartera(c);
        long oro = cartera.GetValueOrDefault(1) - s.Cartera0.GetValueOrDefault(1) + (bazar - s.Bazar0);
        var cambios = Diferencia(s.Objetos0, c.Objetos);
        var precios = cambios.Count > 0 ? await Bazar.Precios(cambios.Keys) : new Dictionary<int, PrecioBazar>();
        var objetos = cambios.Select(x => Valorar(x.Key, x.Value, precios.GetValueOrDefault(x.Key), cat?.Buscar(x.Key) is { Ligado: true }))
            .OrderByDescending(o => Math.Abs(o.ValorYa)).ThenByDescending(o => Math.Abs(o.Cantidad)).ToList();
        var monedas = cartera.Keys.Union(s.Cartera0.Keys).Where(id => id != 1)
            .Select(id => (id, cartera.GetValueOrDefault(id) - s.Cartera0.GetValueOrDefault(id))).Where(x => x.Item2 != 0)
            .OrderByDescending(x => Math.Abs(x.Item2)).ToList();
        var b = new Balance(s.Duracion, oro, objetos.Sum(o => o.ValorYa), objetos.Sum(o => o.ValorListado), objetos, monedas);
        if (ReferenceEquals(s, A.Activa)) Ultimo = b;
        return b;
    }

    /// <summary>Suma el tiempo jugado desde la vez anterior (como mucho 6 min por vez: los huecos con la app o el juego cerrados no cuentan).</summary>
    internal static void Tic(SesionFarmeo s, DateTime ahora, bool jugando)
    {
        if (jugando && s.UltimoTic is DateTime t && ahora > t) s.Segundos += Math.Min((ahora - t).TotalSeconds, 360);
        s.UltimoTic = ahora;
    }

    /// <summary>Tras cada lectura de la cuenta: el tiempo jugado y el balance de la sesión activa, para el panel.</summary>
    public static async Task Refrescar(DatosCuenta? c, Catalogo? cat, bool jugando)
    {
        // 3.8: si sigues jugando tras terminarla, la última lectura traería también lo de después: se queda como estaba
        foreach (var h in A.Hechas.Where(h => h.Cerrando && SiguioJugando(h.Fin ?? DateTime.MinValue, DateTime.UtcNow, jugando)).ToList()) { Limpiar(h); Guardar(); }
        if (c is not null) await CerrarPendientes(c, cat);
        if (Activa is not { } s) return;
        Tic(s, DateTime.UtcNow, jugando);
        if (DateTime.UtcNow - _guardada > TimeSpan.FromMinutes(5)) Guardar();   // el tiempo jugado, de vez en cuando (no cada minuto)
        if (c is null) return;
        try { await Calcular(s, c, cat); }
        catch (Exception ex) { Registro.Escribir("Sesión de farmeo: " + ex.Message); }
    }

    public static async Task Terminar(DatosCuenta? c, Catalogo? cat)
    {
        if (A.Activa is not { } s) return;
        Bazar.OlvidarOrdenes();   // 1.9: el balance final, con tus órdenes de ahora
        Balance? b = null;
        if (c is not null)
            try { b = await Calcular(s, c, cat); }
            catch (Exception ex) { Registro.Escribir("Sesión de farmeo (terminar): " + ex.Message); }
        b ??= Ultimo;   // si esta lectura no vale, la última buena
        if (!ReferenceEquals(s, A.Activa)) return;   // la descartaron mientras tanto
        if (b is not null) { s.Total = b.Total; s.TotalListado = b.TotalListado; s.Oro = b.Oro; }
        s.Fin = DateTime.UtcNow;
        // 3.8: lo de los últimos minutos aún no está en la API: la foto del principio se guarda un rato más y, con la primera lectura que
        // ya lo vea, se corrige el resultado (solo si no seguiste jugando: si no, contaría lo de después)
        s.Cerrando = c is not null;
        if (!s.Cerrando) Limpiar(s);
        A.Hechas.Insert(0, s);
        while (A.Hechas.Count > 50) A.Hechas.RemoveAt(A.Hechas.Count - 1);
        Cerrar();
    }

    private static void Limpiar(SesionFarmeo s) { s.Cerrando = false; s.Objetos0 = new(); s.Cartera0 = new(); }   // lo que más ocupa, y ya no hace falta

    /// <summary>La lectura que cierra la sesión: pasados 5 min del final, para que la API ya lo sepa todo, y antes de 12 (después es otra cosa).</summary>
    internal static bool? EsLaFinal(DateTime fin, DateTime lectura) => lectura < fin.AddMinutes(5) ? null : lectura <= fin.AddMinutes(12);

    internal static bool SiguioJugando(DateTime fin, DateTime ahora, bool jugando) => jugando && ahora > fin.AddMinutes(2);

    private static async Task CerrarPendientes(DatosCuenta c, Catalogo? cat)
    {
        foreach (var s in A.Hechas.Where(h => h.Cerrando).ToList())
        {
            if (c.Guardada || EsLaFinal(s.Fin ?? DateTime.MinValue, c.Fecha.ToUniversalTime()) is not { } vale) continue;
            if (vale && A.Activa is null)
                try
                {
                    Bazar.OlvidarOrdenes();
                    if (await Calcular(s, c, cat) is { } b) { s.Total = b.Total; s.TotalListado = b.TotalListado; s.Oro = b.Oro; }
                }
                catch (Exception ex) { Registro.Escribir("Sesión de farmeo (última lectura): " + ex.Message); }
            Limpiar(s); Guardar();
        }
    }

    public static void Descartar() => Cerrar();

    private static void Cerrar() { A.Activa = null; Ultimo = null; ClienteGw2.PersonajesAlDia = false; Guardar(); }

    /// <summary>Borra una sesión del historial; devuelve dónde estaba (para deshacerlo).</summary>
    public static int Borrar(SesionFarmeo s) { int i = A.Hechas.IndexOf(s); A.Hechas.Remove(s); Guardar(); return i; }

    /// <summary>1.8: deshacer el borrado (vuelve a su sitio).</summary>
    public static void Devolver(SesionFarmeo s, int i) { if (A.Hechas.Contains(s)) return; A.Hechas.Insert(Math.Clamp(i, 0, A.Hechas.Count), s); Guardar(); }

    private static void Guardar()
    {
        _guardada = DateTime.UtcNow;
        try { ArchivoSeguro.Escribir(Ruta, JsonSerializer.Serialize(A)); }
        catch (Exception ex) { Registro.Escribir("sesiones.json: " + ex.Message); }
    }
}
