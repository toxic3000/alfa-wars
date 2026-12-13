using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Exploracion;
using AlfaWars.Juego;

namespace AlfaWars.Interfaz;

/// <summary>3.8: lo que se mira mientras juegas: cuánto tardas, la partida, la grabación, la prueba guiada, si te atascas y qué hacer mientras esperas.</summary>
public partial class Panel
{
    private Cronometro? _cronoMem;
    private Cronometro _crono => _cronoMem ??= new(_ajustes.Tiempos);
    private readonly Grabadora _grabadora = new();
    private readonly Atasco _atasco = new();
    private readonly Velocimetro _velocimetro = new();   // 3.9
    private DateTime _partidaGuardada;
    private (DateTime partida, HashSet<string> puntos) _contados = (default, new());   // un punto al que vuelves no cuenta dos veces

    // ---------------- la partida y los tiempos ----------------

    /// <summary>En cada lectura, con o sin juego (cargando cuenta como jugando).</summary>
    private void SeguirPartida(EstadoJugador? j, bool cargando)
    {
        var ahora = DateTime.UtcNow;
        if (j is null)
        {
            if (cargando && Partidas.Actual(_ajustes) is not null) { Partidas.Jugando(_ajustes, ahora); return; }
            if (Partidas.SinJuego(_ajustes, ahora)) { _crono.Pausa(); _crono.SinViaje(); _grabadora.Parar(); AlfaWars.Estado.AvisarLuego(); }
            return;
        }
        Partidas.Jugando(_ajustes, ahora);
        // 3.9: a qué velocidad te mueves de verdad (para saber cuánto tardas en llegar) y cuándo cambias de mapa (el fin de una misión)
        if (_velocimetro.Mira(j.MapaId, j.ContX, j.ContY, j.EnCombate || j.MapaAbierto, ahora, j.Montura) is double v) Llegar.Anotar(_ajustes.Tiempos, v, j.Montura);   // 4.0: también por montura
        _crono.Mapa(j.MapaId, ahora);
        if (ahora - _partidaGuardada > TimeSpan.FromMinutes(1)) { _partidaGuardada = ahora; _ajustes.Guardar(); }
        if (Parche.Mira(_ajustes, j.Build, ahora)) _ = TrasElParche();
        // Cuánto se tarda en llegar a otro mapa y de un punto al siguiente
        if (Explorador.Mapa is not { } m || Explorador.SoloMapa(Explorador.Actual ?? new(TipoPunto.Destino, 0, "", 0, 0))) { _crono.Pausa(); _crono.SinViaje(); return; }
        if (!Mapas.Es(j.MapaId, m.Id)) { _crono.Pausa(); _crono.Viaja(m.Id, ahora); return; }
        if (_crono.Llega(m.Id, ahora)) _ajustes.Guardar();
        if (ClaveTiempo() is not null) _crono.EnRuta(RutaTiempo(m), ahora); else _crono.Pausa();
        if (Explorador.Modo == TipoRuta.Mision && Explorador.Mision is { } q && Explorador.Actual is null) _crono.EmpiezaMision(q.Id, ahora);
    }

    private static string RutaTiempo(MapaInfo m) => $"{m.Id}|{Explorador.Modo}";
    private static string? ClaveTiempo() => Explorador.Modo is TipoRuta.Todo or TipoRuta.Heroe or TipoRuta.Dominio ? "ruta:" + Explorador.Modo : null;

    /// <summary>Un punto hecho (se descubrió al llegar, lo marcaste o estuviste un rato en él).</summary>
    private void PuntoHecho(Punto p)
    {
        if (Explorador.Mapa is not { } m || _jugador is not { } j || !Mapas.Es(j.MapaId, m.Id)) return;
        var partida = Partidas.Actual(_ajustes);
        if (p.Tipo == TipoPunto.Destino)
        {
            // Lo que hiciste mientras esperabas a un evento cuenta para el mapa: lo que se descubre al llegar queda hecho
            if (_espera is { } w && Explorador.NombreDestino == w.Recado && _esperaPunto is { SeDescubreAlLlegar: true } real) { Explorador.MarcarEn(m.Id, real, true); p = real; }
            else if (Explorador.Cita is not null && Explorador.NombreDestino is { } n && partida?.Eventos.Contains(n) == false) partida.Eventos.Add(n);
            if (p.Tipo == TipoPunto.Destino) return;
        }
        if (_contados.partida != partida?.Inicio) _contados = (partida?.Inicio ?? default, new());
        if (!_contados.puntos.Add($"{m.Id}|{p.Clave}")) return;
        if (ClaveTiempo() is { } clave) _crono.Punto(RutaTiempo(m), clave, DateTime.UtcNow);
        if (partida is not null) { partida.Puntos++; if (!partida.Mapas.Contains(m.Nombre)) partida.Mapas.Add(m.Nombre); }
        _ajustes.Guardar();
    }

    /// <summary>Tras leer la cuenta: el antes y el después de la partida, y las compras del farmeo.</summary>
    private async Task CuentaLeida()
    {
        if (AlfaWars.Estado.Cuenta is not { } c) return;
        var metas = new Dictionary<string, double>();
        foreach (var id in _ajustes.Objetivos.Take(5)) if (AlfaWars.Estado.Ruta(id) is { } r) metas[r.Nombre] = AlfaWars.Estado.Avance(r);
        bool cambio = Partidas.Cuenta(_ajustes, c, metas);
        if (Objetivos.Farmeo.Actual is not null) { await Objetivos.Farmeo.LeerBazar(); cambio = true; }
        if (cambio) AlfaWars.Estado.AvisarLuego();
    }

    /// <summary>GW2 cambió de versión: se miran ya los datos nuevos y, si no los hay, se dice qué puede estar viejo.</summary>
    private async Task TrasElParche()
    {
        Registro.Escribir("GW2 se actualizó: se revisan los datos");
        if (_ajustes.DatosAlDia) { await DatosNuevos.Buscar(); _ajustes.UltimosDatos = DateTime.UtcNow; _ajustes.Guardar(); }
        await Calendario.Actualizar(forzar: true);   // 3.9: el horario de eventos también (antes esperaba hasta 7 días)
        Avisar("🔧 GW2 se actualizó. Algún dato puede estar viejo: mira cuáles en Ajustes → Salud");
    }

    // ---------------- en cada lectura, con el juego a la vista ----------------

    private void MirarJuego(EstadoJugador j, PasoGuia? paso)
    {
        var ahora = DateTime.UtcNow;
        if (_grabadora.Grabando && !_grabadora.Apuntar(j, paso, Explorador.Actual, ahora)) Avisar("■ Grabación terminada (2 horas como mucho). Está en Ajustes → Salud");
        _guia!.PuedeFijar = Explorador.EventoDestino is not null && Explorador.Modo == TipoRuta.Destino && Explorador.Mapa is { } m && Mapas.Es(j.MapaId, m.Id) && !EsCompetitivo(j);
        SeguirPrueba(j, paso);
        MirarAtasco(j, paso, ahora);
        MientrasEsperas(j, paso, ahora);
    }

    private void FijarSitio()
    {
        if (_jugador is not { } j || Explorador.EventoDestino is not { } clave || Explorador.Mapa is not { } m || !Mapas.Es(j.MapaId, m.Id)) return;
        EventosGuia.Fijar(clave, m.Id, j);
        Usos.Contar("fijar sitio de evento");
        Avisar("📍 Guardado: la próxima vez la flecha te trae justo aquí");
    }

    // ---------------- ¿Atascado? ----------------

    private void MirarAtasco(EstadoJugador j, PasoGuia? paso, DateTime ahora)
    {
        if (paso is not { Estado: EstadoGuia.Ir } || Explorador.Actual is not { } p || Explorador.Mapa is not { } m || p.Tipo == TipoPunto.Corazon) return;
        bool si = _atasco.Mira($"{m.Id}|{p.Clave}|{p.X:0}", paso.Metros, j.ContX, j.ContY, ahora, j.EnCombate || j.MapaAbierto || _menu is { IsVisible: true });
        if (!si || _ajustes.Silencio || _guia!.Preguntando) return;
        Usos.Contar("atascado");
        _grabadora.Apuntar(j, paso, p, ahora, "⚠ ¿Atascado?");
        var botones = new List<(string, string, Action)>();
        if (Atasco.OtroPuntoDeRuta(Mapas.PuntosEnCache(m.Id) ?? new(), p, Explorador.Atajo(j)) is { } otro)
            botones.Add(("⚡ Otro camino", $"Copia el código de «{otro.Nombre}», otro punto de ruta cercano", () => _guia?.AlCopiar?.Invoke(otro)));
        botones.Add(("🌐 Ver en la wiki", "Busca este punto en la wiki", () => AbrirWiki(p, m)));
        if (Explorador.Pendientes().Count > 1) botones.Add(("⏭ Al final", "Dejarlo para el final y seguir con el siguiente", () => { _crono.Pausa(); Explorador.Saltar(); }));
        botones.Add(("Ya llego", "Seguir como estaba", () => { }));
        _guia.Preguntar("¿Atascado?", paso.Altura.Length > 0 ? paso.Altura : "Llevas 2 minutos sin acercarte más. A veces se entra por otro lado.", botones, TimeSpan.FromSeconds(45));
    }

    private static void AbrirWiki(Punto p, MapaInfo m)
    {
        // Con código, la wiki en inglés encuentra el punto exacto; sin él (vistas, héroe, dominio), la página del mapa en la española
        var url = p.Chat is { } chat ? $"https://wiki.guildwars2.com/index.php?search={Uri.EscapeDataString(chat)}" : $"https://wiki-es.guildwars2.com/index.php?search={Uri.EscapeDataString(m.Nombre)}";
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception ex) { Registro.Escribir("Abrir la wiki: " + ex.Message); }
    }

    // ---------------- mientras esperas ----------------

    private sealed record EventoEsperado(string Nombre, int Mapa, Punto Punto, DateTime Empieza, DateTime Acaba, string? Clave, string Recado);
    private EventoEsperado? _espera;
    private Punto? _esperaPunto;
    private DateTime _esperaOfrecida;   // el evento (por su hora) para el que ya se ofreció algo

    private void MientrasEsperas(EstadoJugador j, PasoGuia? paso, DateTime ahora)
    {
        if (_espera is { } e)
        {
            // Empezaste otra cosa, o ya pasó: se olvida
            if (ahora >= e.Acaba || Explorador.Activo && Explorador.NombreDestino != e.Recado) { _espera = null; return; }
            double metros = Mapas.Es(j.MapaId, e.Mapa) ? Mapas.Rumbo(j, e.Punto).metros : 1000;
            bool hecho = !Explorador.Activo || Explorador.Actual is null;
            if (!Espera.Volver(metros, (e.Empieza - ahora).TotalMinutes, Llegar.Velocidad(_ajustes.Tiempos, j.Montura).metrosMinuto)) { if (!hecho) return; if ((e.Empieza - ahora).TotalMinutes > 5) return; }
            _espera = null;
            Explorador.IniciarDestino(e.Nombre, e.Mapa, e.Punto, e.Empieza, e.Acaba, e.Clave);
            Avisar($"⏰ Vuelve: {e.Nombre} empieza en {Math.Max(1, (int)Math.Ceiling((e.Empieza - ahora).TotalMinutes))} min", e.Empieza); Sonar();
            return;
        }
        if (paso?.Estado != EstadoGuia.Terminado || Explorador.Cita is not { } cita || cita.empieza <= ahora || _esperaOfrecida == cita.empieza) return;
        if (_ajustes.Silencio || Ahora.Cola.Count > 0 || j.EnCombate || _guia is null || _guia.Ofreciendo || Explorador.Mapa is not { } m || !Mapas.Es(j.MapaId, m.Id) || Explorador.Ruta.FirstOrDefault() is not { } sitio) return;
        // Los puntos de héroe y de dominio, solo si la API dice cuáles te faltan
        var pendientes = (Mapas.PuntosEnCache(m.Id) ?? new()).Where(p => !Explorador.EstaHecho(m.Id, p) && (p.Tipo is not (TipoPunto.Desafio or TipoPunto.Maestria) || Explorador.Confirmado(p.Tipo)));
        double faltan = (cita.empieza - ahora).TotalMinutes;
        if (Espera.Mejor(j, pendientes, faltan, Llegar.Velocidad(_ajustes.Tiempos, j.Montura).metrosMinuto) is not { } x) return;
        _esperaOfrecida = cita.empieza;
        var nombre = Explorador.NombreDestino ?? "El evento"; var clave = Explorador.EventoDestino;
        var recado = $"{Punto.NombreTipo(x.punto.Tipo)} mientras esperas";
        Usos.Contar("mientras esperas");
        _guia.Ofrecer($"Faltan {faltan:0} min. ¿{Punto.NombreTipo(x.punto.Tipo)} a {x.metros:0} m mientras tanto? Te aviso para volver.", () =>
        {
            _espera = new(nombre, m.Id, sitio, cita.empieza, cita.acaba, clave, recado); _esperaPunto = x.punto;
            Explorador.IniciarDestino(recado, m.Id, x.punto with { Altura = Alturas.De(m.Id, x.punto) });
        }, 25);
    }

    // ---------------- grabar ----------------

    private void EmpezarGrabacion()
    {
        try { _grabadora.Empezar(DateTime.UtcNow); Usos.Contar("grabar partida"); Avisar("⏺ Grabando por dónde vas y lo que dice la flecha (sin tu nombre ni el chat). Se queda en tu PC"); }
        catch (Exception ex) { Registro.Escribir("Grabar partida: " + ex.Message); Avisar("No se pudo empezar a grabar"); }
    }
    private void PararGrabacion() { _grabadora.Parar(); Avisar("■ Grabada. Para repetirla: Ajustes → Salud"); }

    // ---------------- prueba guiada ----------------

    private bool _probando;
    private PasoPrueba? _prueba;
    private Comprobar? _pruebaInicio;
    private readonly HashSet<string> _pruebaLuego = new();

    private void EmpezarPrueba() { _pruebaLuego.Clear(); _prueba = null; _probando = true; Usos.Contar("prueba guiada"); }
    private void DejarPrueba() { _probando = false; _prueba = null; _guia?.QuitarPregunta(); }

    private void SeguirPrueba(EstadoJugador j, PasoGuia? paso)
    {
        if (!_probando || _guia is null) return;
        var ahora = new Comprobar(j, paso, _menu is { IsVisible: true }, j.JuegoConFoco && !j.EscribiendoChat);
        if (_prueba is null)
        {
            if (PruebaGuiada.Siguiente(_ajustes, App.VersionCorta, _pruebaLuego) is not { } p)
            {
                var (bien, mal, faltan) = PruebaGuiada.Cuenta(_ajustes, App.VersionCorta);
                DejarPrueba();
                Avisar($"Prueba: {bien} bien, {mal.Count} mal" + (faltan > 0 ? $", {faltan} sin probar" : "") + ". Para mandarlo: Ajustes → Salud → «Copiar»");
                return;
            }
            _prueba = p; _pruebaInicio = ahora;
            int n = Array.IndexOf(PruebaGuiada.Pasos, p) + 1;
            _guia.Preguntar($"Prueba {n} de {PruebaGuiada.Pasos.Length}: {p.Haz}", "Tiene que pasar: " + p.Debe + (p.Auto is null ? "" : " (se marca solo)"), new (string, string, Action)[]
            {
                ("👍 Bien", "Pasa lo que tiene que pasar", () => Responder(true)), ("👎 Mal", "No pasa, o pasa otra cosa", () => Responder(false)),
                ("⏭ Luego", "Probarlo en otro momento", () => { _pruebaLuego.Add(p.Id); _prueba = null; }), ("■ Dejar", "Salir de la prueba; lo respondido se queda", DejarPrueba),
            }, TimeSpan.MaxValue);
            return;
        }
        if (_prueba.Auto is { } auto && auto(ahora, _pruebaInicio)) { _guia.QuitarPregunta(); Responder(true, solo: true); }

        void Responder(bool bien, bool solo = false)
        {
            if (_prueba is not { } p) return;
            PruebaGuiada.Responder(_ajustes, p, bien, App.VersionCorta, solo);
            if (!bien && _jugador is { } jj) { Registro.Escribir($"Prueba guiada, mal: {p.Id} ({p.Haz})"); _grabadora.Apuntar(jj, PasoGuia.Ahora(jj), Explorador.Actual, DateTime.UtcNow, "👎 Prueba: " + p.Haz); }
            if (solo) Avisar("✔ Comprobado solo");
            _prueba = null;
        }
    }
}
