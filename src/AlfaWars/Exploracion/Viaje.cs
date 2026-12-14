using AlfaWars.Juego;

namespace AlfaWars.Exploracion;

/// <summary>
/// 3.7: adónde vas cuando el destino está en otro mapa (un jefe del mundo, la siguiente parada de una misión, el mapa que vas a
/// explorar): con el mapa grande del juego abierto se pinta una línea punteada desde ti hasta allí, el punto de ruta al que viajar
/// y cuánto queda. Antes, fuera del mapa del destino no se pintaba nada y «Abre el mapa (M) y viaja allí» no llevaba a ninguna parte.
/// </summary>
/// <param name="X">El destino, en coordenadas del continente (las de la API).</param>
/// <param name="Atajo">El punto de ruta al que viajar (el del evento o el más cercano al destino), si se sabe.</param>
public sealed record Viaje(float X, float Y, string Titulo, string Mapa, string Reloj, Punto? Atajo)
{
    /// <summary>Los metros en línea recta desde tu personaje (el juego no publica los caminos de verdad).</summary>
    public double MetrosDesde(float contX, float contY) => Distancia(contX, contY, X, Y);

    /// <summary>Los metros a pie desde el punto de ruta al que viajas.</summary>
    public double? MetrosDesdeAtajo => Atajo is { } w ? Distancia(w.X, w.Y, X, Y) : null;

    public static double Distancia(float x0, float y0, float x1, float y1) =>
        Math.Sqrt((x1 - x0) * (double)(x1 - x0) + (y1 - y0) * (double)(y1 - y0)) * EstadoJugador.MetrosPorUnidad;

    /// <summary>«350 m», «4,2 km».</summary>
    public static string Texto(double metros) => metros >= 1000 ? (metros / 1000).ToString("0.0", Interfaz.Textos.Es) + " km" : $"{Math.Max(1, Math.Round(metros / 10) * 10):0} m";

    /// <summary>Lo que dice la etiqueta del destino: qué es, cuándo y cuánto queda.</summary>
    public string Etiqueta(float contX, float contY)
    {
        var lineas = new List<string> { Titulo == Mapa || Mapa.Length == 0 ? Titulo : $"{Titulo} · {Mapa}" };
        var cuanto = $"{Texto(MetrosDesde(contX, contY))} de ti en línea recta";
        lineas.Add(Reloj.Length > 0 ? $"{Reloj} · {cuanto}" : cuanto);
        // Una sola etiqueta (con dos, se pisaban cuando el punto de ruta está cerca del destino). 4.1.1: por pasos, qué hacer y en qué orden
        if (Atajo is { } w && MetrosDesdeAtajo is { } a)
        {
            lineas.Add($"① Doble clic en el aro dorado ✈ {w.Nombre}");
            lineas.Add($"② Luego {Texto(a)} a pie (línea dorada): al llegar te aviso");
        }
        return string.Join("\n", lineas);
    }

    /// <summary>
    /// El viaje de ahora, o null si no hace falta: sin ruta, en el mismo mapa (ahí ya se pinta la ruta de siempre) o en otro
    /// continente (la Niebla: el mapa del juego no es el mismo, no hay línea que trazar).
    /// </summary>
    public static Viaje? Ahora(EstadoJugador j)
    {
        if (Explorador.Mapa is not { } m || Explorador.Actual is not { } p || Mapas.Es(j.MapaId, m.Id)) return null;
        if (Mapas.Buscar(j.MapaId) is not { } aqui || aqui.Continente != m.Continente) return null;
        float x = p.X, y = p.Y;
        if (Explorador.SoloMapa(p) || (x == 0 && y == 0))
        {
            // «Llega a este mapa»: al centro del mapa
            if (!DatosMapas.Mapas.TryGetValue(m.Id, out var d)) return null;
            x = (float)((d.X0 + d.X1) / 2); y = (float)((d.Y0 + d.Y1) / 2);
        }
        var paso = PasoGuia.Ahora(j);
        var titulo = Explorador.Modo == TipoRuta.Destino ? Explorador.NombreDestino ?? p.Nombre : Explorador.SoloMapa(p) ? m.Nombre : p.Nombre;
        if (titulo.Length == 0) titulo = m.Nombre;
        return new Viaje(x, y, titulo, m.Nombre, paso?.Reloj ?? "", paso?.Atajo);
    }

    // ---------------- geometría (en la pantalla) ----------------

    /// <summary>
    /// El trozo del segmento a→b que cae dentro del rectángulo (Liang-Barsky), o null si no lo toca. Así no se mandan al dibujo
    /// puntos a cientos de miles de píxeles cuando el destino queda lejísimos con el mapa muy acercado.
    /// </summary>
    public static ((double x, double y) a, (double x, double y) b)? Recortar((double x, double y) a, (double x, double y) b, double x0, double y0, double x1, double y1)
    {
        double dx = b.x - a.x, dy = b.y - a.y, t0 = 0, t1 = 1;
        foreach (var (pp, q) in new[] { (-dx, a.x - x0), (dx, x1 - a.x), (-dy, a.y - y0), (dy, y1 - a.y) })
        {
            if (pp == 0) { if (q < 0) return null; continue; }
            double r = q / pp;
            if (pp < 0) { if (r > t1) return null; if (r > t0) t0 = r; }
            else { if (r < t0) return null; if (r < t1) t1 = r; }
        }
        return ((a.x + t0 * dx, a.y + t0 * dy), (a.x + t1 * dx, a.y + t1 * dy));
    }

    /// <summary>
    /// Dónde poner la flecha cuando el destino queda fuera de la vista: el punto del borde (con margen) en la dirección del destino,
    /// visto desde <paramref name="desde"/> (tu personaje, o el centro si tú tampoco estás a la vista).
    /// </summary>
    public static (double x, double y) EnBorde((double x, double y) desde, (double x, double y) hacia, double ancho, double alto, double margen)
    {
        double x0 = margen, y0 = margen, x1 = Math.Max(margen + 1, ancho - margen), y1 = Math.Max(margen + 1, alto - margen);
        var d = (x: Math.Clamp(desde.x, x0, x1), y: Math.Clamp(desde.y, y0, y1));
        double dx = hacia.x - d.x, dy = hacia.y - d.y, t = double.PositiveInfinity;
        if (dx > 0) t = Math.Min(t, (x1 - d.x) / dx); else if (dx < 0) t = Math.Min(t, (x0 - d.x) / dx);
        if (dy > 0) t = Math.Min(t, (y1 - d.y) / dy); else if (dy < 0) t = Math.Min(t, (y0 - d.y) / dy);
        if (double.IsInfinity(t)) return d;
        t = Math.Clamp(t, 0, 1);
        return (d.x + dx * t, d.y + dy * t);
    }
}
