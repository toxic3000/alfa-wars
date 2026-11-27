using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Objetivos;

public enum Fuente { Tienes, Receta, Forja, Coleccion, Reciclar, Nota, Bazar, Desconocida }

/// <summary>Un nodo del árbol "qué necesito para conseguir este objeto".</summary>
public sealed class NodoRuta
{
    public int Id { get; init; }
    public Objeto? Objeto { get; init; }
    public string? NombreAlt { get; init; }
    public string Nombre => Objeto?.Nombre ?? NombreAlt ?? $"Objeto {Id}";
    public string Icono => Objeto?.Icono ?? "";
    public int Necesitas { get; init; }
    public int Tienes { get; set; }
    public int Faltan => Necesitas - Tienes;
    public Fuente Fuente { get; set; }
    public string Detalle { get; set; } = "";
    public Logro? Logro { get; set; }
    public int? Precio { get; set; }
    public List<NodoRuta> Hijos { get; } = new();
    public bool Hecho => Faltan <= 0;
    /// <summary>Marcado a mano como hecho por el jugador.</summary>
    public bool Manual { get; set; }
    /// <summary>Ninguno de tus personajes tiene la disciplina o el nivel para fabricarlo.</summary>
    public bool SinDisciplina { get; set; }
    /// <summary>Clave estable para marcarlo a mano: id del objeto o texto del paso.</summary>
    public string Clave => Id != 0 ? Id.ToString() : "t:" + (NombreAlt ?? "");

    public string Etiqueta => Fuente switch
    {
        Fuente.Tienes => "Ya lo tienes",
        Fuente.Receta => "Fabricar",
        Fuente.Forja => "Forja Mística",
        Fuente.Coleccion => "Colección",
        Fuente.Reciclar => "Reciclar",
        Fuente.Nota => "Cómo se consigue",
        Fuente.Bazar => "Bazar",
        _ => "Sin fuente conocida",
    };
}

/// <summary>Paso lineal de una ruta, en el orden en que conviene hacerlo.</summary>
public sealed record PasoRuta(NodoRuta Nodo, string Texto, string Nota);

/// <summary>Genera automáticamente la ruta para conseguir cualquier objeto del catálogo.</summary>
public sealed class GeneradorRuta
{
    private const int ProfundidadMax = 9;
    private readonly Catalogo _cat;
    private readonly DatosCuenta? _cuenta;
    private readonly Dictionary<int, int> _reserva;
    private readonly HashSet<string> _manuales;

    /// <param name="manuales">Claves de nodos que el jugador marcó como hechos (ver <see cref="NodoRuta.Clave"/>).</param>
    public GeneradorRuta(Catalogo cat, DatosCuenta? cuenta, IEnumerable<string>? manuales = null)
    {
        _cat = cat;
        _cuenta = cuenta;
        _manuales = manuales?.ToHashSet() ?? new();
        // Copia del inventario: cada material que "usa" un nodo deja de estar libre para otro.
        _reserva = cuenta is null ? new() : new(cuenta.Objetos);
    }

    public NodoRuta Generar(int id, int cantidad = 1) => Nodo(id, cantidad, new HashSet<int>(), 0);

    private NodoRuta Nodo(int id, int cantidad, HashSet<int> camino, int prof)
    {
        int libres = _reserva.GetValueOrDefault(id);
        int usa = Math.Min(libres, cantidad);
        _reserva[id] = libres - usa;
        var n = new NodoRuta { Id = id, Objeto = _cat.Buscar(id), Necesitas = cantidad, Tienes = usa };
        if (n.Faltan > 0 && _manuales.Contains(n.Clave)) { n.Tienes = n.Necesitas; n.Manual = true; n.Detalle = "Marcado a mano como hecho"; }
        if (n.Faltan <= 0) { n.Fuente = Fuente.Tienes; return n; }

        if (prof >= ProfundidadMax || !camino.Add(id)) { n.Fuente = Fuente.Desconocida; return n; }
        try
        {
            if (_cat.RecetasDe.TryGetValue(id, out var recetas))
            {
                var r = recetas.FirstOrDefault(x => x.Forja) ?? recetas[0];
                int veces = (int)Math.Ceiling(n.Faltan / (double)r.Cantidad);
                n.Fuente = r.Forja ? Fuente.Forja : Fuente.Receta;
                n.Detalle = r.Forja ? "Combínalo en la Forja Mística (León de Arco)"
                    : $"{(r.Disciplinas.Length > 3 ? "Cualquier disciplina" : string.Join(" / ", r.Disciplinas.Select(Traducir)))} · nivel {r.Nivel}" + (veces > 1 ? $" · {veces} veces" : "");
                if (!r.Forja && _cuenta is { Personajes.Count: > 0 } && r.Disciplinas.Max(d => _cuenta.MejorNivel(d)) < r.Nivel)
                {
                    n.SinDisciplina = true;
                    n.Detalle += " · ⚠ ningún personaje tiene este nivel";
                }
                foreach (var ing in r.Ingredientes)
                    n.Hijos.Add(Nodo(ing.Id, ing.Cantidad * veces, camino, prof + 1));
            }
            else if (n.Objeto is { Ligado: false } && !_cat.Fuentes.ContainsKey(id))
            {
                // Lo que se vende en el bazar se compra, aunque algún logro también lo regale.
                n.Fuente = Fuente.Bazar; n.Detalle = "Cómpralo en el Bazar o recógelo";
            }
            else if (_cat.LogrosQueDan.TryGetValue(id, out var logros))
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
        finally { camino.Remove(id); }
        return n;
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
            bool hecho = hechos?.Contains(i) == true;
            NodoRuta h;
            if (hecho)
                h = new NodoRuta { Id = p.Id, Objeto = _cat.Buscar(p.Id), NombreAlt = p.Texto, Necesitas = 1, Tienes = 1, Fuente = Fuente.Tienes, Detalle = "Hecho en la colección" };
            else if (p.Id == 0 || _cat.Buscar(p.Id) is null)
            {
                // Paso sin objeto en la API: la propia colección dice qué hacer.
                h = new NodoRuta { Id = 0, NombreAlt = p.Texto.Length > 0 ? p.Texto : $"Paso {i + 1} de «{l.Nombre}»", Necesitas = 1, Fuente = Fuente.Nota, Detalle = $"Paso {i + 1} de «{l.Nombre}»" };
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

    /// <summary>Pone precios del bazar a lo que falta y devuelve el coste total en cobre de lo que se compra.</summary>
    public static async Task<long> PonerPrecios(NodoRuta raiz)
    {
        var todos = Recorrer(raiz).Where(x => x.Faltan > 0).ToList();
        var precios = await Catalogo.Precios(todos.Select(x => x.Id));
        foreach (var x in todos) x.Precio = precios.TryGetValue(x.Id, out var p) ? p : null;
        return ListaCompra(raiz).Sum(x => (long)(x.precio ?? 0) * x.faltan);
    }

    public static IEnumerable<NodoRuta> Recorrer(NodoRuta n) => new[] { n }.Concat(n.Hijos.SelectMany(Recorrer));

    /// <summary>Materiales base que faltan (hojas del árbol), sumados.</summary>
    public static List<(NodoRuta nodo, int faltan, int? precio)> ListaCompra(NodoRuta raiz) =>
        Recorrer(raiz).Where(x => x.Hijos.Count == 0 && x.Faltan > 0 && x.Fuente is Fuente.Bazar)
            .GroupBy(x => x.Id)
            .Select(g => (g.First(), g.Sum(x => x.Faltan), g.First().Precio))
            .OrderByDescending(x => (long)(x.Item3 ?? 0) * x.Item2).ToList();

    /// <summary>Ruta en orden: primero juntar lo básico, luego colecciones, luego fabricar de abajo arriba.</summary>
    public static List<PasoRuta> Pasos(NodoRuta raiz)
    {
        var pasos = new List<PasoRuta>();
        var vistos = new HashSet<int>();
        void Visitar(NodoRuta n)
        {
            foreach (var h in n.Hijos) Visitar(h);
            if (n.Faltan <= 0 || (n.Id != 0 && n.Objeto is not null && !vistos.Add(n.Id))) return;
            string cant = n.Faltan > 1 ? $" ×{n.Faltan}" : "";
            pasos.Add(n.Fuente switch
            {
                Fuente.Receta => new PasoRuta(n, $"Fabrica {n.Nombre}{cant}", n.Detalle),
                Fuente.Forja => new PasoRuta(n, $"Forja {n.Nombre}{cant}", n.Detalle),
                Fuente.Coleccion => new PasoRuta(n, $"Completa «{n.Logro!.Nombre}»", n.Detalle),
                Fuente.Reciclar => new PasoRuta(n, $"Recicla para sacar {n.Nombre}{cant}", n.Detalle),
                Fuente.Bazar => new PasoRuta(n, $"Consigue {n.Nombre}{cant}", n.Precio is int p ? $"Bazar: {Moneda(p * (long)n.Faltan)}" : "Bazar o recolección"),
                Fuente.Nota when n.Objeto is null => new PasoRuta(n, n.Nombre, n.Detalle),
                Fuente.Nota => new PasoRuta(n, $"Consigue {n.Nombre}{cant}", n.Detalle),
                _ => new PasoRuta(n, $"Consigue {n.Nombre}{cant}", n.Detalle),
            });
        }
        Visitar(raiz);
        return pasos;
    }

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
