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
    /// 3.2: calibrar la escala con un clic. Con el mapa grande abierto, haces clic donde está tu personaje: se compara con dónde lo
    /// pondría Alfa Wars (con <paramref name="factor"/>, el del tamaño de la interfaz) y sale el ajuste que hace que cuadren. Hace falta
    /// que tu personaje no esté en el centro del mapa (si no, no hay distancia que comparar) y que el clic caiga hacia el mismo lado.
    /// </summary>
    public static (double? ajuste, string texto) Calibrar(EstadoJugador j, double ancho, double alto, double clicX, double clicY, double factor)
    {
        double esc = j.MapaEscala <= 0 ? 1 : j.MapaEscala;
        double px = (j.ContX - j.MapaCentroX) / esc * factor, py = (j.ContY - j.MapaCentroY) / esc * factor;
        double cx = clicX - ancho / 2, cy = clicY - alto / 2;
        double dp = Math.Sqrt(px * px + py * py), dc = Math.Sqrt(cx * cx + cy * cy);
        if (dp < 40) return (null, "Tu personaje está casi en el centro del mapa: arrastra el mapa para que quede lejos del centro y vuelve a hacer clic.");
        if (dc < 10) return (null, "El clic cayó en el centro del mapa: haz clic encima de la flecha de tu personaje.");
        double angulo = Math.Abs(Math.Atan2(py, px) - Math.Atan2(cy, cx)) * 180 / Math.PI;
        if (angulo > 180) angulo = 360 - angulo;
        if (angulo > 25) return (null, $"El clic no cae hacia donde está tu personaje (se desvía {angulo:0}°). ¿Era la flecha de tu personaje? Prueba otra vez.");
        double ajuste = Math.Round(dc / dp, 2);
        if (ajuste < 0.5 || ajuste > 1.5) return (null, $"Saldría un ajuste de {ajuste:0.00}, fuera de lo normal (0,50–1,50). Prueba otra vez con el mapa sin acercar ni alejar del todo.");
        return (ajuste, $"Listo: ajuste {ajuste:0.00}. La ruta ya debería caer en su sitio.");
    }

    /// <summary>
    /// Revisión 3.1: el mapa del juego crece con el tamaño de su interfaz (pequeña, normal, grande, más grande), como el lobo. Por
    /// encima va el ajuste a mano de Ajustes (por si en tu equipo no cuadra).
    /// </summary>
    public static double FactorUi(int tamanoUi) => tamanoUi switch { 0 => 0.9, 2 => 1.11, 3 => 1.22, _ => 1.0 };

    /// <summary>
    /// El sitio por defecto del lobo: a la derecha de los iconos de arriba a la izquierda del juego, según el tamaño de su interfaz
    /// (pequeña, normal, grande, más grande). Se puede arrastrar.
    /// 3.1.2: en el juego, con la interfaz normal, la barra de iconos llega a unos 285 px (9 iconos, el último el del Bazar del León
    /// Negro) y el lobo a 292 se pegaba a él. Ahora deja sitio para un icono más y su aviso de «nuevo».
    /// </summary>
    /// <remarks>
    /// 3.3: más a la derecha todavía (400) y, con la pantalla escalada en Windows (125 %, 150 %…), en proporción: el juego también puede
    /// agrandar sus iconos y por eso el lobo seguía cayendo encima del León Negro.
    /// </remarks>
    public static (double x, double y) LoboPorDefecto(int tamanoUi, double escalaWindows = 1)
    {
        double f = FactorUi(tamanoUi) * Math.Clamp(escalaWindows, 1, 3);
        return (Math.Round(328 * f), Math.Round(3 * f));   // 3.6: en la fila de iconos, justo después del León Negro (cada icono del juego va a ~30 px del anterior)
    }
}
