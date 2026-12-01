using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Objetivos;

public enum Fuente { Tienes, Receta, Forja, Coleccion, Reciclar, Nota, Vendedor, Bazar, Desconocida, Abrir }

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
    public override string ToString() => Nombre;   // lo que lee el lector de pantalla en el árbol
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
    /// <summary>La misma unidad que ya sale en otra parte de la ruta (registrar en una colección y luego reciclar): no cuenta dos veces.</summary>
    public bool Reutilizado { get; init; }
    /// <summary>0.9.14: paso de colección ya hecho: no necesita nada tuyo (antes apartaba ese objeto de «Qué vender»).</summary>
    public bool Registrado { get; init; }
    /// <summary>0.9.16: paso de colección que ya tienes y solo falta usar o equipar (no cuesta nada).</summary>
    public bool PorRegistrar { get; init; }
    /// <summary>Unidades que salen de lo que sobra de otro paso de la ruta (ya descontadas de <see cref="Necesitas"/>).</summary>
    public int DeSobra { get; set; }
    /// <summary>Es la hoja de receta que hay que usar antes de fabricar el paso de arriba.</summary>
    public bool AprendeReceta { get; set; }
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
        Fuente.Abrir => "Abrir una caja",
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
    private readonly Dictionary<int, long> _cartera;
    /// <summary>Unidades que sobran de una fabricación o compra por lotes de esta ruta (se usan antes de pagar otra tanda).</summary>
    private readonly Dictionary<int, int> _sobras = new();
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
        IReadOnlyDictionary<int, int>? precios = null, ModoRuta modo = ModoRuta.Barato, Dictionary<int, int>? reserva = null,
        (HashSet<int> recetas, HashSet<int> hojas)? yaPedidas = null, Dictionary<int, long>? cartera = null)
    {
        // Las monedas (karma, laureles, reliquias…) también se reservan: lo que paga una rama ya no está libre para otra ni para
        // otro objetivo (antes, con 400 laureles, dos ramas de 300 contaban cada una con los 400)
        _cartera = cartera ?? (cuenta is null ? new() : cuenta.Cartera.GroupBy(c => c.id).ToDictionary(g => g.Key, g => (long)g.Sum(c => c.valor)));
        // Las recetas y hojas ya pedidas se comparten entre objetivos: una receta se aprende una vez por cuenta (antes, dos objetivos
        // con la misma receta pedían dos hojas)
        if (yaPedidas is { } yp) { _recetasPorAprender = yp.recetas; _hojasPedidas = yp.hojas; }
        _cat = cat;
        _cuenta = cuenta;
        _manuales = manuales?.ToHashSet() ?? new();
        _precios = precios ?? new Dictionary<int, int>();
        _modo = modo;
        // Cada material que "usa" un nodo deja de estar libre para otro (y para otros objetivos).
        _reserva = reserva ?? (cuenta is null ? new() : cuenta.Usables());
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
        // Lo que sobra de otra fabricación o compra de esta ruta (una receta que da 5, una oferta «10 por 1») cubre lo que se pueda.
        // Antes cada rama redondeaba por su cuenta y se pagaban tandas de más (dos lingotes donde bastaba uno).
        int deSobra = 0;
        if (cantidad - usa > 0 && _sobras.GetValueOrDefault(id) is var sobra and > 0)
        {
            deSobra = Math.Min(sobra, cantidad - usa);
            _sobras[id] = sobra - deSobra;
        }
        if (deSobra > 0 && usa == 0 && deSobra == cantidad)
            return new NodoRuta { Id = id, Objeto = _cat.Buscar(id), Necesitas = cantidad, Tienes = cantidad, Fuente = Fuente.Tienes, Reutilizado = true, Profundidad = prof,
                Detalle = $"Sale de lo que sobra al conseguirlo en otro paso de esta ruta" };
        var n = new NodoRuta { Id = id, Objeto = _cat.Buscar(id), Necesitas = cantidad - deSobra, Tienes = usa, Profundidad = prof };
        if (deSobra > 0) n.DeSobra = deSobra;
        if (n.Faltan > 0 && _manuales.Contains(n.Clave)) { n.Tienes = n.Necesitas; n.Manual = true; n.Detalle = "Marcado a mano como hecho"; }
        if (n.Faltan <= 0) { n.Fuente = Fuente.Tienes; return n; }

        // Demasiado hondo o en un ciclo (p. ej. promociones de la Forja que van y vuelven): sin bajar más,
        // pero si se compra o se sabe de dónde sale, se dice (antes quedaba «sin fuente»).
        if (prof >= ProfundidadMax || !camino.Add(id)) { SinBajar(n); return n; }
        try { Decidir(n, camino, prof); }
        finally { camino.Remove(id); }
        if (n.DeSobra > 0) n.Detalle += $" · {n.DeSobra:N0} más salen de lo que sobra de otro paso";
        return n;
    }

    /// <summary>Fuente de un objeto sin abrir su receta: Bazar, vendedor en oro, nota o descripción del juego.</summary>
    private void SinBajar(NodoRuta n)
    {
        if (n.Objeto is { Ligado: false } && PrecioBazar(n.Id) is int pb)
        {
            n.Fuente = Fuente.Bazar; n.Precio = pb; n.Detalle = TextoBazar(pb, n.Faltan);
            return;
        }
        if (MejorVenta(_cat.Vendedores.GetValueOrDefault(n.Id)) is { Oro: > 0 } v) { Vendedor(n, v, new HashSet<int>(), ProfundidadMax); return; }
        if (!Nota(n)) { n.Fuente = Fuente.Desconocida; n.Detalle = "Consulta la wiki para ver de dónde sale"; }
    }

    /// <summary>Nota propia o, si no hay, la descripción del juego cuando explica de dónde sale. True si la puso.</summary>
    private bool Nota(NodoRuta n)
    {
        if (_cat.Fuentes.TryGetValue(n.Id, out var nota)) { n.Fuente = Fuente.Nota; n.Detalle = nota; return true; }
        if (ComoSeConsigue(n.Objeto?.Descripcion) is { } d) { n.Fuente = Fuente.Nota; n.Detalle = "Según el juego: " + d; return true; }
        return false;
    }

    private static readonly string[] PistasDeOrigen =
    {
        "se consigue", "se obtiene", "se encuentra", "se gana", "se puede conseguir", "se puede obtener", "dejado por", "lo deja", "la deja",
        "lo sueltan", "los sueltan", "las sueltan", "sueltan", "botín", "se recicla de", "se recicla a partir", "se recicla en", "reciclado de", "reciclado del",
        "se compra", "cómpralo", "cómpralas", "cómpralos", "lo vende", "los vende", "que vende", "recompensa de", "sale de", "se crea en", "se recoge",
        "recolectado", "recogido", "se saquea", "saquea", "de los cofres", "del cofre",
        "soltado por", "soltada por", "soltados por", "soltadas por", "comprado a", "comprada a", "extraído de", "extraída de", "completa eventos",
        "completa el ", "completa la ", "completa los ", "completa las ", "derrota a", "después de derrotar", "al derrotar",
    };

    // Descripciones que cuentan para qué sirve el objeto, no de dónde sale («Combínalo en la Forja…», «En la Forja Mística, combina…»)
    private static readonly string[] PistasDeUso = { "combínalo", "combina ", "úsalo", "usa esta", "usa este", "se utiliza para", "se usa para", "recicla para", "recicla esta" };

    /// <summary>
    /// La descripción del objeto si cuenta de dónde sale («Se consigue jugando en los Fractales…», «Dejado por…»),
    /// sin etiquetas de formato. Null si es genérica («Este objeto solo tiene valor…», «Ingrediente»).
    /// </summary>
    internal static string? ComoSeConsigue(string? descripcion)
    {
        if (string.IsNullOrWhiteSpace(descripcion)) return null;
        var d = System.Text.RegularExpressions.Regex.Replace(descripcion, "<[^>]+>", "").Replace('\n', ' ').Trim();
        while (d.Contains("  ")) d = d.Replace("  ", " ");
        if (d.Length < 12) return null;
        // Frase a frase: solo las que cuentan de dónde sale. Una frase que empieza contando su uso («Combínalo… con lo que sale de…»,
        // «En la Forja Mística, combina…») habla de otro objeto.
        var frases = System.Text.RegularExpressions.Regex.Split(d, @"(?<=[.!])\s+")
            .Where(f =>
            {
                var m = f.ToLowerInvariant();
                return PistasDeOrigen.Any(m.Contains) && !PistasDeUso.Any(u => m.StartsWith(u) || m.StartsWith("en la forja mística, " + u));
            }).ToList();
        if (frases.Count == 0) return null;
        var r = string.Join(" ", frases);
        return r.Length <= 220 ? r : r[..217].TrimEnd() + "…";
    }

    private void Decidir(NodoRuta n, HashSet<int> camino, int prof)
    {
        int id = n.Id;
        bool comerciable = n.Objeto is { Ligado: false };
        var recetas = _cat.RecetasDe.GetValueOrDefault(id) ?? new List<Receta>();
        // Las recetas de Forja de la wiki para materiales comerciables suelen ser promociones con azar: solo en modo Barato si salen a cuenta.
        // Tampoco sirven las que piden algo que ya se está fabricando más arriba (vial ↔ pegote de esencia de la Niebla…):
        // llevan a un ciclo sin salida.
        var utiles = recetas.Where(r => (!r.Forja || r.Revisada || !comerciable || _modo == ModoRuta.Barato)
                                        && !r.Ingredientes.Any(i => camino.Contains(i.Id))).ToList();
        int? bazar = comerciable ? PrecioBazar(id) : null;
        var venta = MejorVenta(_cat.Vendedores.GetValueOrDefault(id), camino);
        // Un vendedor semanal (de festival) solo da unos pocos por semana: si se sabe de dónde sale, mejor eso
        if (venta is { Oro: <= 0 } && Semanal(venta) && TieneNota(n)) venta = null;
        // Un vendedor que cobra con objetos, o en monedas que no te alcanzan, pierde ante una nota propia:
        // el mineral de dragonita sale a montones de jefes y McM (con tiques de torneo serían miles), y el rubí de sangre
        // se recolecta en su mapa (el vendedor semanal del festival pide 500 vales por cada uno).
        // Los que cobran en monedas que sí tienes (karma, emblemas…) se quedan.
        if (venta is { Oro: <= 0 } && _cat.Fuentes.ContainsKey(id)
            && (venta.Coste.Any(c => c.Moneda <= 0) || (_cuenta is not null && !Alcanza(venta, n.Faltan)))) venta = null;   // 2.6: <= (el coste en texto, sin id, también es un objeto)

        Receta? receta = utiles.Count == 0 ? null
            : utiles.OrderBy(r => CosteReceta(r) ?? long.MaxValue).ThenBy(r => r.Forja ? 1 : 0).First();
        long? cFab = receta is null ? null : CosteReceta(receta);
        // Si el coste exacto de fabricar no se sabe (hay partes ligadas a la cuenta), se compara con lo que sí se sabe.
        if (cFab is null && receta is not null && _modo == ModoRuta.Barato)
            cFab = receta.Ingredientes.Sum(i => CosteParcial(i.Id) * i.Cantidad) / Math.Max(1, receta.Cantidad);
        // Se compara lo que de verdad pagas por lo que te falta, no el precio por unidad: una receta que da 10 o una oferta
        // «10 por 1» obligan a pagar la tanda entera aunque necesites 1 (antes, con 1 que te faltaba, ganaba la receta de 10
        // por 1000 c frente al Bazar a 150 c)
        int f = Math.Max(1, n.Faltan);
        long? cBazar = bazar is int pbz ? (long)pbz * f : null;
        long? cVend = venta?.Oro > 0 ? (long)venta.Oro * Math.Max(1, venta.Cantidad) * venta.Compras(f) : null;
        if (cFab is long cf && receta is not null) cFab = cf * Math.Max(1, receta.Cantidad) * (long)Math.Ceiling(f / (double)Math.Max(1, receta.Cantidad));
        // 0.9.14: lo que ya tienes de los ingredientes no se paga (antes, con 500 de mineral de mitrilio, decía que compraras los lingotes
        // si eran 1 c más baratos que el mineral, y el mineral luego salía en «Qué vender»)
        if (cFab is long cf2 && receta is not null)
        {
            int vecesR = (int)Math.Ceiling(f / (double)Math.Max(1, receta.Cantidad));
            long ahorro = 0;
            foreach (var i in receta.Ingredientes)
                if (Math.Min(_reserva.GetValueOrDefault(i.Id), i.Cantidad * vecesR) is var tengo and > 0 && CosteUnidad(i.Id) is long cu) ahorro += cu * tengo;   // 0.9.16: como CosteReceta (antes, en ramas hondas, no descontaba y estropeaba la memoria de costes)
            cFab = Math.Max(0, cf2 - ahorro);
        }
        // 0.9.14: lo que solo se puede fabricar 1 vez al día: si te faltan varios y se vende, mejor comprarlo (antes «fabrica 30» de golpe)
        if (UnaVezAlDia.Contains(id) && f > 1 && cBazar is not null) cFab = null;
        // 0.9.15: ni algo cuya disciplina (o nivel) no tiene ningún personaje, si se puede comprar (antes salía un paso en rojo
        // «⚠ ningún personaje tiene esta disciplina» en vez de «Compra en el Bazar»)
        if (receta is { Forja: false } && (cBazar is not null || cVend is not null) && _cuenta is { Personajes.Count: > 0 }
            && !_cuenta.Personajes.Any(p => p.Disciplinas.Any(d => receta.Disciplinas.Contains(d.Nombre) && d.Nivel >= receta.Nivel))) cFab = null;
        bool recetaSegura = receta is not null && !(receta.Forja && comerciable && !receta.Revisada);

        string eleccion = _modo switch
        {
            // «Comprar»: el Bazar o un vendedor en oro, el más barato de los dos (antes, el Bazar aunque el vendedor cobrara menos)
            ModoRuta.Comprar => cBazar is long cb && cVend is long cv ? (cv < cb ? "vendedor" : "bazar")
                : cBazar is not null ? "bazar" : cVend is not null ? "vendedor" : receta is not null ? "receta" : venta is not null ? "vendedor" : comerciable ? "bazar" : "otro",
            ModoRuta.Fabricar => recetaSegura ? "receta" : venta is not null ? "vendedor" : comerciable ? "bazar" : receta is not null ? "receta" : "otro",
            _ => Barato(cFab, cBazar, cVend, receta, recetaSegura, venta, comerciable),
        };

        switch (eleccion)
        {
            case "receta": Fabricar(n, receta!, camino, prof); break;
            case "bazar":
                n.Fuente = Fuente.Bazar; n.Precio = bazar;
                n.Detalle = bazar is int pb ? TextoBazar(pb, n.Faltan) : "Cómpralo en el Bazar o recógelo";
                break;
            case "vendedor": Vendedor(n, venta!, camino, prof); break;
            default: Otros(n, camino, prof); break;
        }
    }

    /// <summary>
    /// 0.9.14: lo que el juego deja fabricar solo una vez al día por cuenta (comprobado con la API): cristal de cuarzo cargado,
    /// pegote de residuo de espíritu anciano, trozo de mitrilio, carrete de hilo de seda y carrete de cordel elonio grueso.
    /// </summary>
    public static readonly HashSet<int> UnaVezAlDia = new() { 43772, 46744, 46742, 46740, 46745 };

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

    /// <summary>
    /// Elige el vendedor: oro primero; si no, el que puedes pagar con tu cartera; si no, el más simple (los semanales al final).
    /// Nunca uno que cobra con algo que ya se está consiguiendo más arriba (don ↔ esquirlas que se compran con el don).
    /// </summary>
    private Venta? MejorVenta(List<Venta>? ventas, HashSet<int>? camino = null)
    {
        if (ventas is null || ventas.Count == 0) return null;
        if (camino is { Count: > 0 }) ventas = ventas.Where(v => !v.Coste.Any(c => c.Moneda < 0 && camino.Contains(-c.Moneda))).ToList();
        // 2.6: un «Cofre de elección» de la wiki no es un vendedor: es abrir el cofre diario de un metaevento (y elegir). Antes, las rutas
        // de 17 legendarias de 2.ª generación pedían cientos de cofres para sacar de ahí las monedas de mapa de Heart of Thorns
        ventas = ventas.Where(v => !EsCofreDeEleccion(v)).ToList();
        if (ventas.Count == 0) return null;
        var oro = ventas.Where(v => v.Oro > 0).OrderBy(v => v.Oro).FirstOrDefault();
        if (oro is not null) return oro;
        if (_cuenta is not null)
        {
            var cartera = _cartera;
            // De las que puedes pagar, la más simple y barata (25 reliquias mejor que 500 reliquias y plata)
            var pagable = ventas.Where(v => v.Coste.All(c => c.Moneda > 0 && cartera.GetValueOrDefault(c.Moneda) >= c.Valor))
                .OrderBy(v => v.Coste.Length).ThenBy(v => v.Coste.Sum(c => (long)c.Valor) / Math.Max(1, v.Cantidad)).FirstOrDefault();
            if (pagable is not null) return pagable;
        }
        // Si no: los semanales al final; luego los que cobran con un objeto del que no se sabe de dónde sale
        // (el Don de la ascensión por 4 engranajes conmemorativos, en vez de por 25 reliquias fractales);
        // y mejor las monedas de la cartera que los objetos.
        return ventas.OrderBy(v => Semanal(v) ? 1 : 0)
            .ThenBy(v => v.Coste.Any(c => c.Moneda < 0 && !SeSabeDeDondeSale(-c.Moneda)) ? 1 : 0)
            .ThenBy(v => v.Coste.Any(c => c.Moneda <= 0) ? 1 : 0)
            .ThenBy(v => v.Coste.Length).First();
    }

    /// <summary>
    /// Mirada rápida (sin abrir la ruta): ¿se compra en el Bazar, se fabrica, se vende por monedas, lo da un logro
    /// o hay una nota o descripción que lo diga?
    /// </summary>
    private bool SeSabeDeDondeSale(int id)
    {
        var o = _cat.Buscar(id);
        if (o is null) return false;
        if (!o.Ligado && PrecioBazar(id) is not null) return true;
        if (_cat.RecetasDe.ContainsKey(id) || _cat.LogrosQueDan.ContainsKey(id) || _cat.Fuentes.ContainsKey(id)) return true;
        if (_cat.Vendedores.TryGetValue(id, out var vs) && vs.Any(v => v.Coste.All(c => c.Moneda > 0))) return true;
        return ComoSeConsigue(o.Descripcion) is not null || PasoDeColeccion(id) is not null;
    }

    private static bool Semanal(Venta v) => v.Vendedor.Contains("Weekly", StringComparison.OrdinalIgnoreCase);

    /// <summary>2.6: las «ventas» de la wiki que son abrir un cofre de elección (una vez al día por metaevento).</summary>
    internal static bool EsCofreDeEleccion(Venta v) => v.Vendedor.Contains("Choice Chest", StringComparison.OrdinalIgnoreCase);

    private bool TieneNota(NodoRuta n) => _cat.Fuentes.ContainsKey(n.Id) || ComoSeConsigue(n.Objeto?.Descripcion) is not null;

    /// <summary>¿Te alcanza la cartera para comprar «cantidad» con esta oferta? (solo monedas; el oro se mira aparte)</summary>
    private bool Alcanza(Venta v, int cantidad)
    {
        if (_cuenta is null) return false;
        var cartera = _cartera;
        return v.Coste.All(c => c.Moneda == 1 || (c.Moneda > 0 && cartera.GetValueOrDefault(c.Moneda) >= (long)c.Valor * v.Compras(cantidad)));
    }

    private void Fabricar(NodoRuta n, Receta r, HashSet<int> camino, int prof)
    {
        int veces = (int)Math.Ceiling(n.Faltan / (double)Math.Max(1, r.Cantidad));
        if (veces * Math.Max(1, r.Cantidad) - n.Faltan is var sobraF and > 0) _sobras[n.Id] = _sobras.GetValueOrDefault(n.Id) + sobraF;
        n.Receta = r;
        n.Fuente = r.Forja ? Fuente.Forja : Fuente.Receta;
        string extra = (veces > 1 ? $" · {veces} veces" : "") + (r.Cantidad > 1 ? $" · da {r.Cantidad} por vez" : "")
            // 0.9.14: lo que se fabrica 1 vez al día lo dice; y las recetas de la Forja que no se han comprobado pueden dar otra cosa
            // 0.9.16: está ligado a la cuenta (comprobado con la API): no se puede comprar (antes decía «o cómpralo en el Bazar»)
            + (UnaVezAlDia.Contains(n.Id) && veces > 1 ? $" · ⚠ solo 1 al día por cuenta: {veces} días" : "")
            + (r.Forja && !r.Revisada ? " · la Forja puede dar otra cosa: quizá necesites más intentos" : "");
        if (r.Forja)
            n.Detalle = "Combínalo en la Forja Mística (Arco del León)" + extra;
        else
        {
            n.Detalle = $"{(r.Disciplinas.Length > 3 ? "Cualquier disciplina" : string.Join(" / ", r.Disciplinas.Select(Traducir)))} · nivel {r.Nivel}" + extra;
            if (_cuenta is { Personajes.Count: > 0 })
            {
                // 0.9.12: con nivel de sobra, mejor quien la tiene activa (una inactiva hay que reactivarla con el maestro artesano)
                var artesano = _cuenta.Personajes
                    .SelectMany(p => p.Disciplinas.Where(d => r.Disciplinas.Contains(d.Nombre)).Select(d => (p.Nombre, d.Nivel, d.Activa)))
                    .OrderByDescending(x => x.Nivel >= r.Nivel).ThenByDescending(x => x.Activa).ThenByDescending(x => x.Nivel).FirstOrDefault();
                if (artesano.Nombre is not null && artesano.Nivel >= r.Nivel)
                {
                    n.Artesano = artesano.Nombre;
                    if (!artesano.Activa) n.Detalle += " · la disciplina está inactiva: reactívala con su maestro artesano";
                }
                else
                {
                    n.SinDisciplina = true;
                    n.Detalle += artesano.Nombre is null ? " · ⚠ ningún personaje tiene esta disciplina"
                        : $" · ⚠ tu mejor nivel es {artesano.Nivel} ({Datos.Privacidad.Personaje(artesano.Nombre)})";   // 0.9.12: sin el nombre en directo
                }
            }
        }
        // Una receta que tu cuenta aún no conoce: primero hay que aprenderla (con su hoja o descubriéndola en la estación)
        if (r.Id > 0 && !r.Forja && _cuenta?.RecetasConocidas is { } conocidas && !conocidas.Contains(r.Id) && _recetasPorAprender.Add(r.Id))
        {
            if (_cat.HojaDeReceta.TryGetValue(r.Id, out var hoja) && _cat.Buscar(hoja) is not null)
            {
                // Una misma hoja puede enseñar varias recetas (la de la mochila ascendida enseña todas sus piezas): una vez basta
                if (!_hojasPedidas.Add(hoja)) { n.Detalle += $" · se aprende con «{_cat.Buscar(hoja)!.Nombre}»"; goto ingredientes; }
                var h = Nodo(hoja, 1, camino, prof + 1);
                h.AprendeReceta = true;
                // Las cajas de recetas de las precursoras vienen en los cofres de premio de sus colecciones
                if (h.Faltan > 0 && h.Fuente == Fuente.Desconocida && h.Nombre.StartsWith("Caja de recetas", StringComparison.OrdinalIgnoreCase))
                {
                    h.Fuente = Fuente.Nota;
                    h.Detalle = "Viene en el cofre de premio de una colección de esta precursora (pestaña Logros)";
                }
                // Si ya tienes la hoja, solo falta usarla; si no, es un paso más de la ruta (comprarla, fabricarla…)
                n.Detalle += h.Faltan <= 0 ? $" · antes usa «{h.Nombre}», que ya tienes (doble clic), para aprender la receta"
                                           : $" · antes aprende la receta con «{h.Nombre}»";
                n.Hijos.Add(h);
            }
            else if (_cat.RecetasPorDescubrir.Contains(r.Id))
                n.Detalle += " · receta por descubrir: pon sus ingredientes en la estación de artesanía";
        }
    ingredientes:
        foreach (var ing in r.Ingredientes)
            n.Hijos.Add(Nodo(ing.Id, ing.Cantidad * veces, camino, prof + 1));
    }

    /// <summary>Recetas que ya pidieron su hoja en esta ruta (se aprende una vez aunque se fabrique varias veces).</summary>
    private readonly HashSet<int> _recetasPorAprender = new();
    /// <summary>Hojas de receta ya pedidas en esta ruta.</summary>
    private readonly HashSet<int> _hojasPedidas = new();

    private void Vendedor(NodoRuta n, Venta v, HashSet<int> camino, int prof)
    {
        n.Fuente = Fuente.Vendedor;
        n.Venta = v;
        int compras = v.Compras(n.Faltan);
        foreach (var c in v.Coste.Where(c => c.Moneda > 1))
            _cartera[c.Moneda] = Math.Max(0, _cartera.GetValueOrDefault(c.Moneda) - (long)c.Valor * compras);
        if (compras * Math.Max(1, v.Cantidad) - n.Faltan is var sobraV and > 0) _sobras[n.Id] = _sobras.GetValueOrDefault(n.Id) + sobraV;
        n.Detalle = TextoVendedor(v, compras, id => _cat.Buscar(id)?.Nombre);
        // Si se paga con objetos, también hay que conseguirlos.
        foreach (var p in v.Coste.Where(p => p.Moneda < 0))
            n.Hijos.Add(Nodo(-p.Moneda, p.Valor * compras, camino, prof + 1));
    }

    private void Otros(NodoRuta n, HashSet<int> camino, int prof)
    {
        int id = n.Id;
        // 0.9.14: una colección que ya completaste no se puede repetir: se buscan otras formas (antes decía «Completa…» otra vez)
        // 2.6 (revisión): un logro que no se repite da su premio una sola vez: si hacen falta varios y hay nota, manda la nota
        // (antes, 250 minerales cristalinos salían de «Guerrero de ensueño», que da 3)
        if (_cat.LogrosQueDan.TryGetValue(id, out var logros)
            && logros.OrderByDescending(x => x.Pedidos.Length).First() is var lg && (lg.Repetible || _cuenta?.LogrosHechos.Contains(lg.Id) != true)
            && !(_cat.Fuentes.ContainsKey(id) && !lg.Repetible && n.Faltan > 1))
            Coleccion(n, lg, null, camino, prof);
        else if (_cat.Fuentes.TryGetValue(id, out var nota)) { n.Fuente = Fuente.Nota; n.Detalle = nota; }
        else if (Reciclado(n) is { } origen)
        {
            n.Fuente = Fuente.Reciclar;
            n.Detalle = $"Sale de reciclar {origen.Nombre}";
            // Si ese objeto ya se consigue para registrarlo en una colección, es el mismo: se registra y luego se recicla
            if (n.Faltan == 1 && SeRegistraSinGastar(origen.Id) && Reutilizar(origen.Id, prof + 1, "El mismo que registras en la colección: regístralo y luego recíclalo") is { } mismo)
                n.Hijos.Add(mismo);
            else
            {
                var h = Nodo(origen.Id, n.Faltan, camino, prof + 1);
                if (n.Faltan == 1 && SeRegistraSinGastar(origen.Id) && h.Faltan > 0) _reutilizables[origen.Id] = _reutilizables.GetValueOrDefault(origen.Id) + 1;
                n.Hijos.Add(h);
            }
        }
        else if (CofreQueLoContiene(n) is { } cofre && (cofre.logro.Repetible || _cuenta?.LogrosHechos.Contains(cofre.logro.Id) != true))   // 0.9.16: ni por su cofre
            Coleccion(n, cofre.logro, cofre.cofre, camino, prof);
        else if (PasoDeColeccion(id) is { } paso) { n.Fuente = Fuente.Nota; n.Detalle = $"{paso.texto} (colección «{paso.logro.Nombre}»)"; }
        else if (n.Objeto?.Nombre is { } nc && nc.Contains("Cofre de elección del héroe", StringComparison.OrdinalIgnoreCase))
        {
            // «Umbral Verdeante: Cofre de elección del héroe»: el cofre diario del metaevento de ese mapa
            n.Fuente = Fuente.Nota;
            n.Detalle = $"Completa el meta-evento de {nc.Split(':')[0].Trim()}: da este cofre una vez al día (mira la hora en la pestaña Eventos)";
        }
        else if (CajaQueLoTrae(id, camino) is { } caja)
        {
            // Viene en una caja (libro de recetas, cofre…): se abre la caja, y la caja tiene su propia fuente
            n.Fuente = Fuente.Abrir;
            n.Detalle = $"Viene en «{caja.Nombre}»";
            n.Hijos.Add(Nodo(caja.Id, n.Faltan, camino, prof + 1));
        }
        else if (!Nota(n)) { n.Fuente = Fuente.Desconocida; n.Detalle = "Consulta la wiki para ver de dónde sale"; }
    }

    /// <summary>
    /// La caja en la que viene el objeto (de la wiki): la primera de la que se sabe de dónde sale, y nunca una que se está
    /// consiguiendo más arriba (sería un ciclo).
    /// </summary>
    private Objeto? CajaQueLoTrae(int id, HashSet<int> camino)
    {
        if (!_cat.ContenidoEn.TryGetValue(id, out var cajas)) return null;
        var posibles = cajas.Where(c => !camino.Contains(c)).Select(_cat.Buscar).OfType<Objeto>().ToList();
        return posibles.FirstOrDefault(o => SeSabeDeDondeSale(o.Id)) ?? posibles.FirstOrDefault();
    }

    /// <summary>Unidades ya en la ruta que sirven a la vez para registrar en una colección y para reciclar.</summary>
    private readonly Dictionary<int, int> _reutilizables = new();

    /// <summary>Armas, armaduras, espaldas y abalorios: una colección los registra al conseguirlos, sin gastarlos.</summary>
    private bool SeRegistraSinGastar(int id) => _cat.Buscar(id)?.Tipo is "Weapon" or "Armor" or "Back" or "Trinket";

    /// <summary>Si ya hay una unidad en la ruta que sirve para esto, un nodo que la reutiliza (sin volver a fabricarla).</summary>
    private NodoRuta? Reutilizar(int id, int prof, string detalle)
    {
        if (_reutilizables.GetValueOrDefault(id) <= 0) return null;
        _reutilizables[id]--;
        return new NodoRuta { Id = id, Objeto = _cat.Buscar(id), Necesitas = 1, Tienes = 1, Fuente = Fuente.Tienes, Detalle = detalle, Profundidad = prof, Reutilizado = true };
    }

    private Dictionary<int, (Logro logro, string texto)>? _pasosColeccion;

    /// <summary>Si el objeto es un paso de alguna colección, lo que dice esa colección para conseguirlo («Lo deja el Manto Blanco…»).</summary>
    private (Logro logro, string texto)? PasoDeColeccion(int id)
    {
        _pasosColeccion ??= PasosDeColeccion(_cat);
        return _pasosColeccion.TryGetValue(id, out var p) ? p : null;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Catalogo, Dictionary<int, (Logro, string)>> _pasosPorCatalogo = new();

    private static Dictionary<int, (Logro, string)> PasosDeColeccion(Catalogo cat) => _pasosPorCatalogo.GetValue(cat, c =>
    {
        var r = new Dictionary<int, (Logro, string)>();
        foreach (var l in c.Logros)
            foreach (var p in l.Pedidos)
                if (p.Id > 0 && p.Texto.Length > 0) r.TryAdd(p.Id, (l, p.Texto));
        return r;
    });

    private void Coleccion(NodoRuta n, Logro l, Objeto? cofre, HashSet<int> camino, int prof)
    {
        n.Fuente = Fuente.Coleccion;
        n.Logro = l;
        var av = _cuenta?.AvanceLogros.GetValueOrDefault(l.Id);
        n.Detalle = l.Nombre + (av is { total: > 0 } a ? $" · {a.hechos}/{a.total}" : l.Pasos > 0 ? $" · {AlfaWars.Interfaz.Textos.N(l.Pasos, "paso", "pasos")}" : "")
            + (cofre is null ? "" : $" · premio: {cofre.Nombre}");
        if (_cuenta?.LogrosHechos.Contains(l.Id) == true) return;
        var hechos = _cuenta?.PasosHechos.GetValueOrDefault(l.Id);
        // 0.9.14: si pide N de M, se eligen los pasos con una prueba y se vuelve a empezar solo con esos. Antes los que se quitaban
        // se quedaban con lo tuyo (materiales, monedas, hojas de receta) y a otros objetivos les decía que lo compraran
        bool parcial = l.Pasos > 0 && l.Pasos < l.Pedidos.Length;
        var foto = parcial ? Foto() : default;
        var hijos = new List<NodoRuta>();
        for (int i = 0; i < l.Pedidos.Length; i++) hijos.Add(Paso(i));
        if (!parcial) { n.Hijos.AddRange(hijos); return; }
        var pendientes = Enumerable.Range(0, hijos.Count).Where(i => hechos?.Contains(i) != true).ToList();
        int faltan = Math.Max(0, l.Pasos - (hechos?.Count ?? 0));
        // 0.9.16: lo que ya tienes y solo falta registrar va primero (desde la 0.9.15 se iba al final y se pedía comprar otros)
        var quedan = pendientes.OrderBy(i => hijos[i].Faltan <= 0 || hijos[i].PorRegistrar ? 0 : 1)
            .ThenBy(i => hijos[i].Fuente is Fuente.Nota or Fuente.Desconocida && !hijos[i].PorRegistrar ? 1 : 0)
            .ThenBy(i => OroRestante(hijos[i])).Take(faltan).ToHashSet();
        Volver(foto);
        for (int i = 0; i < l.Pedidos.Length; i++)
            if (hechos?.Contains(i) == true || quedan.Contains(i)) n.Hijos.Add(Paso(i));
        return;

        NodoRuta Paso(int i)
        {
            var p = l.Pedidos[i];
            NodoRuta h;
            if (hechos?.Contains(i) == true)
                h = new NodoRuta { Id = p.Id, Objeto = _cat.Buscar(p.Id), NombreAlt = p.Texto, Necesitas = 1, Tienes = 1, Fuente = Fuente.Tienes, Detalle = "Hecho en la colección", Profundidad = prof + 1, Registrado = true };
            else if ((p.Id == 0 || _cat.Buscar(p.Id) is null) && ObjetoDelPaso(l.Id, i) is { } paso)
            {
                // El paso pide desbloquear un aspecto o una mini: se consigue el objeto que lo da (el más barato del Bazar, o uno ligado)
                h = Nodo(paso.objeto, 1, camino, prof + 1);
                string que = paso.tipo == 's' ? "el aspecto" : "la mini";
                if (h.Faltan <= 0)
                    // Lo tienes, pero el paso no está hecho: falta equiparlo (o usarlo) — queda pendiente, no «hecho»
                    h = new NodoRuta { Id = h.Id, Objeto = h.Objeto, Necesitas = 1, Tienes = 0, Fuente = Fuente.Nota, Profundidad = prof + 1, PorRegistrar = true,   // 0.9.17
                        Detalle = $"Ya tienes este objeto: {(paso.tipo == 's' ? "equípalo un momento" : "úsalo")} para desbloquear {que} (paso {i + 1} de «{l.Nombre}»)" };
                else h.Detalle = $"Desbloquea {que} con este objeto (paso {i + 1} de «{l.Nombre}») · {h.Detalle}";
            }
            else if (p.Id == 0 || _cat.Buscar(p.Id) is null)
            {
                // Paso sin objeto en la API: la propia colección dice qué hacer (o, si pide un aspecto o una mini, cuál)
                string texto = p.Texto.Length > 0 ? p.Texto
                    : Api.Desbloqueos.PasoDeColeccion(l.Id, i) is { } pd && Api.Desbloqueos.Nombre(pd.tipo, pd.id) is { Length: > 0 } nd
                        ? $"Desbloquea {(pd.tipo == 's' ? "el aspecto" : "la mini")} «{nd}»" : "";
                h = new NodoRuta { Id = 0, NombreAlt = texto.Length > 0 ? texto : $"Paso {i + 1} de «{l.Nombre}»", Necesitas = 1, Fuente = Fuente.Nota, Detalle = texto.Length > 0 ? $"Paso {i + 1} de «{l.Nombre}»" : $"Mira este paso en la colección «{l.Nombre}» (pestaña Logros)", Profundidad = prof + 1 };
                if (_manuales.Contains(h.Clave)) { h.Tienes = 1; h.Manual = true; h.Fuente = Fuente.Tienes; h.Detalle = "Marcado a mano como hecho"; }
            }
            else if (SeRegistraSinGastar(p.Id) && Reutilizar(p.Id, prof + 1, $"Se registra en «{l.Nombre}» al conseguirlo: vale el mismo que reciclas") is { } mismo)
                h = mismo;
            else
            {
                h = Nodo(p.Id, 1, camino, prof + 1);
                // Un arma o armadura de colección se registra al conseguirla sin gastarse: luego puede reciclarse (experimentos de precursoras)
                if (SeRegistraSinGastar(p.Id) && h.Faltan > 0) _reutilizables[p.Id] = _reutilizables.GetValueOrDefault(p.Id) + 1;
                // La colección dice cómo conseguirlo: eso es una fuente, no un «sin fuente»
                if (p.Texto.Length > 0 && h.Faltan > 0 && h.Fuente == Fuente.Desconocida) { h.Fuente = Fuente.Nota; h.Detalle = p.Texto; }
                else if (p.Texto.Length > 0 && h.Faltan > 0 && h.Detalle.StartsWith(p.Texto, StringComparison.Ordinal)) h.Detalle = p.Texto;   // ya venía de esta colección
                else if (p.Texto.Length > 0 && h.Faltan > 0) h.Detalle = p.Texto + (h.Detalle.Length > 0 ? " · " + h.Detalle : "");
                // 0.9.15: tenerlo no basta: el paso sigue sin hacer hasta que lo usas o lo equipas (antes salía «Ya lo tienes» y la ruta
                // no decía qué faltaba). Se queda apartado (dentro) y el paso es registrarlo
                if (h.Faltan <= 0 && !h.Reutilizado && !h.Manual)   // 0.9.16: lo marcado a mano sigue hecho
                {
                    var registrar = new NodoRuta { Id = 0, NombreAlt = $"Registra «{h.Nombre}» en «{l.Nombre}»", IconoAlt = h.Icono, Necesitas = 1, Fuente = Fuente.Nota, Profundidad = prof + 1, PorRegistrar = true,
                        Detalle = $"Ya lo tienes: úsalo o equípalo un momento para que cuente (paso {i + 1} de «{l.Nombre}»)" };
                    if (_manuales.Contains(registrar.Clave)) { registrar.Tienes = 1; registrar.Manual = true; registrar.Fuente = Fuente.Tienes; registrar.Detalle = "Marcado a mano como hecho"; }
                    registrar.Hijos.Add(h);
                    h = registrar;
                }
            }
            return h;
        }
    }

    /// <summary>0.9.14: lo que va gastando la ruta (para probar y deshacer, ver <see cref="Coleccion"/>).</summary>
    private (Dictionary<int, int>, Dictionary<int, long>, Dictionary<int, int>, Dictionary<int, int>, HashSet<int>, HashSet<int>) Foto() =>
        (new(_reserva), new(_cartera), new(_sobras), new(_reutilizables), _hojasPedidas.ToHashSet(), _recetasPorAprender.ToHashSet());

    private void Volver((Dictionary<int, int> reserva, Dictionary<int, long> cartera, Dictionary<int, int> sobras, Dictionary<int, int> reutilizables, HashSet<int> hojas, HashSet<int> recetas) f)
    {
        // En su sitio: la reserva, la cartera y las hojas se comparten con los demás objetivos
        static void Igual<K, V>(Dictionary<K, V> d, Dictionary<K, V> de) where K : notnull { d.Clear(); foreach (var (k, v) in de) d[k] = v; }
        Igual(_reserva, f.reserva); Igual(_cartera, f.cartera); Igual(_sobras, f.sobras); Igual(_reutilizables, f.reutilizables);
        _hojasPedidas.Clear(); _hojasPedidas.UnionWith(f.hojas);
        _recetasPorAprender.Clear(); _recetasPorAprender.UnionWith(f.recetas);
    }

    /// <summary>El objeto que da el aspecto o la mini que pide un paso de colección (null si el paso no es de eso o no se sabe).</summary>
    private (char tipo, int objeto)? ObjetoDelPaso(int logro, int indice)
    {
        if (Api.Desbloqueos.PasoDeColeccion(logro, indice) is not { } p) return null;
        var (comerciables, ligados) = Api.Desbloqueos.ObjetosQueDan(p.tipo, p.id);
        // Si ya tienes alguno, ese; si no, el más barato del Bazar; si no se vende, uno ligado (con su propia fuente)
        var tuyo = comerciables.Concat(ligados).FirstOrDefault(o => _reserva.GetValueOrDefault(o) > 0);
        if (tuyo > 0) return (p.tipo, tuyo);
        var barato = comerciables.Where(o => _cat.Buscar(o) is not null).Select(o => (o, precio: PrecioBazar(o))).Where(x => x.precio is not null).OrderBy(x => x.precio).FirstOrDefault();
        if (barato.o > 0) return (p.tipo, barato.o);
        var otro = comerciables.Concat(ligados).FirstOrDefault(o => _cat.Buscar(o) is not null);
        return otro > 0 ? (p.tipo, otro) : null;
    }

    private static readonly System.Text.RegularExpressions.Regex PatronReciclado =
        new(@"^(?:Reciclado|Se recicla) (?:a partir )?(?:de la|del|de los|de las|de el|de) (.+?)\.", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>
    /// "Reciclado de la X. …" / "Se recicla del X. …" → el objeto X.
    /// «experimento de Anochecer» y «experimento Zas» son los objetos «Experimento "Anochecer"» y «Experimento "Zas"».
    /// </summary>
    private Objeto? Reciclado(NodoRuta n)
    {
        var m = PatronReciclado.Match(n.Objeto?.Descripcion ?? "");
        if (!m.Success) return null;
        var x = m.Groups[1].Value.Trim().ToLowerInvariant();
        var candidatos = new List<string> { x };
        var exp = System.Text.RegularExpressions.Regex.Match(x, "^experimento (?:de )?(.+)$");
        if (exp.Success) candidatos.Add($"experimento \"{exp.Groups[1].Value}\"");
        foreach (var c in candidatos)
            if (_cat.PorNombre.TryGetValue(c, out var o) && o.Id != n.Id) return o;
        return null;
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
            // El cliente del Bazar: con caché, plan B si la API falla y los precios guardados en el PC
            var precios = await Comercio.Bazar.Precios(faltan);
            foreach (var x in todos) x.Precio ??= precios.TryGetValue(x.Id, out var p) && p.Venta > 0 ? p.Venta : null;
        }
        return ListaCompra(raiz).Sum(x => (long)(x.precio ?? 0) * x.faltan);
    }

    /// <summary>1.2: pasos que no se compran con oro y piden jugar algo concreto, con lo que hay que hacer.</summary>
    public static readonly Dictionary<int, string> Jugando = new()
    {
        [19677] = "completa el mapa del mundo (2 por cada personaje que llega al 100 %)",
        [19678] = "pistas de recompensas de McM",
    };

    /// <summary>
    /// 1.2: lo que pone plazo a una ruta. «Dias»: lo mínimo por lo que solo se fabrica 1 vez al día por cuenta (cada objeto
    /// cuenta aparte: se pueden hacer el mismo día). «Bloqueos»: lo que falta, está ligado a la cuenta y no se compra ni se fabrica
    /// (hay que jugarlo: mapas, colecciones, McM…).
    /// </summary>
    public static (int dias, string? porQue, List<(string nombre, string como)> bloqueos) Plazos(NodoRuta raiz)
    {
        var diarios = Recorrer(raiz).Where(n => n.Faltan > 0 && n.Receta is { Forja: false } && UnaVezAlDia.Contains(n.Id))
            .GroupBy(n => n.Id).Select(g => (nombre: g.First().Nombre, veces: g.Sum(n => (int)Math.Ceiling(n.Faltan / (double)Math.Max(1, n.Receta!.Cantidad)))))
            .OrderByDescending(x => x.veces).ToList();
        var bloqueos = new Dictionary<int, (NodoRuta nodo, int faltan, string como)>();   // el mismo en varias ramas: se suman
        var pila = new Stack<NodoRuta>(raiz.Hijos);
        while (pila.Count > 0)
        {
            var n = pila.Pop();
            if (n.Faltan <= 0 || n.Registrado || n.PorRegistrar) continue;
            string? como = Jugando.GetValueOrDefault(n.Id);
            if (como is null && n.Objeto is { Ligado: true } && n.Fuente is Fuente.Nota or Fuente.Desconocida or Fuente.Coleccion)
                como = n.Fuente == Fuente.Coleccion ? "una colección (logro) del juego" : n.Fuente == Fuente.Nota ? "jugando: mira «Cómo se consigue» en la ruta" : "no se sabe de dónde sale";
            if (como is not null) { bloqueos[n.Id] = (n, (bloqueos.TryGetValue(n.Id, out var ya) ? ya.faltan : 0) + n.Faltan, como); continue; }   // lo de debajo ya va incluido
            foreach (var h in n.Hijos) pila.Push(h);
        }
        return (diarios.Count == 0 ? 0 : diarios[0].veces, diarios.Count == 0 ? null : diarios[0].nombre,
            bloqueos.Values.Select(b => ($"{(b.faltan > 1 ? $"{b.faltan} × " : "")}{b.nodo.Nombre}", b.como)).ToList());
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

    /// <summary>
    /// ¿Se termina solo con oro? Todo lo que falta se compra en el Bazar (con precio: alguien lo vende), a un vendedor por oro,
    /// sale de abrir una caja que también se compra, o se fabrica o forja con eso. Sin monedas, sin pasos de colección
    /// por hacer en el juego, sin nada «sin fuente».
    /// </summary>
    public static bool SoloConOro(NodoRuta raiz) =>
        Recorrer(raiz).Where(n => n != raiz && n.Faltan > 0).All(n => n.Fuente switch
        {
            Fuente.Bazar => n.Precio is > 0,
            Fuente.Vendedor => n.Venta?.Oro > 0,
            Fuente.Receta or Fuente.Forja => !n.SinDisciplina,
            Fuente.Abrir => n.Hijos.Count > 0,
            Fuente.Tienes => true,
            _ when n.PorRegistrar => true,   // 0.9.16: ya lo tienes
            _ => false,
        });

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
                total[p.Moneda] = total.GetValueOrDefault(p.Moneda) + (long)p.Valor * n.Venta.Compras(n.Faltan);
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

    /// <summary>«Vendedor: X · 300 karma + 2 o» para <paramref name="compras"/> compras.</summary>
    internal static string TextoVendedor(Venta v, int compras, Func<int, string?> nombre)
    {
        var monedas = ClienteGw2.MonedasCache;
        string Pago(Precio p) => p.Moneda switch
        {
            1 => Moneda((long)p.Valor * compras),
            > 0 => $"{(long)p.Valor * compras:N0} {monedas?.GetValueOrDefault(p.Moneda)?.Nombre ?? "moneda " + p.Moneda}",
            < 0 => $"{(long)p.Valor * compras:N0} × {nombre(-p.Moneda) ?? "objeto"}",
            _ => $"{(long)p.Valor * compras:N0} {p.MonedaTexto}",
        };
        return $"Vendedor: {(v.Vendedor.Length > 0 ? v.Vendedor : "ver la wiki")} · {string.Join(" + ", v.Coste.Select(Pago))}"
            + (v.Cantidad > 1 ? $" · da {v.Cantidad} por compra" : "");
    }

    private static PasoRuta Paso(NodoRuta n, int faltan)
    {
        string cant = faltan > 1 ? $" ×{faltan:N0}" : "";
        string nota = n.Detalle;
        // Un paso que junta varias ramas: el pago y las veces, del total (antes salían los de la primera rama: «×20» pero «100 karma»)
        if (faltan != n.Faltan)
        {
            if (n.Fuente == Fuente.Vendedor && n.Venta is { } v)
                nota = TextoVendedor(v, v.Compras(faltan), id => Estado.Catalogo?.Buscar(id)?.Nombre);
            else if (n.Receta is { } r && n.Fuente is Fuente.Receta or Fuente.Forja)
            {
                int veces = (int)Math.Ceiling(faltan / (double)Math.Max(1, r.Cantidad));
                nota = System.Text.RegularExpressions.Regex.Replace(nota, @" · \d+ veces", "");
                if (veces > 1) { int i = nota.IndexOf(" · da ", StringComparison.Ordinal); nota = i >= 0 ? nota.Insert(i, $" · {veces} veces") : nota + $" · {veces} veces"; }
            }
        }
        if (n.Fuente == Fuente.Bazar && n.Precio is int p) nota = TextoBazar(p, faltan);
        if (n.Artesano is not null) nota += $" · lo fabrica {Datos.Privacidad.Personaje(n.Artesano)}";   // 0.9.12: antes salía el nombre en directo
        var texto = n.Fuente switch
        {
            Fuente.Receta => $"Fabrica {n.Nombre}{cant}",
            Fuente.Forja => $"Forja {n.Nombre}{cant}",
            Fuente.Coleccion => $"Completa «{n.Logro!.Nombre}»",
            Fuente.Reciclar => $"Recicla para sacar {n.Nombre}{cant}",
            Fuente.Abrir => $"Abre la caja para sacar {n.Nombre}{cant}",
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

    /// <summary>«Bazar: 37 o 5 p (6 p 61 c c/u)»: el total y, si son varios, lo que cuesta cada uno (lo que ves en el Bazar).</summary>
    public static string TextoBazar(int precio, int cantidad) =>
        cantidad > 1 ? $"Bazar: {Moneda((long)precio * cantidad)} ({Moneda(precio)} c/u)" : $"Bazar: {Moneda(precio)}";

    public static string Moneda(long cobre)
    {
        if (cobre < 0) return "−" + Moneda(-cobre);   // 0.9.11: antes −5.800 c salía «0 c» y −12.345, «-45 c»
        long o = cobre / 10000, p = cobre / 100 % 100, c = cobre % 100;
        // Sin la unidad de abajo cuando es 0 («10 p», «5 o»), como en el juego; antes salía «10 p 0 c»
        return o > 0 ? (p > 0 ? $"{o:N0} o {p} p" : $"{o:N0} o") : p > 0 ? (c > 0 ? $"{p} p {c} c" : $"{p} p") : $"{c} c";
    }

    private static string Traducir(string d) => d switch
    {
        "Armorsmith" => "Forjador de armaduras", "Artificer" => "Artificiero", "Chef" => "Cocinero",
        "Huntsman" => "Cazador", "Jeweler" => "Joyero", "Leatherworker" => "Peletero",
        "Tailor" => "Sastre", "Weaponsmith" => "Armero", "Scribe" => "Escriba", _ => d,
    };
}
