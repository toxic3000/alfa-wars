using AlfaWars.Datos;
using AlfaWars.Juego;

namespace AlfaWars.Exploracion;

/// <summary>
/// 3.9: cuánto tardas en llegar a un sitio. Antes, en el mismo mapa eran siempre 1 minuto y a otro mapa 3 (o tu media), estuviera el
/// sitio a 50 m del punto de ruta o a 1,5 km; y «mientras esperas» suponía que ibas a pie. Ahora cuenta los metros que se andan y tu
/// velocidad de verdad, medida mientras te mueves (solo en tu PC).
/// </summary>
public static class Llegar
{
    /// <summary>Metros por minuto si aún no se ha medido: entre ir a pie (unos 270) y en montura (más de 600).</summary>
    public const double PorDefecto = 400;
    public const string Clave = "velocidad";

    /// <summary>Tu velocidad (metros por minuto) y si está medida.</summary>
    public static (double metrosMinuto, bool medida) Velocidad(IReadOnlyDictionary<string, Medida>? t) => Tiempos.De(t, Clave, PorDefecto);

    /// <summary>
    /// Minutos hasta un sitio: en el mismo mapa, lo que se anda; en otro, el viaje (tu media) y lo que se anda desde el punto de ruta
    /// más cercano al sitio. Con el juego cerrado, también lo que se tarda en abrirlo.
    /// </summary>
    public static double Minutos(EstadoJugador? j, int mapa, float x, float y, IEnumerable<Punto>? puntosDelMapa, double viajeMedio, double metrosMinuto)
    {
        metrosMinuto = Math.Max(60, metrosMinuto);
        if (j is not null && Mapas.Es(j.MapaId, mapa)) return 0.5 + Viaje.Distancia(j.ContX, j.ContY, x, y) / metrosMinuto;
        double v = viajeMedio + (j is null ? 3 : 0);
        var wp = puntosDelMapa?.Where(p => p.Tipo == TipoPunto.PuntoRuta).MinBy(p => (p.X - x) * (double)(p.X - x) + (p.Y - y) * (double)(p.Y - y));
        return v + (wp is null ? 0 : Viaje.Distancia(wp.X, wp.Y, x, y) / metrosMinuto);
    }
}

/// <summary>3.9: mide a qué velocidad te mueves de verdad, a ratos de 20 segundos. Parado, en combate o tras un salto (un punto de ruta), no cuenta.</summary>
public sealed class Velocimetro
{
    public static readonly TimeSpan Rato = TimeSpan.FromSeconds(20);
    private const double Salto = 100, Minima = 100, Maxima = 3000;   // metros por lectura; metros por minuto

    private uint _mapa;
    private (float x, float y)? _antes;
    private DateTime _desde, _ultima;
    private double _metros;

    /// <returns>Los metros por minuto de un rato que acaba de cerrarse, si eras tú moviéndote; si no, null.</returns>
    public double? Mira(uint mapa, float x, float y, bool pausa, DateTime ahora)
    {
        if (pausa || _antes is not { } a || mapa != _mapa || ahora - _ultima > TimeSpan.FromSeconds(5)) { Empieza(); return null; }
        double d = Viaje.Distancia(a.x, a.y, x, y);
        if (d > Salto) { Empieza(); return null; }
        _metros += d; _antes = (x, y); _ultima = ahora;
        if (ahora - _desde < Rato) return null;
        double v = _metros / (ahora - _desde).TotalMinutes;
        Empieza();
        return v is >= Minima and <= Maxima ? v : null;

        void Empieza() { _mapa = mapa; _antes = (x, y); _desde = _ultima = ahora; _metros = 0; }
    }
}
