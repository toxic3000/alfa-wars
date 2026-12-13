namespace AlfaWars.Datos;

/// <summary>Cuántas veces se midió algo y la media, en minutos.</summary>
public sealed class Medida
{
    public int Veces { get; set; }
    public double Media { get; set; }
}

/// <summary>3.8: lo que tardas tú de verdad. Con 3 medidas, tu media sustituye a lo estimado. Solo se guarda en tu PC.</summary>
public static class Tiempos
{
    public const int Minimo = 3;
    private const int Memoria = 10;   // pasadas 10 medidas, lo reciente pesa más

    /// <summary>Apunta una medida. Lo que no es creíble (una pausa larga, un salto) no cuenta.</summary>
    public static bool Anotar(IDictionary<string, Medida> t, string clave, double minutos, double maximo)
    {
        if (!(minutos > 0.05) || minutos > maximo) return false;
        if (!t.TryGetValue(clave, out var m)) t[clave] = m = new();
        m.Veces++;
        m.Media += (minutos - m.Media) / Math.Min(m.Veces, Memoria);
        return true;
    }

    /// <summary>Los minutos que tardas (con 3 medidas o más) o los estimados.</summary>
    public static (double min, bool medido) De(IReadOnlyDictionary<string, Medida>? t, string clave, double estimado) =>
        t is not null && t.TryGetValue(clave, out var m) && m.Veces >= Minimo ? (m.Media, true) : (estimado, false);
}

/// <summary>3.8: mide mientras juegas: de un punto al siguiente, lo que tarda un viaje y una misión.</summary>
public sealed class Cronometro
{
    private readonly IDictionary<string, Medida> _t;
    public Cronometro(IDictionary<string, Medida> t) => _t = t;

    private (string ruta, DateTime cuando)? _ultimo;
    private (int mapa, DateTime cuando)? _viaje;
    private (int mision, DateTime cuando)? _mision;

    /// <summary>Punto hecho en una ruta: el tiempo desde el anterior de la misma ruta (el primero incluye el viaje y no cuenta).</summary>
    public bool Punto(string ruta, string clave, DateTime ahora)
    {
        bool si = _ultimo is { } u && u.ruta == ruta && Tiempos.Anotar(_t, clave, (ahora - u.cuando).TotalMinutes, 8);
        _ultimo = (ruta, ahora);
        return si;
    }

    /// <summary>Empieza el primer punto de una ruta estando ya en su mapa: desde aquí sí se puede medir.</summary>
    public void EnRuta(string ruta, DateTime ahora) { if (_ultimo?.ruta != ruta) _ultimo = (ruta, ahora); }
    public void Pausa() => _ultimo = null;

    /// <summary>Vas a otro mapa; <see cref="Llega"/> cierra la medida al entrar en él.</summary>
    public void Viaja(int mapa, DateTime ahora) { if (_viaje?.mapa != mapa) _viaje = (mapa, ahora); }
    public bool Llega(int mapa, DateTime ahora)
    {
        if (_viaje is not { } v || v.mapa != mapa) return false;
        _viaje = null;
        return Tiempos.Anotar(_t, "viaje", (ahora - v.cuando).TotalMinutes, 10);
    }
    public void SinViaje() => _viaje = null;

    public void EmpiezaMision(int id, DateTime ahora) { if (_mision?.mision != id) { _mision = (id, ahora); _salida = null; } }

    // 3.9: la API se entera de que acabaste una misión varios minutos tarde; el final de verdad es cuando sales de ella (cambias de mapa)
    private uint _mapa;
    private DateTime? _salida;
    /// <summary>En cada lectura del juego: el mapa en el que estás.</summary>
    public void Mapa(uint mapa, DateTime ahora)
    {
        if (mapa == _mapa) return;
        if (_mapa != 0 && _mision is { } m && ahora > m.cuando) _salida = ahora;
        _mapa = mapa;
    }

    public bool MisionHecha(IReadOnlySet<int> hechas, DateTime ahora)
    {
        if (_mision is not { } m || !hechas.Contains(m.mision)) return false;
        _mision = null;
        var fin = _salida is { } s && s > m.cuando && s <= ahora ? s : ahora;
        _salida = null;
        return Tiempos.Anotar(_t, "mision", (fin - m.cuando).TotalMinutes, 120);
    }
}
