using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Guias;
using AlfaWars.Objetivos;

namespace AlfaWars;

/// <summary>Estado compartido entre el panel flotante y la ventana principal.</summary>
public static class Estado
{
    public static Progreso Ajustes { get; } = Progreso.Cargar();
    public static Catalogo? Catalogo { get; set; }
    public static DatosCuenta? Cuenta { get; set; }
    /// <summary>Último estado leído del juego (null si no está abierto).</summary>
    public static Juego.EstadoJugador? Jugador { get; set; }

    /// <summary>Se dispara cuando cambian la cuenta, el catálogo o los objetivos.</summary>
    public static event Action? Cambio;
    public static void Avisar() => Cambio?.Invoke();

    /// <summary>La ventana principal pide al panel que use una guía.</summary>
    public static event Action<Guia>? GuiaElegida;
    public static void ElegirGuia(Guia g) => GuiaElegida?.Invoke(g);

    /// <summary>Pide al panel que vuelva a leer la API ahora.</summary>
    public static event Func<Task>? PedirActualizar;
    public static Task Actualizar() => PedirActualizar?.Invoke() ?? Task.CompletedTask;

    /// <summary>Ruta de un objetivo con su cantidad y los pasos marcados a mano.</summary>
    public static NodoRuta? Ruta(int id) =>
        Catalogo is null ? null : new GeneradorRuta(Catalogo, Cuenta, Manuales(id)).Generar(id, Ajustes.Cantidad(id));

    public static IEnumerable<string> Manuales(int objetivo) =>
        Ajustes.PasosManuales.Where(k => k.StartsWith(objetivo + ":")).Select(k => k[(k.IndexOf(':') + 1)..]);

    public static void MarcarManual(int objetivo, NodoRuta n, bool hecho)
    {
        var k = $"{objetivo}:{n.Clave}";
        if (hecho) Ajustes.PasosManuales.Add(k); else Ajustes.PasosManuales.Remove(k);
        Ajustes.Guardar();
        Avisar();
    }

    /// <summary>Tiempo hasta el reinicio diario (00:00 UTC) y semanal (lunes 07:30 UTC).</summary>
    public static (TimeSpan diario, TimeSpan semanal) Reinicios()
    {
        var ahora = DateTime.UtcNow;
        var diario = ahora.Date.AddDays(1) - ahora;
        int dias = ((int)DayOfWeek.Monday - (int)ahora.DayOfWeek + 7) % 7;
        var semanal = ahora.Date.AddDays(dias).AddHours(7.5);
        if (semanal <= ahora) semanal = semanal.AddDays(7);
        return (diario, semanal - ahora);
    }

    public static string Duracion(TimeSpan t) => t.TotalDays >= 1 ? $"{(int)t.TotalDays} d {t.Hours} h" : $"{t.Hours} h {t.Minutes:00} min";

    /// <summary>Porcentaje hecho de un árbol de ruta (por nodos cumplidos).</summary>
    public static double Avance(NodoRuta raiz)
    {
        var todos = GeneradorRuta.Recorrer(raiz).ToList();
        return todos.Count == 0 ? 0 : todos.Count(n => n.Hecho) / (double)todos.Count;
    }
}
