using System.IO;
using System.Text.Json;

namespace AlfaWars.Guias;

/// <summary>Recuerda en qué guía y paso va cada personaje.</summary>
public sealed class Progreso
{
    public Dictionary<string, Marca> PorPersonaje { get; set; } = new();
    public double PanelX { get; set; } = 40;
    public double PanelY { get; set; } = 200;

    // Objetivos (objetos que el jugador quiere conseguir) y ajustes del panel
    public List<int> Objetivos { get; set; } = new();
    public int? ObjetivoActivo { get; set; }
    public double Opacidad { get; set; } = 0.95;
    public bool OcultarConMapa { get; set; } = true;
    public bool PanelPlegado { get; set; }
    public bool PanelCompacto { get; set; }

    // 0.2.2
    public Dictionary<int, int> Cantidades { get; set; } = new();          // objetivo → cantidad deseada
    public HashSet<string> PasosManuales { get; set; } = new();            // "objetivo:objeto" marcados a mano
    public List<int> Favoritos { get; set; } = new();
    public List<string> Recientes { get; set; } = new();
    public List<Pendiente> Pendientes { get; set; } = new();
    public double VentanaX { get; set; } = double.NaN;
    public double VentanaY { get; set; } = double.NaN;
    public double VentanaAncho { get; set; } = 1220;
    public double VentanaAlto { get; set; } = 780;
    public bool VentanaMaximizada { get; set; }
    public string UltimaPestana { get; set; } = "Inicio";
    public bool AsistenteVisto { get; set; }

    // 0.2.3 · rutas y objetivos
    public Dictionary<int, string> Modos { get; set; } = new();                       // objetivo → Barato/Fabricar/Comprar
    public Dictionary<int, string> Notas { get; set; } = new();                       // notas personales por objetivo
    public Dictionary<int, SortedDictionary<string, double>> Historial { get; set; } = new(); // objetivo → fecha → avance
    public Dictionary<int, DateTime> Añadidos { get; set; } = new();                  // cuándo empezaste a seguirlo
    public bool CompartirInventario { get; set; } = true;
    public string ModoPorDefecto { get; set; } = "Barato";
    public List<int> Conseguidos { get; set; } = new();                               // objetivos ya conseguidos
    public bool PasarAlSiguiente { get; set; } = true;

    // 0.2.5 · exploración
    public Dictionary<string, HashSet<string>> Explorados { get; set; } = new();     // "personaje|mapa" → puntos hechos
    public List<string> TiposOcultos { get; set; } = new();                            // tipos de punto que no quieres en la ruta
    public int? ExplorandoMapa { get; set; }
    public string UltimoPersonaje { get; set; } = "";
    public bool OfrecerExploracion { get; set; } = true;                               // al entrar en un mapa, ofrecer guiarte
    public bool ExplorarAlEntrar { get; set; }                                         // … o empezar sola

    // 0.2.7 · oro y Bazar
    public List<int> NoVender { get; set; } = new();                                   // objetos que no quieres que te sugiera vender
    public List<Vigilado> Vigilados { get; set; } = new();                             // precios que sigues
    public int AvisoGemas { get; set; }                                                // avisar si una gema cuesta menos de (cobre)
    public long MargenMinimo { get; set; } = 500;                                      // beneficio mínimo al fabricar (cobre)
    public bool FabricarTodas { get; set; }

    // 0.2.9 · calidad
    public double EscalaTexto { get; set; } = 1.0;

    // 0.3.0 · eventos
    public HashSet<string> EventosFavoritos { get; set; } = new();                    // "grupo:fase"
    public HashSet<string> CategoriasOcultas { get; set; } = new();
    public int AvisoEventosMin { get; set; } = 5;                                     // avisar N minutos antes de un favorito
    public double VentanaEventosHoras { get; set; } = 2;
    public bool OcultarEventosHechos { get; set; }
    public bool SoloFavoritos { get; set; }

    // 0.3.0 · panel del juego 2.0
    public bool OcultarSinJuego { get; set; } = true;          // ocultar si GW2 está abierto pero en segundo plano
    public bool OcultarEnCombate { get; set; }
    public bool PanelAtravesable { get; set; }                 // los clics pasan al juego
    public bool PanelBloqueado { get; set; }
    public double PanelEscala { get; set; } = 1.0;
    public bool PanelVerObjetivo { get; set; } = true;
    public bool PanelVerGuia { get; set; } = true;
    public bool PanelVerEventos { get; set; } = true;
    public bool PanelVerEstado { get; set; } = true;
    public bool Sonidos { get; set; } = true;

    public sealed class Vigilado
    {
        public int Id { get; set; }
        public int Bajo { get; set; }    // avisar si se puede comprar por menos de esto (cobre)
        public int Sobre { get; set; }   // avisar si se puede vender por más de esto (cobre)
    }                                // al conseguir el activo, activar el siguiente

    public sealed class Pendiente { public string Texto { get; set; } = ""; public bool Hecho { get; set; } }

    public int Cantidad(int objetivo) => Cantidades.TryGetValue(objetivo, out var n) && n > 0 ? n : 1;

    public sealed record Marca(string Guia, int Paso);

    private static string Ruta => Path.Combine(Rutas.Datos, "progreso.json");

    /// <summary>Carga tus ajustes; si el archivo está dañado, recupera la copia .bak (nunca empieza de cero sin avisar).</summary>
    public static Progreso Cargar() => Datos.ArchivoSeguro.Leer(Ruta, Deserializar) ?? new();

    /// <summary>Guarda de forma segura (archivo temporal + copia .bak).</summary>
    public void Guardar()
    {
        try { Datos.ArchivoSeguro.Escribir(Ruta, Serializar(this)); }
        catch (Exception ex) { Api.Registro.Escribir("No se pudo guardar progreso.json: " + ex.Message); }
    }

    public static string Serializar(Progreso p) => JsonSerializer.Serialize(p, Opciones);
    public static Progreso? Deserializar(string texto) => JsonSerializer.Deserialize<Progreso>(texto, Opciones);

    // NaN (posición de ventana sin guardar) debe poder escribirse.
    private static readonly JsonSerializerOptions Opciones = new()
    {
        WriteIndented = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };
}

public static class Rutas
{
    public static string Datos => Crear(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlfaWars"));
    public static string GuiasUsuario => Crear(Path.Combine(Datos, "guias"));
    public static string GuiasIncluidas => Path.Combine(AppContext.BaseDirectory, "contenido");
    private static string Crear(string r) { Directory.CreateDirectory(r); return r; }
}


