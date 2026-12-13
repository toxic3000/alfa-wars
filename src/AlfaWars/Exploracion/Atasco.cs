using AlfaWars.Juego;

namespace AlfaWars.Exploracion;

/// <summary>
/// 3.8: «¿Atascado?». Dos minutos moviéndote sin acercarte más al punto, estando cerca o alejándote: se avisa una vez por punto. Parado
/// (en la ventana, hablando) no cuenta; en combate, con el mapa abierto o cargando, el tiempo se para.
/// </summary>
public sealed class Atasco
{
    public static readonly TimeSpan Rato = TimeSpan.FromMinutes(2);
    private const double Cerca = 150, Avance = 10, Andado = 40, Salto = 100;

    private string _clave = "";
    private double _min, _andado;
    private DateTime _desde, _antes;
    private (float x, float y) _pos;
    private readonly HashSet<string> _avisados = new();

    /// <returns>True la primera vez que pareces atascado en ese punto.</returns>
    public bool Mira(string clave, double metros, float x, float y, DateTime ahora, bool pausa)
    {
        if (clave != _clave) { _clave = clave; Empieza(); return false; }
        var paso = ahora - _antes; _antes = ahora;
        double d = Math.Sqrt((x - _pos.x) * (x - _pos.x) + (y - _pos.y) * (y - _pos.y)) * EstadoJugador.MetrosPorUnidad;
        _pos = (x, y);
        if (d > Salto) { Empieza(); return false; }   // un punto de ruta: se empieza a contar otra vez
        if (pausa || paso > TimeSpan.FromSeconds(10)) { _desde += paso; return false; }
        _andado += d;
        if (metros < _min - Avance) { _min = metros; _desde = ahora; _andado = 0; return false; }
        if (ahora - _desde < Rato || _andado < Andado || !(_min < Cerca || metros > _min + Cerca)) return false;
        return _avisados.Add(clave);

        void Empieza() { _min = metros; _desde = _antes = ahora; _andado = 0; _pos = (x, y); }
    }

    /// <summary>Otro punto de ruta por el que intentarlo: el segundo más cercano al destino (el primero es el que ya te propone).</summary>
    public static Punto? OtroPuntoDeRuta(IEnumerable<Punto> puntos, Punto destino, Punto? menosEste) =>
        puntos.Where(p => p.Tipo == TipoPunto.PuntoRuta && p.Chat is not null && p.Clave != destino.Clave && p.Clave != menosEste?.Clave)
            .OrderBy(p => (p.X - destino.X) * (p.X - destino.X) + (p.Y - destino.Y) * (p.Y - destino.Y)).Skip(menosEste is null ? 1 : 0).FirstOrDefault();
}
