using System.IO;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Exploracion;

namespace AlfaWars.Objetivos;

/// <summary>
/// 3.6: «No quiero comprarlo: llévame a farmearlo». Para un material de tu meta, en qué mapa se saca, cuánto da cada vuelta (aproximado)
/// y cuántas vueltas te faltan. Mientras farmeas, cuenta lo que llevas con tu cuenta y, tras la primera vuelta, corrige la cuenta con
/// lo que te da de verdad. Datos de contenido/farmeo.json.
/// </summary>
public static class Farmeo
{
    public sealed record Ruta(string Clave, string Nombre, int Mapa, string Chat, float X, float Y, int Minutos, string Que);
    public sealed record Opcion(Ruta Ruta, int PorVuelta);
    public sealed record Avance(int Ganado, int Faltan, int PorVuelta, bool Medido, int VueltasMas, int Comprado = 0, bool Esperando = false);

    private static Dictionary<string, Ruta>? _rutas;
    private static Dictionary<int, List<Opcion>> _materiales = new();
    private static Guias.Progreso A => Estado.Ajustes;

    private static void Asegurar()
    {
        if (_rutas is not null) return;
        _rutas = new();
        try
        {
            var ruta = Guias.Rutas.Contenido("farmeo.json");
            if (File.Exists(ruta)) Cargar(File.ReadAllText(ruta));
        }
        catch (Exception ex) { Registro.Escribir("farmeo.json: " + ex.Message); }
    }

    internal static void Cargar(string json)
    {
        _rutas = new(); _materiales = new();
        using var d = JsonDocument.Parse(json);
        foreach (var r in d.RootElement.GetProperty("rutas").EnumerateObject())
        {
            var v = r.Value;
            _rutas[r.Name] = new Ruta(r.Name, v.GetProperty("nombre").GetString()!, v.GetProperty("mapa").GetInt32(), v.GetProperty("chat").GetString()!,
                v.GetProperty("x").GetSingle(), v.GetProperty("y").GetSingle(), v.GetProperty("minutos").GetInt32(), v.GetProperty("que").GetString()!);
        }
        foreach (var m in d.RootElement.GetProperty("materiales").EnumerateObject())
        {
            var l = new List<Opcion>();
            foreach (var o in m.Value.EnumerateArray())
                if (_rutas.TryGetValue(o[0].GetString()!, out var r) && o[1].GetInt32() > 0) l.Add(new Opcion(r, o[1].GetInt32()));
            if (l.Count > 0 && int.TryParse(m.Name, out var id)) _materiales[id] = l;
        }
    }

    /// <summary>Dónde farmear este material (la mejor primero); vacío si no hay un sitio claro.</summary>
    public static IReadOnlyList<Opcion> Opciones(int objeto) { Asegurar(); return _materiales.TryGetValue(objeto, out var l) ? l : Array.Empty<Opcion>(); }

    public static int Vueltas(int faltan, int porVuelta) => faltan <= 0 || porVuelta <= 0 ? 0 : (faltan + porVuelta - 1) / porVuelta;

    /// <summary>El farmeo que sigues, o null.</summary>
    public static (int objeto, Opcion opcion)? Actual
    {
        get
        {
            if (A.FarmeoObjeto is not int id || A.FarmeoRuta is not { } clave) return null;
            var o = Opciones(id).FirstOrDefault(x => x.Ruta.Clave == clave);
            return o is null ? null : (id, o);
        }
    }

    /// <summary>Empieza a farmear: apunta cuánto tienes ahora y te lleva al mapa.</summary>
    public static bool Empezar(int objeto, Opcion o, int faltan, DatosCuenta? cuenta)
    {
        A.FarmeoObjeto = objeto; A.FarmeoRuta = o.Ruta.Clave; A.FarmeoFaltaban = Math.Max(1, faltan);
        A.FarmeoInicio = cuenta?.Cantidad(objeto) ?? 0; A.FarmeoVueltas = 0;
        A.FarmeoDesde = DateTime.UtcNow; A.FarmeoFinVuelta = default; A.FarmeoPorVuelta = 0; _bazar = 0;
        A.Guardar();
        return Llevar();
    }

    /// <summary>Te lleva (otra vez) al punto de ruta donde empieza la vuelta.</summary>
    public static bool Llevar()
    {
        if (Actual is not { } f) return false;
        var r = f.opcion.Ruta;
        var nombre = Estado.Catalogo?.Buscar(f.objeto)?.Nombre ?? "material";
        // 3.9: si grabaste una vuelta que empieza ahí, te lleva por toda tu vuelta (antes, solo hasta el principio)
        if (MisRutas.Cerca(A.MisRutas, r.Mapa, r.X, r.Y) is { } mia) return Explorador.IniciarMia(mia, $"Farmear {nombre}: tu vuelta por {r.Nombre}");
        return Explorador.IniciarDestino($"Farmear {nombre}: {r.Nombre}", r.Mapa, new Punto(TipoPunto.Destino, 0, r.Nombre, r.X, r.Y, 0, r.Chat));
    }

    /// <summary>4.0: las flechas te están llevando a un farmeo (a su principio o por tu vuelta grabada).</summary>
    public static bool Guiando => Actual is not null && Explorador.Activo && Explorador.Modo == TipoRuta.Destino && Explorador.NombreDestino?.StartsWith("Farmear ", StringComparison.Ordinal) == true;
    /// <summary>4.0: te lleva por tu vuelta grabada: al llegar al final, la vuelta se cuenta sola.</summary>
    public static bool GuiandoVueltaMia => Guiando && Explorador.NombreDestino!.Contains(": tu vuelta por ", StringComparison.Ordinal);

    public static void OtraVuelta() { if (Actual is null) return; A.FarmeoVueltas++; A.FarmeoFinVuelta = DateTime.UtcNow; A.Guardar(); Llevar(); }

    public static void Parar()
    {
        bool llevando = Actual is { } f && Explorador.Modo == TipoRuta.Destino && Explorador.NombreDestino?.StartsWith("Farmear ", StringComparison.Ordinal) == true;
        A.FarmeoObjeto = null; A.FarmeoRuta = null; A.FarmeoVueltas = 0; A.Guardar();
        if (llevando) Explorador.Terminar();
    }

    /// <summary>Cuánto llevas, cuánto falta y cuántas vueltas más. Tras alguna vuelta, «por vuelta» es lo que te dio de verdad.</summary>
    public static Avance? Cuenta(DatosCuenta? cuenta)
    {
        if (Actual is not { } f) return null;
        int tienes = cuenta?.Cantidad(f.objeto) ?? A.FarmeoInicio;
        // 3.8: la API tarda unos 5 min en ver lo que sacas: hasta entonces, la media es la de antes (antes salía baja al acabar cada vuelta)
        bool esperando = A.FarmeoVueltas > 0 && (cuenta is null || cuenta.Fecha.ToUniversalTime() < A.FarmeoFinVuelta + Retraso);
        var a = Calcular(A.FarmeoInicio, tienes, A.FarmeoFaltaban, A.FarmeoVueltas, f.opcion.PorVuelta, _bazar, esperando, A.FarmeoPorVuelta);
        if (a.Medido && !esperando && _medida != A.FarmeoFinVuelta) { _medida = A.FarmeoFinVuelta; if (A.FarmeoPorVuelta != a.PorVuelta) { A.FarmeoPorVuelta = a.PorVuelta; A.Guardar(); } }
        // Con la vuelta siguiente a medias, la media es la que se tomó al acabar la anterior
        return a.Medido && A.FarmeoPorVuelta > 0 ? a with { PorVuelta = A.FarmeoPorVuelta, VueltasMas = Vueltas(a.Faltan, A.FarmeoPorVuelta) } : a;
    }

    internal static readonly TimeSpan Retraso = TimeSpan.FromMinutes(5);
    private static DateTime _medida;
    private static int _bazar;   // lo que entró (+) o salió (−) por el Bazar desde que empezaste

    /// <param name="bazar">Lo comprado menos lo vendido o puesto a la venta desde que empezaste: no es farmeo.</param>
    /// <param name="esperando">La última vuelta aún no se ve en la API: se usa la media anterior (o lo típico).</param>
    internal static Avance Calcular(int inicio, int tienes, int faltaban, int vueltas, int estimado, int bazar = 0, bool esperando = false, int anterior = 0)
    {
        int ganado = Math.Max(0, tienes - inicio - bazar);
        int faltan = Math.Max(0, faltaban - Math.Max(0, ganado + bazar));   // lo comprado también cuenta para la meta, no para la media
        bool medido = esperando ? anterior > 0 : vueltas > 0 && ganado > 0;
        int porVuelta = !medido ? estimado : esperando ? anterior : Math.Max(1, (int)Math.Round(ganado / (double)vueltas));
        return new Avance(ganado, faltan, porVuelta, medido, Vueltas(faltan, porVuelta), Math.Max(0, bazar), esperando);
    }

    /// <summary>Lo que entró por el Bazar desde una fecha, menos lo vendido y lo que sigue puesto a la venta.</summary>
    internal static int PorElBazar(int objeto, DateTime desde, IEnumerable<Comercio.Transaccion> historial, IEnumerable<Comercio.Orden> ordenes) =>
        historial.Where(t => t.Id == objeto && t.Compra && t.Fecha.ToUniversalTime() >= desde).Sum(t => t.Cantidad)
        // Una venta cuenta cuando la pusiste: las de órdenes de antes de empezar ya no estaban en tu cuenta
        - ordenes.Where(o => o.Id == objeto && !o.Compra && o.Creada.ToUniversalTime() >= desde).Sum(o => o.Cantidad);

    /// <summary>3.8: tras leer la cuenta, mira qué compraste (sin el permiso del Bazar no se puede saber).</summary>
    public static async Task LeerBazar()
    {
        if (Actual is not { } f || A.FarmeoDesde == default) return;
        try
        {
            var h = await Comercio.Bazar.Historial(); var o = await Comercio.Bazar.Ordenes();
            if (Actual?.objeto == f.objeto) _bazar = PorElBazar(f.objeto, A.FarmeoDesde, h, o);
        }
        catch (Exception ex) { Registro.Escribir("Farmeo (compras del Bazar): " + ex.Message); }
    }

    /// <summary>Una línea para la meta: «Farmeando oricalco en Ribera Maldita · +120 de 424 · vuelta 3 · ~5 vueltas más».</summary>
    public static string Resumen(DatosCuenta? cuenta)
    {
        if (Actual is not { } f || Cuenta(cuenta) is not { } a) return "";
        var nombre = Estado.Catalogo?.Buscar(f.objeto)?.Nombre ?? "material";
        if (a.Faltan == 0) return $"🌾 ¡Ya tienes todo el {nombre} que faltaba! Puedes parar de farmear.";
        return $"🌾 Farmeando {nombre} en {f.opcion.Ruta.Nombre} · llevas +{a.Ganado:N0} de {A.FarmeoFaltaban:N0} · "
            + (A.FarmeoVueltas > 0 ? $"{A.FarmeoVueltas} {(A.FarmeoVueltas == 1 ? "vuelta" : "vueltas")} hechas · " : "")
            + (a.Comprado > 0 ? $"{a.Comprado:N0} comprados aparte · " : "")
            + $"~{a.VueltasMas} {(a.VueltasMas == 1 ? "vuelta" : "vueltas")} más ({(a.Medido ? "te da" : "suele dar")} ~{a.PorVuelta} por vuelta"
            + (a.Esperando ? "; la última vuelta se verá en unos minutos)" : a.Medido ? ")" : "; tras tu primera vuelta lo ajusto con lo que saques)");
    }
}
