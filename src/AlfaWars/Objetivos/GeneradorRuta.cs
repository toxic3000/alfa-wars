using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Objetivos;

public enum Fuente { Tienes, Receta, Forja, Coleccion, Reciclar, Nota, Vendedor, Bazar, Desconocida }

/// <summary>Cómo se decide entre fabricar y comprar.</summary>
public enum ModoRuta { Barato, Fabricar, Comprar }

/// <summary>Fases de una ruta, en el orden en que conviene hacerlas.</summary>
public enum Fase { Comprar, Vendedores, Conseguir, Colecciones, Fabricar, Forja }

/// <summary>Un nodo del árbol "qué necesito para conseguir este objeto".</summary>
public sealed class NodoRuta
{
    public int Id { get; init; }
    public Objeto? Objeto { get; init; }
    public string? NombreAlt { get; init; }
    public string Nombre => Objeto?.Nombre ?? NombreAlt ?? $"Objeto {Id}";
    public string? IconoAlt { get; init; }
    public string Icono => Objeto?.Icono ?? IconoAlt ?? "";
    public int Necesitas { get; init; }
    public int Tienes { get; set; }
    public int Faltan => Necesitas - Tienes;
    public Fuente Fuente { get; set; }
    public string Detalle { get; set; } = "";
    public Logro? Logro { get; set; }
    public Venta? Venta { get; set; }
    public Receta? Receta { get; set; }
    /// <summary>Precio de venta en el Bazar por unidad (cobre), si se conoce.</summary>
    public int? Precio { get; set; }
    /// <summary>Profundidad en el árbol (0 = el objetivo).</summary>
    public int Profundidad { get; init; }
    public List<NodoRuta> Hijos { get; } = new();
    public bool Hecho => Faltan <= 0;
    public bool Manual { get; set; }
    public bool SinDisciplina { get; set; }
    /// <summary>Personaje que puede fabricarlo (el de mejor nivel en la disciplina).</summary>
    public string? Artesano { get; set; }
    public string Clave => Id != 0 ? Id.ToString() : "t:" + (NombreAlt ?? "");

    public string Etiqueta => Fuente switch
    {
        Fuente.Tienes => Manual ? "Hecho a mano" : "Ya lo tienes",
        Fuente.Receta => "Fabricar",
        Fuente.Forja => "Forja Mística",
        Fuente.Coleccion => "Colección",
        Fuente.Reciclar => "Reciclar",
        Fuente.Nota => "Cómo se consigue",
        Fuente.Vendedor => "Vendedor",
        Fuente.Bazar => "Bazar",
        _ => "Sin fuente conocida",
    };

    public Fase Fase => Fuente switch
    {
        Fuente.Bazar => Fase.Comprar,
        Fuente.Vendedor => Fase.Vendedores,
        Fuente.Coleccion => Fase.Colecciones,
        Fuente.Receta => Fase.Fabricar,
        Fuente.Forja => Fase.Forja,
        _ => Fase.Conseguir,
    };
}

/// <summary>Paso lineal de una ruta: qué hacer, cuánto, y en qué fase.</summary>
public sealed record PasoRuta(NodoRuta Nodo, string Texto, string Nota, Fase Fase = Fase.Conseguir, int Cantidad = 1);

/// <summary>Genera automáticamente la ruta para conseguir cualquier objeto del catálogo.</summary>
public sealed class GeneradorRuta
{
    private const int ProfundidadMax = 10;
    private readonly Catalogo _cat;
    private readonly DatosCuenta? _cuenta;
    private readonly Dictionary<int, int> _reserva;
    private readonly HashSet<string> _manuales;
    private readonly IReadOnlyDictionary<int, int> _precios;
    private readonly ModoRuta _modo;
    private readonly Dictionary<int, long?> _costeMemo = new();
    private readonly Dictionary<int, long> _parcialMemo = new();

    /// <summary>Objetos cuyo precio en el Bazar haría falta para decidir mejor (se piden y se vuelve a generar).</summary>
    public HashSet<int> PreciosQueFaltan { get; } = new();

    /// <param name="manuales">Claves de nodos que el jugador marcó como hechos (ver <see cref="NodoRuta.Clave"/>).</param>
    /// <param name="reserva">Inventario disponible compartido entre objetivos; si es null se copia el de la cuenta.</param>
    public GeneradorRuta(Catalogo cat, DatosCuenta? cuenta, IEnumerable<string>? manuales = null,
        IReadOnlyDictionary<int, int>? precios = null, ModoRuta modo = ModoRuta.Barato, Dictionary<int, int>? reserva = null)
    {
        _cat = cat;
        _cuenta = cuenta;
        _manuales = manuales?.ToHashSet() ?? new();
        _precios = precios ?? new Dictionary<int, int>();
        _modo = modo;
        // Cada material que "usa" un nodo deja de estar libre para otro (y para otros objetivos).
        _reserva = reserva ?? (cuenta is null ? new() : new(cuenta.Objetos));
    }

    public NodoRuta Generar(int id, int cantidad = 1) => Nodo(id, cantidad, new HashSet<int>(), 0);

    /// <summary>Ruta para completar un logro o colección: sus pasos, y lo que haga falta para cada objeto que pide.</summary>
    public NodoRuta GenerarLogro(int logroId)
    {
        var l = _cat.LogroPorId.GetValueOrDefault(logroId);
        var icono = l is { Icono.Length: > 0 } ? l.Icono : _cat.CategoriaDe.GetValueOrDefault(logroId)?.Icono ?? "";
        var n = new NodoRuta { Id = 0, NombreAlt = l?.Nombre ?? $"Logro {logroId}", IconoAlt = icono, Necesitas = 1 };
        if (l is null) { n.Fuente = Fuente.Desconocida; return n; }
        if (_cuenta?.LogrosHechos.Contains(logroId) == true) { n.Tienes = 1; n.Fuente = Fuente.Tienes; n.Detalle = "Logro completado"; return n; }
        Coleccion(n, l, null, new HashSet<int>(), 0);
        if (l.Pedidos.Length == 0)
        {
            // Logro sin pasos con objeto: el progreso es un contador (p. ej. «derrota 500 enemigos»)
            var av = _cuenta?.AvanceLogros.GetValueOrDefault(l.Id);
            n.Hijos.Add(new NodoRuta { Id = 0, NombreAlt = l.Descripcion.Length > 0 ? l.Requisito : l.Texto, Necesitas = 1, Fuente = Fuente.Nota,
                Detalle = av is { total: > 0 } a ? $"Llevas {a.hechos} de {a.total}" : "Según el requisito del logro", Profundidad = 1 });
        }
        return n;
    }

    // ---------------- costes (para decidir fabricar o comprar) ----------------

    private int? PrecioBazar(int id)
    {
        if (_cat.Buscar(id) is { Ligado: true }) return null;
        if (_precios.TryGetValue(id, out var p)) return p > 0 ? p : null;
        PreciosQueFaltan.Add(id);
        return null;
    }

    private int? PrecioVendedorOro(int id) =>
        _cat.Vendedores.TryGetValue(id, out var v) ? v.Where(x => x.Oro > 0).Select(x => (int?)x.Oro).Min() : null;

    /// <summary>Coste en cobre de una unidad, sin contar el inventario. Null si no se puede saber.</summary>
    private long? CosteUnidad(int id, int prof = 0)
    {
        if (_costeMemo.TryGetValue(id, out var m)) return m;
        if (prof > 6) return null;
        _costeMemo[id] = null; // evita ciclos mientras se calcula
        long? mejor = PrecioBazar(id);
        if (PrecioVendedorOro(id) is int v && (mejor is null || v < mejor)) mejor = v;
        if (_cat.RecetasDe.TryGetValue(id, out var recetas))
            foreach (var r in recetas)
                if (CosteReceta(r, prof) is long c && (mejor is null || c < mejor)) mejor = c;
        _costeMemo[id] = mejor;
        return mejor;
    }

    private long? CosteReceta(Receta r, int prof = 0)
    {
        long total = 0;
        foreach (var i in r.Ingredientes)
        {
            if (CosteUnidad(i.Id, prof + 1) is not long c) return null;
            total += c * i.Cantidad;
        }
        return total / Math.Max(1, r.Cantidad);
    }

    /// <summary>
    /// Coste en oro de lo que sí tiene precio (lo ligado a la cuenta cuenta 0). Sirve para comparar con comprar
    /// el objeto ya hecho cuando el coste completo no se puede saber (p. ej. dones de una legendaria).
    /// </summary>
    private long CosteParcial(int id, int prof = 0)
    {
        if (_parcialMemo.TryGetValue(id, out var m)) return m;
        if (CosteUnidad(id) is long exacto) return _parcialMemo[id] = exacto;
        if (prof > 8) return 0;
        _parcialMemo[id] = 0; // evita ciclos
        long mejor = 0;
        var recetas = _cat.RecetasDe.GetValueOrDefault(id);
        if (recetas is { Count: > 0 })
            mejor = recetas.Min(r => r.Ingredientes.Sum(i => CosteParcial(i.Id, prof + 1) * i.Cantidad) / Math.Max(1, r.Cantidad));
        return _parcialMemo[id] = mejor;
    }

    // ---------------- árbol ----------------

    private NodoRuta Nodo(int id, int cantidad, HashSet<int> camino, int prof)
    {
        int libres = _reserva.GetValueOrDefault(id);
        int usa = Math.Min(libres, cantidad);
        _reserva[id] = libres - usa;
        var n = new NodoRuta { Id = id, Objeto = _cat.Buscar(id), Necesitas = cantidad, Tienes = usa, Profundidad = prof };
        if (n.Faltan > 0 && _manuales.Contains(n.Clave)) { n.Tienes = n.Necesitas; n.Manual = true; n.Detalle = "Marcado a mano como hecho"; }
        if (n.Faltan <= 0) { n.Fuente = Fuente.Tienes; return n; }

        if (prof >= ProfundidadMax || !camino.Add(id)) { n.Fuente = Fuente.Desconocida; n.Detalle = "Consulta la wiki para ver de dónde sale"; return n; }
        try { Decidir(n, camino, prof); }
        finally { camino.Remove(id); }
        return n;
    }

    private void Decidir(NodoRuta n, HashSet<int> camino, int prof)
    {
        int id = n.Id;
        bool comerciable = n.Objeto is { Ligado: false };
        var recetas = _cat.RecetasDe.GetValueOrDefault(id) ?? new List<Receta>();
        // Las recetas de Forja de la wiki para materiales comerciables suelen ser promociones con azar: solo en modo Barato si salen a cuenta.
        var utiles = recetas.Where(r => !r.Forja || r.Revisada || !comerciable || _modo == ModoRuta.Barato).ToList();
        int? bazar = comerciable ? PrecioBazar(id) : null;
        var venta = MejorVenta(_cat.Vendedores.GetValueOrDefault(id));

        Receta? receta = utiles.Count == 0 ? null
            : utiles.OrderBy(r => CosteReceta(r) ?? long.MaxValue).ThenBy(r => r.Forja ? 1 : 0).First();
        long? cFab = receta is null ? null : CosteReceta(receta);
        // Si el coste exacto de fabricar no se sabe (hay partes ligadas a la cuenta), se compara con lo que sí se sabe.
        if (cFab is null && receta is not null && _modo == ModoRuta.Barato)
            cFab = receta.Ingredientes.Sum(i => CosteParcial(i.Id) * i.Cantidad) / Math.Max(1, receta.Cantidad);
        long? cBazar = bazar;
        long? cVend = venta?.Oro > 0 ? venta.Oro : null;
        bool recetaSegura = receta is not null && !(receta.Forja && comerciable && !receta.Revisada);

        string eleccion = _modo switch
        {
            ModoRuta.Comprar => cBazar is not null ? "bazar" : cVend is not null ? "vendedor" : receta is not null ? "receta" : venta is not null ? "vendedor" : comerciable ? "bazar" : "otro",
            ModoRuta.Fabricar => recetaSegura ? "receta" : venta is not null ? "vendedor" : comerciable ? "bazar" : receta is not null ? "receta" : "otro",
            _ => Barato(cFab, cBazar, cVend, receta, recetaSegura, venta, comerciable),
        };

        switch (eleccion)
        {
            case "receta": Fabricar(n, receta!, camino, prof); break;
            case "bazar":
                n.Fuente = Fuente.Bazar; n.Precio = bazar;
                n.Detalle = bazar is int pb ? $"Bazar: {Moneda((long)pb * n.Faltan)}" : "Cómpralo en el Bazar o recógelo";
                break;
            case "vendedor": Vendedor(n, venta!, camino, prof); break;
            default: Otros(n, camino, prof); break;
        }
    }

    private static string Barato(long? cFab, long? cBazar, long? cVend, Receta? receta, bool recetaSegura, Venta? venta, bool comerciable)
    {
        var opciones = new List<(string, long)>();
        if (cFab is long f) opciones.Add(("receta", f));
        if (cBazar is long b) opciones.Add(("bazar", b));
        if (cVend is long v) opciones.Add(("vendedor", v));
        // A igual precio, mejor comprar (menos pasos).
        if (opciones.Count > 0) return opciones.OrderBy(o => o.Item2).ThenBy(o => o.Item1 == "receta" ? 1 : 0).First().Item1;
        if (recetaSegura) return "receta";
        if (venta is not null) return "vendedor";
        if (comerciable) return "bazar";
        return receta is not null ? "receta" : "otro";
    }

    /// <summary>Elige el vendedor: oro primero; si no, el que puedes pagar con tu cartera; si no, el más simple.</summary>
    private Venta? MejorVenta(List<Venta>? ventas)
    {
        if (ventas is null || ventas.Count == 0) return null;
        var oro = ventas.Where(v => v.Oro > 0).OrderBy(v => v.Oro).FirstOrDefault();
        if (oro is not null) return oro;
        if (_cuenta is not null)
        {
            var cartera = _cuenta.Cartera.ToDictionary(c => c.id, c => c.valor);
            var pagable = ventas.FirstOrDefault(v => v.Coste.All(c => c.Moneda > 0 && cartera.GetValueOrDefault(c.Moneda) >= c.Valor));
            if (pagable is not null) return pagable;
        }
        return ventas.OrderBy(v => v.Coste.Length).First();
    }

    private void Fabricar(NodoRuta n, Receta r, HashSet<int> camino, int prof)
    {
        int veces = (int)Math.Ceiling(n.Faltan / (double)Math.Max(1, r.Cantidad));
        n.Receta = r;
        n.Fuente = r.Forja ? Fuente.Forja : Fuente.Receta;
        string extra = (veces > 1 ? $" · {veces} veces" : "") + (r.Cantidad > 1 ? $" · da {r.Cantidad} por vez" : "");
        if (r.Forja)
            n.Detalle = "Combínalo en la Forja Mística (Arco del León)" + extra;
        else
        {
            n.Detalle = $"{(r.Disciplinas.Length > 3 ? "Cualquier disciplina" : string.Join(" / ", r.Disciplinas.Select(Traducir)))} · nivel {r.Nivel}" + extra;
            if (_cuenta is { Personajes.Count: > 0 })
            {
                var artesano = _cuenta.Personajes
                    .SelectMany(p => p.Disciplinas.Where(d => r.Disciplinas.Contains(d.Nombre)).Select(d => (p.Nombre, d.Nivel)))
                    .OrderByDescending(x => x.Nivel).FirstOrDefault();
                if (artesano.Nombre is not null && artesano.Nivel >= r.Nivel) n.Artesano = artesano.Nombre;
                else
                {
                    n.SinDisciplina = true;
                    n.Detalle += artesano.Nombre is null ? " · ⚠ ningún personaje tiene esta disciplina"
                        : $" · ⚠ tu mejor nivel es {artesano.Nivel} ({artesano.Nombre})";
                }
            }
        }
        foreach (var ing in r.Ingredientes)
            n.Hijos.Add(Nodo(ing.Id, ing.Cantidad * veces, camino, prof + 1));
    }

    private void Vendedor(NodoRuta n, Venta v, HashSet<int> camino, int prof)
    {
        n.Fuente = Fuente.Vendedor;
        n.Venta = v;
        var monedas = ClienteGw2.MonedasCache;
        string Pago(Precio p) => p.Moneda switch
        {
            1 => Moneda((long)p.Valor * n.Faltan),
            > 0 => $"{(long)p.Valor * n.Faltan:N0} {monedas?.GetValueOrDefault(p.Moneda)?.Nombre ?? "moneda " + p.Moneda}",
            < 0 => $"{(long)p.Valor * n.Faltan:N0} × {_cat.Buscar(-p.Moneda)?.Nombre ?? "objeto"}",
            _ => $"{(long)p.Valor * n.Faltan:N0} {p.MonedaTexto}",
        };
        n.Detalle = $"Vendedor: {(v.Vendedor.Length > 0 ? v.Vendedor : "ver la wiki")} · {string.Join(" + ", v.Coste.Select(Pago))}";
        // Si se paga con objetos, también hay que conseguirlos.
        foreach (var p in v.Coste.Where(p => p.Moneda < 0))
            n.Hijos.Add(Nodo(-p.Moneda, p.Valor * n.Faltan, camino, prof + 1));
    }

    private void Otros(NodoRuta n, HashSet<int> camino, int prof)
    {
        int id = n.Id;
        if (_cat.LogrosQueDan.TryGetValue(id, out var logros))
            Coleccion(n, logros.OrderByDescending(x => x.Pedidos.Length).First(), null, camino, prof);
        else if (_cat.Fuentes.TryGetValue(id, out var nota)) { n.Fuente = Fuente.Nota; n.Detalle = nota; }
        else if (Reciclado(n) is { } origen)
        {
            n.Fuente = Fuente.Reciclar;
            n.Detalle = $"Sale de reciclar {origen.Nombre}";
            n.Hijos.Add(Nodo(origen.Id, n.Faltan, camino, prof + 1));
        }
        else if (CofreQueLoContiene(n) is { } cofre)
            Coleccion(n, cofre.logro, cofre.cofre, camino, prof);
        else { n.Fuente = Fuente.Desconocida; n.Detalle = "Consulta la wiki para ver de dónde sale"; }
    }

    private void Coleccion(NodoRuta n, Logro l, Objeto? cofre, HashSet<int> camino, int prof)
    {
        n.Fuente = Fuente.Coleccion;
        n.Logro = l;
        var av = _cuenta?.AvanceLogros.GetValueOrDefault(l.Id);
        n.Detalle = l.Nombre + (av is { total: > 0 } a ? $" · {a.hechos}/{a.total}" : l.Pasos > 0 ? $" · {l.Pasos} pasos" : "")
            + (cofre is null ? "" : $" · premio: {cofre.Nombre}");
        if (_cuenta?.LogrosHechos.Contains(l.Id) == true) return;
        var hechos = _cuenta?.PasosHechos.GetValueOrDefault(l.Id);
        for (int i = 0; i < l.Pedidos.Length; i++)
        {
            var p = l.Pedidos[i];
            NodoRuta h;
            if (hechos?.Contains(i) == true)
                h = new NodoRuta { Id = p.Id, Objeto = _cat.Buscar(p.Id), NombreAlt = p.Texto, Necesitas = 1, Tienes = 1, Fuente = Fuente.Tienes, Detalle = "Hecho en la colección", Profundidad = prof + 1 };
            else if (p.Id == 0 || _cat.Buscar(p.Id) is null)
            {
                // Paso sin objeto en la API: la propia colección dice qué hacer.
                h = new NodoRuta { Id = 0, NombreAlt = p.Texto.Length > 0 ? p.Texto : $"Paso {i + 1} de «{l.Nombre}»", Necesitas = 1, Fuente = Fuente.Nota, Detalle = $"Paso {i + 1} de «{l.Nombre}»", Profundidad = prof + 1 };
                if (_manuales.Contains(h.Clave)) { h.Tienes = 1; h.Manual = true; h.Fuente = Fuente.Tienes; h.Detalle = "Marcado a mano como hecho"; }
            }
            else
            {
                h = Nodo(p.Id, 1, camino, prof + 1);
                if (p.Texto.Length > 0 && h.Faltan > 0) h.Detalle = p.Texto + (h.Detalle.Length > 0 ? " · " + h.Detalle : "");
            }
            n.Hijos.Add(h);
        }
    }

    private static readonly System.Text.RegularExpressions.Regex PatronReciclado =
        new(@"^Reciclado (?:de la|del|de los|de las|de el|de) (.+?)\.", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>"Reciclado de la X. …" → el objeto X.</summary>
    private Objeto? Reciclado(NodoRuta n)
    {
        var m = PatronReciclado.Match(n.Objeto?.Descripcion ?? "");
        return m.Success && _cat.PorNombre.TryGetValue(m.Groups[1].Value.Trim().ToLowerInvariant(), out var o) && o.Id != n.Id ? o : null;
    }

    /// <summary>Un cofre de premio de colección cuya descripción dice que contiene este objeto.</summary>
    private (Objeto cofre, Logro logro)? CofreQueLoContiene(NodoRuta n)
    {
        if (n.Objeto is null || n.Nombre.Length < 4) return null;
        var nombre = n.Nombre.ToLowerInvariant();
        foreach (var c in _cat.CofresDePremio)
            if (c.desc.Contains(nombre)) return (c.cofre, c.logro);
        return null;
    }

    // ---------------- utilidades sobre el árbol ----------------

    /// <summary>Pide al Bazar los precios que falten en el árbol y devuelve el coste en cobre de lo que se compra.</summary>
    public static async Task<long> PonerPrecios(NodoRuta raiz)
    {
        var todos = Recorrer(raiz).Where(x => x.Faltan > 0 && x.Id > 0).ToList();
        var faltan = todos.Where(x => x.Precio is null).Select(x => x.Id).ToList();
        if (faltan.Count > 0)
        {
            var precios = await Catalogo.Precios(faltan);
            foreach (var x in todos) x.Precio ??= precios.TryGetValue(x.Id, out var p) ? p : null;
        }
        return ListaCompra(raiz).Sum(x => (long)(x.precio ?? 0) * x.faltan);
    }

    /// <summary>Todos los nodos del árbol (recorrido con pila: rápido aunque el árbol sea muy hondo).</summary>
    public static IEnumerable<NodoRuta> Recorrer(NodoRuta raiz)
    {
        var pila = new Stack<NodoRuta>();
        pila.Push(raiz);
        while (pila.Count > 0)
        {
            var n = pila.Pop();
            yield return n;
            for (int i = n.Hijos.Count - 1; i >= 0; i--) pila.Push(n.Hijos[i]);
        }
    }

    /// <summary>Oro que falta pagar (Bazar + vendedores en oro) según los precios ya conocidos.</summary>
    public static long OroRestante(NodoRuta raiz) =>
        ListaCompra(raiz).Sum(x => (long)(x.precio ?? 0) * x.faltan) + CosteVendedores(raiz).GetValueOrDefault(1);

    /// <summary>Materiales que se compran en el Bazar (sumados en todo el árbol).</summary>
    public static List<(NodoRuta nodo, int faltan, int? precio)> ListaCompra(NodoRuta raiz) =>
        Recorrer(raiz).Where(x => x.Faltan > 0 && x.Fuente is Fuente.Bazar)
            .GroupBy(x => x.Id)
            .Select(g => (g.First(), g.Sum(x => x.Faltan), g.First().Precio))
            .OrderByDescending(x => (long)(x.Item3 ?? 0) * x.Item2).ToList();

    /// <summary>Lo que hay que pagar a vendedores, sumado por moneda (id &gt; 0; 1 = oro).</summary>
    public static Dictionary<int, long> CosteVendedores(NodoRuta raiz)
    {
        var total = new Dictionary<int, long>();
        foreach (var n in Recorrer(raiz).Where(x => x.Fuente == Fuente.Vendedor && x.Faltan > 0 && x.Venta is not null))
            foreach (var p in n.Venta!.Coste.Where(p => p.Moneda > 0))
                total[p.Moneda] = total.GetValueOrDefault(p.Moneda) + (long)p.Valor * n.Faltan;
        return total;
    }

    /// <summary>
    /// Ruta en orden, por fases: comprar → vendedores → conseguir → colecciones → fabricar (de lo más hondo a lo más alto) → forja.
    /// Los pasos del mismo objeto se juntan sumando cantidades.
    /// </summary>
    public static List<PasoRuta> Pasos(NodoRuta raiz)
    {
        var grupos = new Dictionary<string, (NodoRuta primero, int faltan, int hondura, int orden)>();
        int orden = 0;
        void Visitar(NodoRuta n)
        {
            foreach (var h in n.Hijos) Visitar(h);
            if (n.Faltan <= 0) return;
            var k = n.Fuente + ":" + n.Clave;
            grupos[k] = grupos.TryGetValue(k, out var g)
                ? (g.primero, g.faltan + n.Faltan, Math.Max(g.hondura, n.Profundidad), g.orden)
                : (n, n.Faltan, n.Profundidad, orden++);
        }
        Visitar(raiz);

        return grupos.Values
            .OrderBy(g => g.primero.Fase)
            .ThenBy(g => g.primero.Fase is Fase.Fabricar or Fase.Forja ? -g.hondura : 0)
            .ThenBy(g => g.orden)
            .Select(g => Paso(g.primero, g.faltan)).ToList();
    }

    private static PasoRuta Paso(NodoRuta n, int faltan)
    {
        string cant = faltan > 1 ? $" ×{faltan:N0}" : "";
        string nota = n.Detalle;
        if (n.Fuente == Fuente.Bazar && n.Precio is int p) nota = $"Bazar: {Moneda((long)p * faltan)}";
        if (n.Artesano is not null) nota += $" · lo fabrica {n.Artesano}";
        var texto = n.Fuente switch
        {
            Fuente.Receta => $"Fabrica {n.Nombre}{cant}",
            Fuente.Forja => $"Forja {n.Nombre}{cant}",
            Fuente.Coleccion => $"Completa «{n.Logro!.Nombre}»",
            Fuente.Reciclar => $"Recicla para sacar {n.Nombre}{cant}",
            Fuente.Vendedor => $"Compra {n.Nombre}{cant} a un vendedor",
            Fuente.Bazar => $"Compra {n.Nombre}{cant} en el Bazar",
            Fuente.Nota when n.Objeto is null => n.Nombre,
            _ => $"Consigue {n.Nombre}{cant}",
        };
        return new PasoRuta(n, texto, nota, n.Fase, faltan);
    }

    public static string NombreFase(Fase f) => f switch
    {
        Fase.Comprar => "1 · Comprar en el Bazar",
        Fase.Vendedores => "2 · Comprar a vendedores",
        Fase.Conseguir => "3 · Conseguir en el mundo",
        Fase.Colecciones => "4 · Colecciones y logros",
        Fase.Fabricar => "5 · Fabricar",
        _ => "6 · Forja Mística",
    };

    public static string Moneda(long cobre)
    {
        long o = cobre / 10000, p = cobre / 100 % 100, c = cobre % 100;
        return o > 0 ? $"{o:N0} o {p} p" : p > 0 ? $"{p} p {c} c" : $"{c} c";
    }

    private static string Traducir(string d) => d switch
    {
        "Armorsmith" => "Forjador de armaduras", "Artificer" => "Artificiero", "Chef" => "Cocinero",
        "Huntsman" => "Cazador", "Jeweler" => "Joyero", "Leatherworker" => "Peletero",
        "Tailor" => "Sastre", "Weaponsmith" => "Armero", "Scribe" => "Escriba", _ => d,
    };
}
