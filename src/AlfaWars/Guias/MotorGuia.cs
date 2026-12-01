using AlfaWars.Api;
using AlfaWars.Juego;

namespace AlfaWars.Guias;

/// <summary>Lleva el paso actual de una guía y decide cuándo avanzar.</summary>
public sealed class MotorGuia
{
    public Guia? Guia { get; private set; }
    public int Indice { get; private set; }
    public Paso? Actual => Guia is null || Indice >= Guia.Pasos.Count ? null : Guia.Pasos[Indice];
    public bool Terminada => Guia is not null && Indice >= Guia.Pasos.Count;

    // Tras volver atrás (o empezar) en un paso de «llegar», no se da por cumplido hasta que sales de su radio; y tras avanzar
    // solo, el siguiente espera 1,5 s. Antes «Anterior» no servía estando en el sitio (a los 100 ms volvía a avanzar, con sonido)
    // y dos pasos en el mismo sitio pasaban uno tras otro sin poder leerlos.
    private bool _esperarSalir;
    private DateTime _noAntes;
    private readonly Func<DateTime> _reloj;

    public MotorGuia(Func<DateTime>? reloj = null) { _reloj = reloj ?? (() => DateTime.Now); }

    public void Iniciar(Guia guia, int indice = 0) { Guia = guia; Indice = Math.Clamp(indice, 0, guia.Pasos.Count); _esperarSalir = true; }
    public void Detener() { Guia = null; Indice = 0; _esperarSalir = false; }
    public void Siguiente() { if (Guia is not null && Indice < Guia.Pasos.Count) Indice++; _esperarSalir = false; }
    public void Anterior() { if (Indice > 0) Indice--; _esperarSalir = true; }

    /// <summary>Distancia horizontal (metros) y ángulo en grados (0 = de frente, positivo = a la derecha).</summary>
    public static (float distancia, double angulo)? Rumbo(EstadoJugador j, Paso p)
    {
        if (p.Destino is not { Length: 3 } d) return null;
        if (p.Mapa is uint m && m != j.MapaId) return null;
        float dx = d[0] - j.X, dz = d[2] - j.Z;
        float dist = MathF.Sqrt(dx * dx + dz * dz);
        double ang = (Math.Atan2(dx, dz) - Math.Atan2(j.MiraX, j.MiraZ)) * 180 / Math.PI;
        while (ang > 180) ang -= 360;
        while (ang < -180) ang += 360;
        return (dist, ang);
    }

    /// <summary>Se llama en cada lectura; devuelve true si el paso se cumplió y avanzó.</summary>
    public bool Actualizar(EstadoJugador? j, DatosCuenta? cuenta)
    {
        var p = Actual;
        if (p is null) return false;
        bool cumplido = Cumplido(p, j, cuenta);
        if (_esperarSalir && p.Tipo == "llegar") { if (!cumplido) _esperarSalir = false; return false; }
        if (!cumplido || _reloj() < _noAntes) return false;
        Siguiente();
        _noAntes = _reloj().AddSeconds(1.5);
        return true;
    }

    public static bool Cumplido(Paso p, EstadoJugador? j, DatosCuenta? cuenta) => p.Tipo switch
    {
        "llegar" => j is not null && Rumbo(j, p) is { } r && r.distancia <= p.Radio,
        "logro" => cuenta is not null && p.Logro is int l && cuenta.LogrosHechos.Contains(l),
        "objeto" => cuenta is not null && p.Objeto is int o && cuenta.Cantidad(o) >= p.Cantidad,
        _ => false,
    };
}
