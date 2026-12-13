using System.IO;
using System.Text.Json;
using AlfaWars.Exploracion;
using AlfaWars.Guias;

namespace AlfaWars.Eventos;

/// <summary>Una vez concreta de un evento al que se sabe llegar: en qué mapa y en qué sitio.</summary>
public sealed record Cita(Ocurrencia O, int Mapa, string NombreMapa, Punto Sitio)
{
    public string Nombre => Calendario.Nombre(O.Fase, Estado.Ajustes.NombresEnIngles);
    /// <summary>«ahora» o «en 6 min».</summary>
    public string Cuando(DateTime ahora) => O.EnCurso(ahora) ? "ahora" : $"en {Math.Max(1, (int)Math.Ceiling((O.InicioUtc - ahora).TotalMinutes))} min";
}

/// <summary>3.4: las flechas hasta los eventos: a qué sitio ir, a cuáles puedes y llevarte.</summary>
public static class EventosGuia
{
    private static readonly Lazy<Dictionary<string, (int mapa, float x, float y, float alto)>> _exactos = new(() =>
    {
        try
        {
            using var d = JsonDocument.Parse(File.ReadAllText(Rutas.Contenido("eventos-sitios.json")));
            return d.RootElement.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.Array)
                .ToDictionary(p => p.Name, p => (p.Value[0].GetInt32(), (float)p.Value[1].GetDouble(), (float)p.Value[2].GetDouble(), (float)p.Value[3].GetDouble()));
        }
        catch (Exception ex) { Api.Registro.Escribir("eventos-sitios.json: " + ex.Message); return new(); }
    });

    private static bool EsJefe(Ocurrencia o) => o.Grupo.Id is "core-wb" or "core-hwb";

    /// <summary>El sitio del evento: el del jefe si se sabe; si no, su punto de ruta. Lleva el código del punto de ruta para viajar.</summary>
    public static (int mapa, Punto punto)? Sitio(Ocurrencia o)
    {
        var nombre = Calendario.Nombre(o.Fase, Estado.Ajustes.NombresEnIngles);
        // 3.8: primero el que fijaste tú estando allí; luego el oficial
        if (Estado.Ajustes.SitiosEventos.TryGetValue(ClaveSitio(o), out var s) && s.Length == 4)
            return ((int)s[0], new Punto(TipoPunto.Destino, 1, nombre, (float)s[1], (float)s[2], 0, o.Fase.Chat) { Altura = (float)s[3] });
        if (_exactos.Value.TryGetValue(ClaveSitio(o), out var e))
            return (e.mapa, new Punto(TipoPunto.Destino, 1, nombre, e.x, e.y, 0, o.Fase.Chat) { Altura = e.alto });
        return DatosMapas.DeChat(o.Fase.Chat) is { } r ? (r.mapa, new Punto(TipoPunto.Destino, 1, nombre, r.punto.X, r.punto.Y, 0, o.Fase.Chat)) : null;
    }

    /// <summary>«grupo|evento» en inglés: no cambia aunque la wiki renumere sus fases.</summary>
    public static string ClaveSitio(Ocurrencia o) => $"{o.Grupo.Id}|{o.Fase.Nombre}";

    /// <summary>3.8: «el evento es aquí»: la próxima vez, la flecha te trae a este sitio.</summary>
    public static void Fijar(string clave, int mapa, Juego.EstadoJugador j)
    {
        Estado.Ajustes.SitiosEventos[clave] = new double[] { mapa, Math.Round(j.ContX, 1), Math.Round(j.ContY, 1), Math.Round(j.Y, 1) };
        Estado.Ajustes.Guardar();
    }

    /// <summary>La expansión que hace falta para esos eventos (como la llama la API), o null si cualquiera puede.</summary>
    internal static string? Pide(string categoria) => categoria switch
    {
        "Heart of Thorns" or "Living World Season 3" => "HeartOfThorns",
        "Path of Fire" or "Living World Season 4" or "The Icebrood Saga" => "PathOfFire",
        "End of Dragons" => "EndOfDragons", "Secrets of the Obscure" => "SecretsOfTheObscure", "Janthir Wilds" => "JanthirWilds", "Visions of Eternity" => "VisionsOfEternity",
        _ => null,
    };

    /// <summary>Los eventos que vienen (o acaban de empezar) a los que se sabe llegar y que no hiciste hoy.</summary>
    /// <param name="todos">Para la lista que abres tú: también festivales, expansiones que a lo mejor no tienes y lo que va por la mitad.</param>
    public static List<Cita> Proximas(DateTime ahora, double horas, int nivel = 80, bool todos = false)
    {
        var exp = Estado.Cuenta?.Expansiones;
        return Calendario.Proximos(ahora, horas)
            .Where(o => !Calendario.EsRelleno(o.Fase) && !Calendario.Hecho(o) && (todos || o.Grupo.Categoria is not ("Special Events" or "Public Instances")))
            // Un evento a medias ya no da tiempo: solo si lleva menos de 3 minutos
            .Where(o => o.InicioUtc > ahora || (todos ? o.EnCurso(ahora) : ahora - o.InicioUtc < TimeSpan.FromMinutes(3)))
            .Where(o => todos || Pide(o.Grupo.Categoria) is not { } p || exp is not null && exp.Length > 0 && Expansion.Tienes(p, exp))
            .OrderBy(o => o.InicioUtc)
            .Select(o => (o, s: Sitio(o))).Where(x => x.s is not null).DistinctBy(x => x.o.Clave)
            .Select(x => (x.o, x.s, m: Mapas.Buscar((uint)x.s!.Value.mapa)))
            .Where(x => x.m is not null && (todos || x.m.NivelMin <= nivel))
            .Select(x => new Cita(x.o, x.m!.Id, x.m.Nombre, x.s!.Value.punto)).ToList();
    }

    /// <summary>Te lleva hasta él con las flechas. False si no se sabe dónde es.</summary>
    public static bool Ir(Ocurrencia o) => Sitio(o) is { } s && Explorador.IniciarDestino(Calendario.Nombre(o.Fase, Estado.Ajustes.NombresEnIngles), s.mapa, s.punto, o.InicioUtc, o.FinUtc, ClaveSitio(o));

    /// <summary>«⏰ Empieza en 4 min» / «⏰ ¡Ya empezó!»: lo que dice el cuadro pequeño mientras vas.</summary>
    internal static string Reloj(DateTime inicio, DateTime ahora) => ahora >= inicio ? "⏰ ¡Ya empezó!" : $"⏰ Empieza en {Math.Max(1, (int)Math.Ceiling((inicio - ahora).TotalMinutes))} min";

    /// <summary>Qué proponer sin que lo pidas: un favorito o, si no tienes ninguno, un jefe del mundo, que empiece dentro de 4 a 9 minutos (da tiempo a llegar).</summary>
    public static Cita? ParaProponer(IEnumerable<Cita> citas, ICollection<string> favoritos, DateTime ahora) =>
        citas.Where(c => favoritos.Count > 0 ? favoritos.Contains(c.O.Clave) : EsJefe(c.O))
            .Where(c => c.O.InicioUtc - ahora is var f && f >= TimeSpan.FromMinutes(4) && f <= TimeSpan.FromMinutes(9))
            .OrderBy(c => c.O.InicioUtc).FirstOrDefault();
}
