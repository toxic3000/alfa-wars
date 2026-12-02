namespace AlfaWars.Juego;

/// <summary>
/// 3.1: dónde cae en la pantalla del juego un punto del mapa del continente (las coordenadas de la API), con lo que publica el
/// propio juego (MumbleLink): el centro y la escala del mapa, y el tamaño, la posición y el giro del minimapa. Como hacen las
/// herramientas de la comunidad (Blish HUD, TacO): solo se lee, nada se toca en el juego.
/// </summary>
public static class Proyeccion
{
    /// <summary>
    /// En el mapa grande (abierto): un píxel de pantalla son «escala» unidades del continente, alrededor del centro de la pantalla.
    /// <paramref name="ajuste"/> corrige la escala si en algún equipo no cuadra (Ajustes → Dentro del juego).
    /// </summary>
    public static (double x, double y) EnMapa(double contX, double contY, EstadoJugador j, double ancho, double alto, double ajuste = 1)
    {
        double esc = j.MapaEscala <= 0 ? 1 : j.MapaEscala;
        return (ancho / 2 + (contX - j.MapaCentroX) / esc * ajuste, alto / 2 + (contY - j.MapaCentroY) / esc * ajuste);
    }

    /// <summary>
    /// El rectángulo del minimapa en la pantalla del juego: abajo a la derecha (o arriba, si lo pusiste arriba en el juego). Abajo deja
    /// sitio a la barra de abajo del juego.
    /// </summary>
    public static (double x, double y, double ancho, double alto) Minimapa(EstadoJugador j, double ancho, double alto)
    {
        double w = j.BrujulaAncho, h = j.BrujulaAlto;
        double y = j.BrujulaArriba ? 0 : alto - h - 37;
        return (ancho - w, y, w, h);
    }

    /// <summary>En el minimapa: alrededor de su centro, con su escala y, si gira con la cámara, girado.</summary>
    public static (double x, double y)? EnMinimapa(double contX, double contY, EstadoJugador j, double ancho, double alto, double ajuste = 1)
    {
        if (j.BrujulaAncho <= 0 || j.BrujulaAlto <= 0) return null;
        var (mx, my, mw, mh) = Minimapa(j, ancho, alto);
        double esc = j.MapaEscala <= 0 ? 1 : j.MapaEscala;
        double dx = (contX - j.MapaCentroX) / esc * ajuste, dy = (contY - j.MapaCentroY) / esc * ajuste;
        if (j.BrujulaRota)
        {
            double a = -j.BrujulaGiro, cos = Math.Cos(a), sin = Math.Sin(a);
            (dx, dy) = (dx * cos - dy * sin, dx * sin + dy * cos);
        }
        double x = mx + mw / 2 + dx, y = my + mh / 2 + dy;
        return x >= mx && x <= mx + mw && y >= my && y <= my + mh ? (x, y) : null;   // fuera del minimapa, no se pinta
    }

    /// <summary>
    /// Revisión 3.1: el mapa del juego crece con el tamaño de su interfaz (pequeña, normal, grande, más grande), como el lobo. Por
    /// encima va el ajuste a mano de Ajustes (por si en tu equipo no cuadra).
    /// </summary>
    public static double FactorUi(int tamanoUi) => tamanoUi switch { 0 => 0.9, 2 => 1.11, 3 => 1.22, _ => 1.0 };

    /// <summary>
    /// El sitio por defecto del lobo: a la derecha de los iconos de arriba a la izquierda del juego, según el tamaño de su interfaz
    /// (pequeña, normal, grande, más grande). Se puede mover con Mayús + arrastrar.
    /// </summary>
    public static (double x, double y) LoboPorDefecto(int tamanoUi)
    {
        double f = FactorUi(tamanoUi);
        return (Math.Round(292 * f), Math.Round(2 * f));
    }
}
