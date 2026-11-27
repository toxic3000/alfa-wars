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

    /// <summary>Se dispara cuando cambian la cuenta, el catálogo o los objetivos.</summary>
    public static event Action? Cambio;
    public static void Avisar() => Cambio?.Invoke();

    /// <summary>La ventana principal pide al panel que use una guía.</summary>
    public static event Action<Guia>? GuiaElegida;
    public static void ElegirGuia(Guia g) => GuiaElegida?.Invoke(g);

    /// <summary>Pide al panel que vuelva a leer la API ahora.</summary>
    public static event Func<Task>? PedirActualizar;
    public static Task Actualizar() => PedirActualizar?.Invoke() ?? Task.CompletedTask;

    public static NodoRuta? Ruta(int id) =>
        Catalogo is null ? null : new GeneradorRuta(Catalogo, Cuenta).Generar(id);

    /// <summary>Porcentaje hecho de un árbol de ruta (por nodos cumplidos).</summary>
    public static double Avance(NodoRuta raiz)
    {
        var todos = GeneradorRuta.Recorrer(raiz).ToList();
        return todos.Count == 0 ? 0 : todos.Count(n => n.Hecho) / (double)todos.Count;
    }
}
