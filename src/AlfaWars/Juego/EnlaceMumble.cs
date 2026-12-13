using System.IO.MemoryMappedFiles;
using System.Text;
using System.Text.Json;

namespace AlfaWars.Juego;

/// <summary>Estado del jugador leído del bloque de memoria compartida que GW2 publica (MumbleLink).</summary>
public sealed record EstadoJugador(
    uint Tick, uint MapaId,
    float X, float Y, float Z,          // posición del personaje, en metros
    float MiraX, float MiraZ,           // hacia dónde mira la cámara
    string Personaje, int Profesion, bool EnCombate, bool MapaAbierto,
    float ContX = 0, float ContY = 0,     // posición en el mapa del continente (las mismas coordenadas que la API)
    uint MapaTipo = 0, byte Montura = 0,
    bool JuegoConFoco = true,            // el propio juego dice si tiene el foco
    bool Competitivo = false,            // PvP o McM
    bool EscribiendoChat = false,        // hay un cuadro de texto activo en el juego
    uint ProcesoId = 0,                  // proceso del cliente que escribe el enlace
    int TamanoUi = 1,                    // 0 pequeña, 1 normal, 2 grande, 3 más grande
    bool Comandante = false,
    int Especializacion = 0,
    // 3.1: para pintar dentro del juego (la ruta sobre el mapa y el minimapa)
    float MapaCentroX = 0, float MapaCentroY = 0, float MapaEscala = 0,
    int BrujulaAncho = 0, int BrujulaAlto = 0, float BrujulaGiro = 0, bool BrujulaArriba = false, bool BrujulaRota = false,
    // 3.3: la cámara, para pintar el camino en el suelo
    float CamX = 0, float CamY = 0, float CamZ = 0, float MiraY = 0, float Fov = 0,
    uint Build = 0)                      // 3.8: la versión del juego (para saber si hubo parche)
{
    /// <summary>Metros por unidad de continente (1 unidad = 24 pulgadas).</summary>
    public const float MetrosPorUnidad = 0.6096f;
    /// <summary>Mapas de mundo abierto (PvE) donde tiene sentido explorar: tipo 5 = público.</summary>
    public bool MundoAbierto => MapaTipo is 5 or 16;   // 15 es el Filo de la Niebla (McM), no mundo abierto
    /// <summary>Escala del panel que acompaña al tamaño de la interfaz elegido en el juego.</summary>
    public double EscalaUi => TamanoUi switch { 0 => 0.9, 2 => 1.1, 3 => 1.2, _ => 1.0 };
}

/// <summary>
/// Lector propio del bloque "MumbleLink" de Guild Wars 2. Solo lee, nunca escribe ni toca el juego.
/// Disposición (la estándar de Mumble + el contexto de GW2):
/// 0 versión · 4 tick · 8 posición · 20 frente · 44 nombre · 556 cámara · 568 frente cámara · 592 identidad (JSON) · 1104 largo del contexto · 1108 contexto.
/// Contexto: 28 mapa · 32 tipo de mapa · 48 estado de la interfaz · 60/64 posición en el continente · 80 proceso · 84 montura.
/// </summary>
public sealed class EnlaceMumble : IDisposable
{
    public const int Tamano = 5460;
    private const int PosIdentidad = 592, Contexto = 1108;
    private readonly string _nombre;
    private readonly Func<DateTime> _reloj;
    private readonly byte[] _bloque = new byte[Contexto + 256];
    private readonly byte[] _identidadVista = new byte[512];
    private MemoryMappedFile? _archivo;
    private MemoryMappedViewAccessor? _vista;
    private uint _ultimoTick;
    private DateTime _ultimoCambio = DateTime.MinValue;
    private Identidad _identidad = new("", 0, 0, 1, false);

    /// <param name="nombre">GW2 usa «MumbleLink»; con el argumento -mumble del juego puede ser otro.</param>
    /// <param name="esJuego">Qué proceso cuenta como el juego (por nombre). Por defecto, el de GW2; las pruebas ponen el suyo.</param>
    public EnlaceMumble(string nombre = "MumbleLink", Func<DateTime>? reloj = null, Func<string, bool>? esJuego = null)
    {
        _nombre = string.IsNullOrWhiteSpace(nombre) ? "MumbleLink" : nombre;
        _reloj = reloj ?? (() => DateTime.UtcNow);
        _esJuego = esJuego ?? EsJuego;
    }

    /// <summary>El juego dejó de actualizar el enlace pero su proceso sigue vivo: pantalla de carga (o juego congelado).</summary>
    public bool Cargando { get; private set; }

    /// <summary>El último estado bueno leído (sigue disponible durante las pantallas de carga).</summary>
    public EstadoJugador? Ultimo { get; private set; }

    public EstadoJugador? Leer()
    {
        try
        {
            _archivo ??= MemoryMappedFile.CreateOrOpen(_nombre, Tamano, MemoryMappedFileAccess.ReadWrite);
            _vista ??= _archivo.CreateViewAccessor(0, Tamano, MemoryMappedFileAccess.Read);
        }
        catch { return null; }

        _vista.ReadArray(0, _bloque, 0, _bloque.Length);   // una sola lectura por vuelta
        uint tick = BitConverter.ToUInt32(_bloque, 4);
        Cargando = false;
        if (tick == 0) return null;
        var ahora = _reloj();
        if (tick != _ultimoTick) { _ultimoTick = tick; _ultimoCambio = ahora; }
        else if (ahora - _ultimoCambio > TimeSpan.FromSeconds(2))
        {
            if (Ultimo is { ProcesoId: > 0 } u)
            {
                // Se comprueba como mucho cada 2 s; si el juego ya no está, se olvida (antes se preguntaba para siempre, y si Windows
                // daba ese número a otro programa, el panel se quedaba en «Cargando el mapa…»)
                if (ahora - _ultimaComprobacion > TimeSpan.FromSeconds(2)) { _ultimaComprobacion = ahora; _vivo = ProcesoVivo(u.ProcesoId, _inicioJuego); }
                if (!_vivo) Ultimo = null;
                Cargando = _vivo;
            }
            return null; // juego cerrado o cargando
        }

        // La identidad (JSON) solo cambia al cambiar de personaje o de mapa: se interpreta solo entonces.
        if (!_bloque.AsSpan(PosIdentidad, 512).SequenceEqual(_identidadVista))
        {
            _bloque.AsSpan(PosIdentidad, 512).CopyTo(_identidadVista);
            _identidad = LeerIdentidad(Texto(_bloque, PosIdentidad, 256));
        }
        Ultimo = Interpretar(_bloque, _identidad);
        // Se apunta cuándo arrancó el proceso del juego: si Windows da luego su número a otro programa, no se confunden
        if (Ultimo is { ProcesoId: > 0 } nuevo && nuevo.ProcesoId != _pidVisto) { _pidVisto = nuevo.ProcesoId; _inicioJuego = Inicio(nuevo.ProcesoId); }
        return Ultimo;
    }

    /// <summary>
    /// 3.3: solo dónde estás y hacia dónde mira la cámara, para pintar el camino con fluidez entre dos lecturas normales. No cambia
    /// nada de lo que decide <see cref="Leer"/> (pantallas de carga, juego cerrado…). Null si aún no hay lecturas.
    /// </summary>
    private uint _tickCamara;
    private DateTime _cambioCamara;
    public EstadoJugador? LeerCamara()
    {
        if (_vista is null || Ultimo is null || Cargando) return null;
        _vista.ReadArray(0, _bloque, 0, _bloque.Length);
        // Con el juego parado (una pantalla de carga que empieza) tampoco hay nada que pintar; Leer espera 2 s para lo demás
        uint tick = BitConverter.ToUInt32(_bloque, 4);
        var ahora = _reloj();
        if (tick != _tickCamara) { _tickCamara = tick; _cambioCamara = ahora; }
        return tick == 0 || ahora - _cambioCamara > TimeSpan.FromMilliseconds(500) ? null : Interpretar(_bloque, _identidad);
    }

    internal sealed record Identidad(string Nombre, int Profesion, int Especializacion, int TamanoUi, bool Comandante, float Fov = 0);

    internal static Identidad LeerIdentidad(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            int Entero(string p, int def) => r.TryGetProperty(p, out var x) && x.TryGetInt32(out var n) ? n : def;
            return new Identidad(r.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "", Entero("profession", 0), Entero("spec", 0), Entero("uisz", 1),
                r.TryGetProperty("commander", out var c) && c.ValueKind == JsonValueKind.True,
                r.TryGetProperty("fov", out var fv) && fv.TryGetSingle(out var fov) ? fov : 0);
        }
        catch { return new Identidad("", 0, 0, 1, false); }
    }

    /// <summary>Convierte el bloque leído en el estado del jugador (internal para las pruebas).</summary>
    internal static EstadoJugador Interpretar(byte[] b, Identidad id)
    {
        float F(int o) => BitConverter.ToSingle(b, o);
        uint U(int o) => BitConverter.ToUInt32(b, o);
        uint ui = U(Contexto + 48);
        return new EstadoJugador(
            U(4), U(Contexto + 28),
            F(8), F(12), F(16),
            F(568), F(576),
            id.Nombre, id.Profesion,
            EnCombate: (ui & 0x40) != 0,
            MapaAbierto: (ui & 0x01) != 0,
            ContX: F(Contexto + 60), ContY: F(Contexto + 64),
            MapaTipo: U(Contexto + 32), Montura: b[Contexto + 84],
            JuegoConFoco: (ui & 0x08) != 0,
            Competitivo: (ui & 0x10) != 0,
            EscribiendoChat: (ui & 0x20) != 0,
            ProcesoId: U(Contexto + 80),
            TamanoUi: Math.Clamp(id.TamanoUi, 0, 3),
            Comandante: id.Comandante,
            Especializacion: id.Especializacion,
            MapaCentroX: F(Contexto + 68), MapaCentroY: F(Contexto + 72), MapaEscala: F(Contexto + 76),
            BrujulaAncho: BitConverter.ToUInt16(b, Contexto + 52), BrujulaAlto: BitConverter.ToUInt16(b, Contexto + 54), BrujulaGiro: F(Contexto + 56),
            BrujulaArriba: (ui & 0x02) != 0, BrujulaRota: (ui & 0x04) != 0,
            CamX: F(556), CamY: F(560), CamZ: F(564), MiraY: F(572), Fov: id.Fov, Build: U(Contexto + 44));
    }

    private static string Texto(byte[] b, int inicio, int caracteres)
    {
        var s = Encoding.Unicode.GetString(b, inicio, caracteres * 2);
        int fin = s.IndexOf('\0');
        return fin >= 0 ? s[..fin] : s;
    }

    private DateTime _ultimaComprobacion = DateTime.MinValue;
    private bool _vivo;

    private uint _pidVisto;
    private DateTime? _inicioJuego;

    private readonly Func<string, bool> _esJuego;

    private DateTime? Inicio(uint pid)
    {
        // 0.9.10: solo si es el juego. Si Windows dio ese número a otro programa (el juego cerró y otra herramienta mantiene el
        // enlace abierto), antes se apuntaba su hora y el panel se quedaba «cargando» (y oculto) para siempre
        try { using var p = System.Diagnostics.Process.GetProcessById((int)pid); return _esJuego(p.ProcessName) ? p.StartTime : DateTime.MinValue; }
        catch { return null; }
    }

    private bool ProcesoVivo(uint pid, DateTime? inicio)
    {
        try
        {
            using var p = System.Diagnostics.Process.GetProcessById((int)pid);
            return !p.HasExited && _esJuego(p.ProcessName) && (inicio is null || p.StartTime == inicio);
        }
        catch { return false; }
    }

    internal static bool EsJuego(string proceso) => proceso.StartsWith("Gw2", StringComparison.OrdinalIgnoreCase);

    public void Dispose() { _vista?.Dispose(); _archivo?.Dispose(); }
}
