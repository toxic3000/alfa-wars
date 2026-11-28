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
    uint MapaTipo = 0, byte Montura = 0)
{
    /// <summary>Metros por unidad de continente (1 unidad = 24 pulgadas).</summary>
    public const float MetrosPorUnidad = 0.6096f;
    /// <summary>Mapas de mundo abierto (PvE) donde tiene sentido explorar: tipo 5 = público.</summary>
    public bool MundoAbierto => MapaTipo is 5 or 15 or 16;
}

/// <summary>Lector propio del bloque "MumbleLink" de Guild Wars 2. Solo lee, nunca escribe ni toca el juego.</summary>
public sealed class EnlaceMumble : IDisposable
{
    private const int Tamano = 5460;
    private MemoryMappedFile? _archivo;
    private MemoryMappedViewAccessor? _vista;
    private uint _ultimoTick;
    private DateTime _ultimoCambio = DateTime.MinValue;

    public EstadoJugador? Leer()
    {
        try
        {
            _archivo ??= MemoryMappedFile.CreateOrOpen("MumbleLink", Tamano, MemoryMappedFileAccess.ReadWrite);
            _vista ??= _archivo.CreateViewAccessor(0, Tamano, MemoryMappedFileAccess.Read);
        }
        catch { return null; }

        var v = _vista;
        uint tick = v.ReadUInt32(4);
        if (tick == 0) return null;
        if (tick != _ultimoTick) { _ultimoTick = tick; _ultimoCambio = DateTime.UtcNow; }
        else if (DateTime.UtcNow - _ultimoCambio > TimeSpan.FromSeconds(2)) return null; // juego cerrado o cargando

        string nombre = ""; int prof = 0;
        try
        {
            using var doc = JsonDocument.Parse(LeerTexto(v, 592, 256));
            nombre = doc.RootElement.GetProperty("name").GetString() ?? "";
            prof = doc.RootElement.GetProperty("profession").GetInt32();
        }
        catch { }

        const int ctx = 1108;
        uint estadoUi = v.ReadUInt32(ctx + 48);
        return new EstadoJugador(
            tick, v.ReadUInt32(ctx + 28),
            v.ReadSingle(8), v.ReadSingle(12), v.ReadSingle(16),
            v.ReadSingle(568), v.ReadSingle(576),
            nombre, prof,
            EnCombate: (estadoUi & 0x40) != 0,
            MapaAbierto: (estadoUi & 0x01) != 0,
            ContX: v.ReadSingle(ctx + 60), ContY: v.ReadSingle(ctx + 64),
            MapaTipo: v.ReadUInt32(ctx + 32), Montura: v.ReadByte(ctx + 84));
    }

    private static string LeerTexto(MemoryMappedViewAccessor v, long inicio, int caracteres)
    {
        var bytes = new byte[caracteres * 2];
        v.ReadArray(inicio, bytes, 0, bytes.Length);
        var s = Encoding.Unicode.GetString(bytes);
        int fin = s.IndexOf('\0');
        return fin >= 0 ? s[..fin] : s;
    }

    public void Dispose() { _vista?.Dispose(); _archivo?.Dispose(); }
}
