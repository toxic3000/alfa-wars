using AlfaWars.Juego;

namespace AlfaWars.Exploracion;

public enum EstadoGuia { Ir, OtroMapa, Terminado }

/// <summary>
/// 3.3: lo único que enseña el cuadro pequeño del juego: adónde ir, a cuánto está y qué viene después. Nada más.
/// </summary>
public sealed record PasoGuia(EstadoGuia Estado, string Icono, TipoPunto? Tipo, string Donde, string Que, double Metros, double Angulo, string Luego, double Avance, Punto? Atajo)
{
    /// <summary>3.4: de camino a un evento, cuánto falta para que empiece («⏰ Empieza en 4 min»).</summary>
    public string Reloj { get; init; } = "";
    /// <summary>3.8: cuánto más arriba o más abajo está, si se sabe.</summary>
    public string Altura { get; init; } = "";

    /// <summary>El paso de ahora, o null si no sigues ninguna ruta.</summary>
    public static PasoGuia? Ahora(EstadoJugador? j)
    {
        if (Explorador.Mapa is not { } m) return null;
        var (hechos, total) = Explorador.CuentaRuta();
        double avance = total == 0 ? 0 : hechos / (double)total;
        var pend = Explorador.Pendientes();
        // 3.4: un evento: su cuenta atrás, y al acabar ya no tiene sentido ir
        var ahora = Explorador.Reloj();
        var reloj = "";
        if (Explorador.Cita is { } cita)
        {
            if (ahora >= cita.acaba) return new(EstadoGuia.Terminado, "✔", null, "Ya se acabó", Explorador.NombreDestino ?? "", 0, 0, "", 1, null);
            reloj = Eventos.EventosGuia.Reloj(cita.empieza, ahora);
        }
        if (pend.Count == 0)
        {
            var (donde, que) = Explorador.Modo switch
            {
                TipoRuta.Mision => ("¡Ya estás!", "Sigue la estrella verde del juego"),
                TipoRuta.Destino when Explorador.Cita is { } c => Explorador.SitioExacto ? ("¡Es aquí!", ahora < c.empieza ? "Espera por esta zona" : "Busca el círculo naranja del mapa")
                    : ("Es por aquí cerca", "Busca el círculo naranja del mapa"),   // 3.8: no decir «es aquí» donde no es
                // 3.6: farmeando, al llegar: qué hacer en el mapa
                TipoRuta.Destino when Objetivos.Farmeo.Actual is { } f && Explorador.NombreDestino?.StartsWith("Farmear ", StringComparison.Ordinal) == true
                    => ("¡A farmear!", f.opcion.Ruta.Que),
                TipoRuta.Destino => ("¡Has llegado!", Explorador.NombreDestino ?? ""),
                TipoRuta.Todo when total == 0 && Explorador.Todos.Count > 0 => ("Nada elegido", "Elige qué puntos seguir en Guías"),
                TipoRuta.Todo => ("¡Mapa explorado!", m.Nombre),
                var modo => ("¡Aquí ya no quedan!", $"{Explorador.NombreModo(modo)} · {m.Nombre}"),
            };
            return new(EstadoGuia.Terminado, "✔", null, donde, que, 0, 0, "", total == 0 ? 1 : avance, null) { Reloj = reloj };
        }
        // Dentro de la misión (una instancia que no está en el mapa): el juego ya te lleva
        if (Explorador.Modo == TipoRuta.Mision && j is not null && Mapas.EnMemoria is not null && Mapas.Buscar(j.MapaId) is null) return null;
        var p = pend[0];
        string nombre = SinNombre(p) ? Punto.NombreTipo(p.Tipo) : p.Nombre;
        if (j is null || !Mapas.Es(j.MapaId, m.Id) || Explorador.SoloMapa(p))
        {
            // 4.1.1: lo primero es el mapa: ahí está el aro dorado del punto de ruta (doble clic y viajas), sin pasar por el chat
            var viajar = DelEvento(p) ?? PuntoDeRutaDe(m.Id, p);
            return new(EstadoGuia.OtroMapa, p.Icono, p.Tipo, m.Nombre, viajar is null ? "Abre el mapa (M): te marco el camino y dónde viajar" : AbreElMapa,
                0, 0, Explorador.SoloMapa(p) ? "" : nombre + APie(viajar, p), avance, viajar) { Reloj = reloj };
        }
        var luego = pend.Count > 1 ? (SinNombre(pend[1]) ? Punto.NombreTipo(pend[1].Tipo) : pend[1].Nombre) : "";
        var (metros, ang) = Mapas.Rumbo(j, p);
        return new(EstadoGuia.Ir, p.Icono, p.Tipo, nombre, Que1(p), metros, ang, luego, avance, Explorador.Atajo(j)) { Reloj = reloj, Altura = p.Tipo == TipoPunto.Corazon || p.Tipo == TipoPunto.Destino && p.Altura is null ? "" : Alturas.Texto(j.Y, Alturas.De(m.Id, p), metros) };
    }

    /// <summary>Los que se llaman como su tipo («Punto de héroe», «Vista 3»): el nombre no dice nada que no diga el icono.</summary>
    private static bool SinNombre(Punto p) => p.Tipo is TipoPunto.Desafio or TipoPunto.Maestria or TipoPunto.Vista;

    /// <summary>Qué hacer al llegar, en pocas palabras.</summary>
    /// <summary>4.1: delante de una nota tuya (el cuadro del juego la enseña todo el camino, no solo al llegar).</summary>
    public const string MarcaNota = "✎ ";

    /// <summary>4.1.1: en otro mapa, cómo llegar sin el chat (el código copiado solo es enlace tras enviarlo).</summary>
    public const string AbreElMapa = "Mapa (M): doble clic en el aro dorado";

    /// <summary>4.1.1: «· 130 m a pie»: lo que se camina desde el punto de ruta hasta el destino (nada si no se sabe dónde está).</summary>
    public static string APie(Punto? viajar, Punto destino) =>
        viajar is { } w && (destino.X != 0 || destino.Y != 0) ? $" · {Viaje.Texto(Viaje.Distancia(w.X, w.Y, destino.X, destino.Y))} a pie" : "";

    /// <summary>4.1.1: el aviso al entrar en el mapa del destino (venías de otro).</summary>
    public static string AlLlegar(string mapa, PasoGuia p) =>
        $"📣 Ya estás en {mapa}. Sigue la flecha: {Viaje.Texto(p.Metros)} hasta {p.Donde}" + (p.Reloj.Length > 0 ? $" · {p.Reloj}" : "");

    /// <summary>4.1.1: el aviso cuando empieza el evento al que vas.</summary>
    public static string AlEmpezar(string nombre, bool llegaste) =>
        $"📣 ¡Empieza {nombre}!" + (llegaste ? " Busca el círculo naranja del mapa" : " Date prisa: sigue la guía");

    public static string Que1(Punto p) => Explorador.NotaDe(p) is { } nota ? MarcaNota + nota : p.Tipo switch   // 4.1: tu nota de esa parada
    {
        TipoPunto.PuntoRuta => "Punto de ruta: pasa por encima",
        TipoPunto.Interes => "Acércate para descubrirlo",
        TipoPunto.Vista => "Sube y pulsa F",
        TipoPunto.Corazon => "Ayuda en la zona",
        TipoPunto.Desafio => "Pulsa F y supera el reto",
        TipoPunto.Maestria => "Pulsa F para canalizarlo",
        _ => Explorador.Modo == TipoRuta.Mision ? Explorador.Mision?.Nombre ?? "Tu misión" : "Ve hasta aquí",
    };

    /// <summary>El punto de ruta que trae el evento (el que usa todo el mundo para ir).</summary>
    private static Punto? DelEvento(Punto p) => Explorador.Cita is not null && DatosMapas.DeChat(p.Chat) is { punto: { Tipo: TipoPunto.PuntoRuta } w } ? w with { Chat = p.Chat } : null;

    /// <summary>El punto de ruta del mapa más cercano al destino (para copiarlo y viajar).</summary>
    private static Punto? PuntoDeRutaDe(int mapa, Punto p) => (Mapas.PuntosEnCache(mapa) ?? new()).Where(x => x.Tipo == TipoPunto.PuntoRuta && x.Chat is not null)
        .MinBy(x => (x.X - p.X) * (x.X - p.X) + (x.Y - p.Y) * (x.Y - p.Y));
}
