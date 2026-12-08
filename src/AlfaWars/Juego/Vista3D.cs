namespace AlfaWars.Juego;

/// <summary>
/// 3.3: dónde cae en la pantalla un punto del mundo del juego, con la cámara que publica el propio juego (MumbleLink). Las
/// coordenadas son las de MumbleLink: metros, con Y hacia arriba (X este, Z norte), mano izquierda. Solo se lee; nada se toca en el juego.
/// </summary>
public readonly struct Vista3D
{
    private readonly double _px, _py, _pz, _fx, _fy, _fz, _rx, _ry, _rz, _ux, _uy, _uz, _k, _ancho, _alto;

    public Vista3D(EstadoJugador j, double ancho, double alto)
    {
        (_px, _py, _pz) = (j.CamX, j.CamY, j.CamZ);
        (_ancho, _alto) = (ancho, alto);
        double n = Math.Sqrt(j.MiraX * j.MiraX + j.MiraY * j.MiraY + j.MiraZ * j.MiraZ);
        (_fx, _fy, _fz) = n < 1e-6 ? (0, 0, 1) : (j.MiraX / n, j.MiraY / n, j.MiraZ / n);
        // derecha = arriba × frente; arriba de la cámara = frente × derecha
        double l = Math.Sqrt(_fz * _fz + _fx * _fx);
        (_rx, _ry, _rz) = l < 1e-6 ? (1, 0, 0) : (_fz / l, 0, -_fx / l);
        (_ux, _uy, _uz) = (_fy * _rz - _fz * _ry, _fz * _rx - _fx * _rz, _fx * _ry - _fy * _rx);
        double fov = j.Fov is > 0.2f and < 2.5f ? j.Fov : 0.873;   // sin dato (o raro), el normal del juego (50°)
        _k = alto / 2 / Math.Tan(fov / 2);
    }

    /// <summary>El punto visto desde la cámara: metros a la derecha, hacia arriba y hacia delante.</summary>
    public (double derecha, double arriba, double delante) Relativo(double x, double y, double z)
    {
        double dx = x - _px, dy = y - _py, dz = z - _pz;
        return (dx * _rx + dy * _ry + dz * _rz, dx * _ux + dy * _uy + dz * _uz, dx * _fx + dy * _fy + dz * _fz);
    }

    /// <summary>En la pantalla (null si queda detrás de la cámara o pegado a ella).</summary>
    public (double x, double y)? Proyectar(double x, double y, double z)
    {
        var (d, a, f) = Relativo(x, y, z);
        return f < 0.5 ? null : (_ancho / 2 + d / f * _k, _alto / 2 - a / f * _k);
    }

    /// <summary>Un punto del mapa (coordenadas de la API) en el mundo del juego, a la altura del jugador (el mapa no tiene altura).</summary>
    public static (double x, double y, double z) EnMundo(EstadoJugador j, double contX, double contY) =>
        (j.X + (contX - j.ContX) * EstadoJugador.MetrosPorUnidad, j.Y, j.Z - (contY - j.ContY) * EstadoJugador.MetrosPorUnidad);

    /// <summary>
    /// A qué distancia de ti van las flechas del suelo. Van ancladas al destino, así que al andar las vas dejando atrás y desaparecen;
    /// <paramref name="fase"/> (0–1) las hace avanzar.
    /// </summary>
    public static IEnumerable<double> Flechas(double distancia, double fase, double cada = 4, double desde = 2, double hasta = 42)
    {
        double s = ((distancia + fase * cada) % cada + cada) % cada;
        while (s < desde) s += cada;
        for (; s <= Math.Min(hasta, distancia - 1); s += cada) yield return s;
    }
}
