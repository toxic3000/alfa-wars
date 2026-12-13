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
    /// <summary>El que se enseña en Inicio y en el panel: el activo, o el primero que sigues si el activo ya no está (o no hay).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int? ObjetivoMostrado => ObjetivoActivo is int a && Objetivos.Contains(a) ? a : Objetivos.Count > 0 ? Objetivos[0] : null;
    public double Opacidad { get; set; } = 0.95;
    public bool OcultarConMapa { get; set; } = true;
    // 3.1: dentro del juego: el lobo junto a los iconos del juego (su sitio, en píxeles desde la esquina del juego) y la ruta en el mapa
    public bool LoboEnJuego { get; set; } = true;
    public double LoboX { get; set; } = -1;   // -1: el sitio por defecto, según el tamaño de la interfaz del juego
    public double LoboY { get; set; } = -1;
    public bool RutaEnJuego { get; set; } = true;
    public bool RutaEnMinimapa { get; set; } = true;
    public double RutaAjuste { get; set; } = 1.0;   // por si la escala del mapa no cuadra en algún equipo
    // 3.3: la ruta en marcha (todo el mapa, solo héroe, solo dominio, una misión…), el camino dentro del juego y la guía pequeña
    public string RutaModo { get; set; } = "Todo";
    public int? RutaMision { get; set; }
    public bool CaminoEnJuego { get; set; } = true;      // las flechas en el suelo y el faro del destino
    public bool GuiaEnJuego { get; set; } = true;        // el cuadro pequeño: adónde ir y qué sigue
    public double GuiaX { get; set; } = -1;              // su sitio, en píxeles desde la esquina del juego (-1: arriba, en el centro)
    public double GuiaY { get; set; } = -1;
    public int AhoraMinutos { get; set; } = 30;          // 3.4: «¿Qué hago ahora?»: el tiempo que tienes
    public bool ProponerEventos { get; set; } = true;    // 3.4: dentro del juego, «¿vamos a este jefe?» (como mucho una vez por hora)
    public bool InicioTodo { get; set; }                 // Inicio: «Ver todos mis datos» abierto
    // 3.5: que no moleste
    public bool Silencio { get; set; }                   // «solo cuando lo pida»: ni avisos ni propuestas dentro del juego
    public string PropuestasDia { get; set; } = "";      // el día (UTC, como el reinicio del juego) de las propuestas ignoradas
    public int PropuestasIgnoradas { get; set; }         // seguidas: con 2, no se propone nada más hasta el día siguiente
    public bool CalibrarPreguntado { get; set; }         // la primera vez con el mapa abierto, se calibra solo
    public bool AtajosTodos { get; set; }                // los 11 Ctrl+Alt; si no, solo A, O y C
    public bool LoboPresentado { get; set; }             // la primera vez en el juego, el lobo dice «haz clic aquí»
    public bool AjustesMas { get; set; }                 // Ajustes: «Más opciones» desplegado
    public HashSet<string> SinConfirmar { get; set; } = new();   // personaje|mapa|punto dados por hechos al pasar, sin confirmar
    public Dictionary<string, int> Usos { get; set; } = new();   // qué pestañas y botones usas (solo en tu PC)
    public Dictionary<string, int> IdeasElegidas { get; set; } = new();   // «¿Qué hago ahora?»: tipo → veces que lo elegiste
    public Dictionary<string, int> IdeasSaltadas { get; set; } = new();   // tipo → veces que pediste otra
    // 3.8
    public DateTime IdeasFecha { get; set; }                              // desde cuándo cuentan (cada 30 días, lo de antes pesa la mitad)
    public Dictionary<string, DateTime> IdeasNo { get; set; } = new();    // «No me interesa»: qué y desde cuándo (30 días sin proponerlo)
    public Dictionary<string, AlfaWars.Datos.Medida> Tiempos { get; set; } = new();   // lo que tardas de verdad (solo en tu PC)
    public Dictionary<string, double[]> SitiosEventos { get; set; } = new();          // «grupo|evento» → mapa, x, y, altura: los que fijaste tú
    public DateTime FarmeoDesde { get; set; }                             // cuándo empezó el farmeo que sigues (UTC)
    public DateTime FarmeoFinVuelta { get; set; }                         // cuándo acabó la última vuelta (UTC): hasta que la API lo vea, no se mide
    public int FarmeoPorVuelta { get; set; }                              // tu media por vuelta con la última lectura buena (0: aún no se sabe)
    public Dictionary<string, string> PruebaJuego { get; set; } = new();  // la prueba guiada: paso → «bien|3.8.0» o «mal|3.8.0»
    public AlfaWars.Datos.Partida? UltimaPartida { get; set; }            // el resumen de la última partida
    public uint BuildJuego { get; set; }                                  // la versión de GW2 de la última vez
    public DateTime? ParcheVisto { get; set; }                            // cuándo se vio una versión nueva de GW2 (hasta revisar los datos)
    public bool DatosAlDia { get; set; } = true;                          // descargar de GitHub los datos corregidos
    public DateTime UltimosDatos { get; set; }                            // la última vez que se miró (UTC)
    public List<AlfaWars.Exploracion.RutaMia> MisRutas { get; set; } = new();   // 3.9: rutas hechas de tus partidas grabadas
    public List<AlfaWars.Datos.Partida> Partidas { get; set; } = new();
    public DateTime? SemanaQuitada { get; set; }                               // 3.9: «✕» en «Tu semana» (vuelve a salir pasados 7 días)        // 3.9: tus partidas de las últimas semanas (para «tu semana»)
    public List<string> FlechasMal { get; set; } = new();        // 👎: «fecha|mapa|punto|metros»
    public HashSet<string> FlechasVotadas { get; set; } = new(); // rutas en las que ya se preguntó
    public string? VersionAnterior { get; set; }         // la versión que había antes de actualizar (para volver a ella)
    public bool LoboMovido33 { get; set; }               // ya se pasó al sitio nuevo el lobo de versiones anteriores
    /// <summary>3.3: si tenías el lobo guardado cerca de los iconos del juego, vuelve al sitio nuevo (una sola vez).</summary>
    public void MoverLobo33()
    {
        if (LoboMovido33) return;
        LoboMovido33 = true;
        if (LoboX is >= 0 and < 400 && LoboY < 60) LoboX = LoboY = -1;
        Guardar();
    }
    public bool LoboMovido36 { get; set; }
    /// <summary>3.6: el sitio por defecto vuelve más cerca de los iconos del juego; si lo tenías arriba (lo moviste antes), vuelve a él (una vez).</summary>
    public void MoverLobo36()
    {
        if (LoboMovido36) return;
        LoboMovido36 = true;
        if (LoboX >= 0 && LoboY < 60) LoboX = LoboY = -1;
        Guardar();
    }
    public bool LoboMovido37 { get; set; }
    /// <summary>
    /// 3.7: el sitio por defecto ya cuadra con los iconos del juego. Si lo tenías en esa misma fila, justo tras el León Negro (un
    /// empujón sin querer al pulsarlo lo guardaba), vuelve al sitio alineado (una vez). Más lejos o más abajo, lo pusiste tú: se queda.
    /// </summary>
    public void MoverLobo37()
    {
        if (LoboMovido37) return;
        LoboMovido37 = true;
        if (LoboX is >= 280 and <= 520 && LoboY is >= 0 and < 40) LoboX = LoboY = -1;
        Guardar();
    }
    public int MetaOro { get; set; } = 200;   // 3.1: tu meta de oro (Metas)
    public Dictionary<string, HashSet<int>> MapasCompletos { get; set; } = new();   // 3.1: por personaje, los mapas que dijiste tener completos
    // 3.6: el farmeo que sigues (un material de una meta en una ruta de un mapa): cuánto tenías al empezar y cuántas vueltas llevas
    public int? FarmeoObjeto { get; set; }
    public string? FarmeoRuta { get; set; }
    public int FarmeoInicio { get; set; }
    public int FarmeoFaltaban { get; set; }
    public int FarmeoVueltas { get; set; }
    public Dictionary<string, HashSet<int>> MapasIncompletos { get; set; } = new();   // 3.6: por personaje, los que dijiste que aún te falta algo (aunque tus logros digan que no)
    // 3.2: buscar versiones nuevas en GitHub al abrir (como mucho cada 6 h) y la que dijiste «ahora no»
    public bool BuscarActualizaciones { get; set; } = true;
    public DateTime UltimaBusquedaVersion { get; set; }
    public string VersionDescartada { get; set; } = "";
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
    // 0.9.1 · para quien empieza y para quien ya juega mucho
    /// <summary>Lo que elegiste en el asistente: «novato» o «veterano» (null: no se eligió, por ejemplo si ya usabas Alfa Wars antes).</summary>
    public string? Experiencia { get; set; }
    /// <summary>Si quieres las explicaciones de cada pestaña (null: según la experiencia).</summary>
    public bool? Explicaciones { get; set; }
    /// <summary>Pestañas cuya explicación ya entendiste («✕ Entendido»).</summary>
    public HashSet<string> AyudaVista { get; set; } = new();
    // 0.9.2 · para retransmitir o hacer capturas
    /// <summary>No enseñar el nombre de tu cuenta (Nombre.1234) y ocultar la clave mientras la pegas.</summary>
    public bool OcultarCuenta { get; set; }
    /// <summary>Lo último que usaste en la paleta Ctrl+K (sale primero al abrirla).</summary>
    public List<AlfaWars.Datos.Comando> PaletaRecientes { get; set; } = new();
    /// <summary>Última versión cuyas novedades viste en Inicio (null: ninguna todavía).</summary>
    public string? NovedadesVistas { get; set; }

    // 0.2.3 · rutas y objetivos
    public Dictionary<int, string> Modos { get; set; } = new();                       // objetivo → Barato/Fabricar/Comprar
    public Dictionary<int, string> Notas { get; set; } = new();                       // notas personales por objetivo
    public Dictionary<int, SortedDictionary<string, double>> Historial { get; set; } = new(); // objetivo → fecha → avance
    public Dictionary<int, DateTime> Añadidos { get; set; } = new();                  // cuándo empezaste a seguirlo
    public bool CompartirInventario { get; set; } = true;
    public string ModoPorDefecto { get; set; } = "Barato";
    public List<Logrado> Logrados { get; set; } = new();                               // 1.7: lo que conseguiste, con fechas (se queda al dejar de seguirlo)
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
    public bool FabricarConocidas { get; set; }                                        // solo recetas que tu cuenta ya conoce
    public int ReventaPorcentaje { get; set; } = 50;                                   // parte de tu oro para revender (%)

    // 0.2.9 · calidad
    public double EscalaTexto { get; set; } = 1.0;
    /// <summary>Tema de color (Ajustes → Colores) y acento elegido a mano (#RRGGBB, o null para el del tema).</summary>
    public string Tema { get; set; } = "Jauría";
    public string? AcentoPersonal { get; set; }

    // 0.3.0 · eventos
    public HashSet<string> EventosFavoritos { get; set; } = new();                    // "grupo:fase"
    /// <summary>0.9.6: el nombre (de la wiki) de cada favorito, para encontrarlo si la wiki cambia el número de su fase.</summary>
    public Dictionary<string, string> EventosFavoritosNombre { get; set; } = new();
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

    // 0.3.1
    public bool NombresEnIngles { get; set; }

    // 0.3.2
    public bool OcultarCargando { get; set; } = true;
    public bool EscalaSegunJuego { get; set; } = true;          // el panel sigue el tamaño de interfaz del juego
    public string? PerfilCompetitivo { get; set; }              // perfil que se pone solo en PvP y McM
    public bool NotificarWindows { get; set; } = true;           // avisos de eventos también como notificación de Windows
    public bool SonidoEventos { get; set; } = true;
    public bool IconoBandeja { get; set; } = true;
    public double PanelAncho { get; set; } = 360;
    public bool PanelDesvanecer { get; set; }                     // más transparente cuando el ratón no está encima
    public bool EventosArriba { get; set; }                       // la caja de eventos antes que la guía
    public bool PanelVerBoveda { get; set; } = true;
    public bool PanelVerPendientes { get; set; } = true;
    public bool PanelVerSesion { get; set; } = true;
    public List<Pendiente> Rutina { get; set; } = new();               // 1.3: tu rutina diaria (se desmarca con el reinicio)
    public string RutinaDia { get; set; } = "";
    public int EquipoMcM { get; set; }                                   // 1.3: tu equipo de McM si la API no lo da
    public DateTime EquipoMcMFecha { get; set; }
    public DateTime? EquipoMcMHasta { get; set; }                        // 1.9: hasta cuándo vale (la próxima reasignación de equipos)                         // cuándo lo elegiste (caduca al rehacerse los equipos)
    public Dictionary<string, string> BuildsGuia { get; set; } = new();  // 1.4: personaje → código de build de su guía
    public bool ArchivoObs { get; set; }                                 // 1.3: escribir obs.txt para OBS o Discord
    public Dictionary<string, string> PlanHoyNo { get; set; } = new();    // 1.6: lo quitado del plan con «Hoy no» → día (UTC)
    public int PlanMinutos { get; set; }                                   // 1.6: el tiempo que tienes para el plan (0 = sin límite)
    public bool PanelVerPlan { get; set; } = true;                         // 1.6: lo siguiente del plan en el panel del juego
    public HashSet<string> TarjetasPlegadas { get; set; } = new();          // 1.8: tarjetas que plegaste (por su título, sin las cifras)
    public List<string>? Juegas { get; set; }                                // 2.0: lo que marcaste en «¿Qué juegas?» (null: aún no)
    public bool PanelVerMapa { get; set; } = true;                 // 1.1: «en este mapa» (y los fractales del día en su vestíbulo)
    public string? PerfilActivo { get; set; }
    /// <summary>0.9.10: tu perfil de antes de entrar en PvP/McM, guardado en disco (antes solo en memoria: si cerrabas en McM se perdía).</summary>
    public PerfilPanel? PerfilAntesCompetitivo { get; set; }
    public string? PerfilActivoAntesCompetitivo { get; set; }
    public Dictionary<string, PerfilPanel> Perfiles { get; set; } = new();
    public Dictionary<string, double[]> PosicionPorPantalla { get; set; } = new();   // "ancho x alto" → [x, y]

    /// <summary>Un perfil guardado del panel (qué se ve, tamaño, ancho…).</summary>
    public sealed class PerfilPanel
    {
        public bool VerEstado { get; set; } = true;
        public bool VerObjetivo { get; set; } = true;
        public bool VerGuia { get; set; } = true;
        public bool VerEventos { get; set; } = true;
        public bool VerBoveda { get; set; } = true;
        public bool VerPendientes { get; set; } = true;
        public bool VerSesion { get; set; } = true;
        public bool VerMapa { get; set; } = true;
        public bool Compacto { get; set; }
        public bool EventosArriba { get; set; }
        public double Escala { get; set; } = 1;
        public double Ancho { get; set; } = 360;
        public double Opacidad { get; set; } = 0.95;
    }

    public PerfilPanel PerfilActual() => new()
    {
        VerEstado = PanelVerEstado, VerObjetivo = PanelVerObjetivo, VerGuia = PanelVerGuia, VerEventos = PanelVerEventos, VerBoveda = PanelVerBoveda,
        VerPendientes = PanelVerPendientes, VerSesion = PanelVerSesion, VerMapa = PanelVerMapa, Compacto = PanelCompacto, EventosArriba = EventosArriba, Escala = PanelEscala, Ancho = PanelAncho, Opacidad = Opacidad,
    };

    public void AplicarPerfil(PerfilPanel p)
    {
        PanelVerEstado = p.VerEstado; PanelVerObjetivo = p.VerObjetivo; PanelVerGuia = p.VerGuia; PanelVerEventos = p.VerEventos; PanelVerBoveda = p.VerBoveda;
        PanelVerPendientes = p.VerPendientes; PanelVerSesion = p.VerSesion; PanelVerMapa = p.VerMapa; PanelCompacto = p.Compacto; EventosArriba = p.EventosArriba;
        PanelEscala = p.Escala; PanelAncho = p.Ancho; Opacidad = p.Opacidad;
    }

    /// <summary>Perfiles de ejemplo la primera vez.</summary>
    public void PerfilesIniciales()
    {
        if (Perfiles.Count > 0) return;
        Perfiles["Completo"] = new PerfilPanel();
        Perfiles["Raid / jefes"] = new PerfilPanel { VerGuia = false, VerObjetivo = false, VerBoveda = false, VerPendientes = false, EventosArriba = true, Escala = 0.9, Ancho = 300 };
        Perfiles["Explorar"] = new PerfilPanel { VerEventos = false, VerBoveda = false, VerPendientes = false, VerSesion = false };
        Perfiles["Mínimo"] = new PerfilPanel { VerEstado = false, VerObjetivo = false, VerBoveda = false, VerPendientes = false, VerSesion = false, Compacto = true, Escala = 0.85, Ancho = 280, Opacidad = 0.8 };
    }

    public sealed class Vigilado
    {
        public int Id { get; set; }
        public int Bajo { get; set; }    // avisar si se puede comprar por menos de esto (cobre)
        public int Sobre { get; set; }   // avisar si se puede vender por más de esto (cobre)
    }                                // al conseguir el activo, activar el siguiente

    public sealed class Pendiente { public string Texto { get; set; } = ""; public bool Hecho { get; set; } }

    /// <summary>1.7: un objetivo conseguido: cuándo empezaste a seguirlo y cuándo lo conseguiste.</summary>
    public sealed class Logrado { public int Id { get; set; } public string Nombre { get; set; } = ""; public DateTime? Desde { get; set; } public DateTime Hasta { get; set; } }

    public int Cantidad(int objetivo) => Cantidades.TryGetValue(objetivo, out var n) && n > 0 ? n : 1;

    public sealed record Marca(string Guia, int Paso);

    private static string Ruta => Path.Combine(Rutas.Datos, "progreso.json");

    /// <summary>Carga tus ajustes; si el archivo está dañado, recupera la copia .bak (nunca empieza de cero sin avisar).</summary>
    public static Progreso Cargar()
    {
        // Si algo falla al cargar (permisos, disco), Alfa Wars arranca igual con lo de siempre (antes no podía ni abrirse)
        try
        {
            var p = Datos.ArchivoSeguro.Leer(Ruta, Deserializar) ?? new();
            // 0.9.14: si se perdió algún ajuste al leerlo, el archivo tal cual se guarda aparte y se avisa (antes solo iba al registro,
            // y en dos guardados también se pisaba la copia .bak)
            if (p.CamposPerdidos.Count > 0 && Datos.ArchivoSeguro.Apartar(Ruta) is { } aparte)
                lock (Datos.ArchivoSeguro.Recuperados) Datos.ArchivoSeguro.Avisos.Add($"⚠ Algunos ajustes no se pudieron leer ({string.Join(", ", p.CamposPerdidos)}): el archivo original se guardó aparte como {System.IO.Path.GetFileName(aparte)}");
            return p;
        }
        catch (Exception ex) { Api.Registro.Escribir("No se pudo cargar progreso.json: " + ex.Message); return new(); }
    }

    /// <summary>Versión del formato de este archivo (para poder migrarlo a propósito en versiones futuras).</summary>
    public int Esquema { get; set; } = 1;

    /// <summary>
    /// Lo que escriba una versión más nueva y esta no conozca se guarda tal cual: así volver a una versión anterior y luego
    /// actualizar no pierde esos ajustes.
    /// </summary>
    [System.Text.Json.Serialization.JsonExtensionData] public Dictionary<string, System.Text.Json.JsonElement>? Otros { get; set; }

    private static System.Windows.Threading.DispatcherTimer? _pendiente;
    private static Progreso? _aGuardar;

    /// <summary>
    /// Guarda tus ajustes. Con la ventana abierta, los cambios seguidos se juntan y se escriben una vez, 0,6 s después del último:
    /// antes se reescribía progreso.json entero (con tu exploración y tu historial) en cada cambio de pestaña, cada objeto elegido
    /// y cada casilla. Al cerrar Alfa Wars y antes de cada copia de seguridad se escribe lo pendiente.
    /// </summary>
    public void Guardar()
    {
        var d = System.Windows.Application.Current?.Dispatcher;
        if (d is null) { GuardarYa(); return; }
        // 0.9.17: desde otro hilo se pasa al de la ventana: guardar recorre tus ajustes y el panel los cambia a la vez (podía fallar el guardado)
        if (d.HasShutdownStarted) { GuardarYa(); return; }   // 1.0: cerrándose, ya no se puede dejar para luego
        if (!d.CheckAccess()) { d.BeginInvoke(Guardar); return; }
        _aGuardar = this;
        if (_pendiente is null)
        {
            _pendiente = new System.Windows.Threading.DispatcherTimer(TimeSpan.FromMilliseconds(600), System.Windows.Threading.DispatcherPriority.Background,
                (_, _) => GuardarPendiente(), d);
            d.ShutdownStarted += (_, _) => GuardarPendiente();
        }
        _pendiente.Stop(); _pendiente.Start();
    }

    /// <summary>Escribe ya lo que estuviera esperando (al cerrar, antes de una copia).</summary>
    public static void GuardarPendiente()
    {
        _pendiente?.Stop();
        var p = _aGuardar; _aGuardar = null;
        p?.GuardarYa();
    }

    /// <summary>Guarda de forma segura (archivo temporal + copia .bak), ahora mismo.</summary>
    public void GuardarYa()
    {
        // 0.9.14: los mapas sin nada marcado no se guardan (se creaban al mirar la lista: miles de entradas vacías)
        try
        {
            // 0.9.16: dentro del try y solo en el hilo de la ventana (el panel añade entradas a la vez, 10 veces por segundo)
            if (System.Windows.Application.Current?.Dispatcher.CheckAccess() != false)
                foreach (var vacio in Explorados.Where(x => x.Value.Count == 0).Select(x => x.Key).ToList()) Explorados.Remove(vacio);
            Datos.ArchivoSeguro.Escribir(Ruta, Serializar(this)); FalloAlGuardar = null;
        }
        catch (Exception ex)
        {
            Api.Registro.Escribir("No se pudo guardar progreso.json: " + ex.Message);
            // 0.9.14: se dice (antes solo iba al registro y podías perder una sesión entera sin enterarte)
            FalloAlGuardar = "⚠ No se pueden guardar tus ajustes: " + AlfaWars.Interfaz.Textos.Error(ex);
            AlGuardarMal?.Invoke(FalloAlGuardar);
        }
    }

    /// <summary>0.9.14: el último fallo al guardar tus ajustes (null si el último guardado fue bien).</summary>
    public static string? FalloAlGuardar { get; private set; }
    public static event Action<string>? AlGuardarMal;

    /// <summary>0.9.14: true si al cargar hubo que leer campo a campo y se perdió algún ajuste (se aparta el archivo y se avisa).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public List<string> CamposPerdidos { get; } = new();

    public static string Serializar(Progreso p) => JsonSerializer.Serialize(p, Opciones);
    /// <summary>
    /// Lee tus ajustes. Si un valor tiene una forma que no se entiende (un número donde va texto, un perfil vacío…), se lee campo a
    /// campo y solo se pierde ese valor: antes uno solo hacía que se ignorara el archivo entero y volvías a los ajustes de fábrica.
    /// </summary>
    public static Progreso? Deserializar(string texto)
    {
        try { return Limpio(JsonSerializer.Deserialize<Progreso>(texto, Opciones)); }
        catch (JsonException)
        {
            using var doc = JsonDocument.Parse(texto);   // si ni siquiera es JSON, está dañado de verdad (y se recupera la copia)
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            var p = new Progreso();
            var conocidas = typeof(Progreso).GetProperties().Where(x => x.CanWrite && x.GetIndexParameters().Length == 0).ToList();
            foreach (var prop in conocidas)
            {
                if (prop.Name == nameof(Otros) || !doc.RootElement.TryGetProperty(prop.Name, out var v)) continue;
                try { prop.SetValue(p, v.Deserialize(prop.PropertyType, Opciones)); }
                catch (Exception ex) { Api.Registro.Escribir($"progreso.json: se ignora «{prop.Name}» ({ex.Message})"); p.CamposPerdidos.Add(prop.Name); }
            }
            // 0.9.14: lo que escribió una versión más nueva se conserva también aquí (antes, por este camino, se perdía)
            foreach (var x in doc.RootElement.EnumerateObject().Where(x => conocidas.All(c => c.Name != x.Name)))
                (p.Otros ??= new())[x.Name] = x.Value.Clone();
            return Limpio(p);
        }
    }

    /// <summary>Quita lo que no puede ser null (perfiles vacíos) para que no falle más tarde.</summary>
    private static Progreso? Limpio(Progreso? p)
    {
        if (p is null) return null;
        p.Perfiles ??= new();
        foreach (var k in p.Perfiles.Where(x => x.Value is null).Select(x => x.Key).ToList()) p.Perfiles.Remove(k);
        return p;
    }

    // NaN (posición de ventana sin guardar) debe poder escribirse.
    private static readonly JsonSerializerOptions Opciones = new()
    {
        WriteIndented = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };
}

public static class Rutas
{
    /// <summary>Carpeta de datos. ALFAWARS_DATOS la cambia (lo usan las pruebas para no tocar nunca tus archivos).</summary>
    // La carpeta se crea una vez por ruta (antes se comprobaba en disco en cada uso: al guardar cada icono, cada línea del registro…).
    public static string Datos
    {
        get
        {
            var r = Environment.GetEnvironmentVariable("ALFAWARS_DATOS") is { Length: > 0 } d ? d
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlfaWars");
            if (r != _creada || !Directory.Exists(r)) { Directory.CreateDirectory(r); _creada = r; }
            return r;
        }
    }
    private static string? _creada;
    public static string GuiasUsuario => Crear(Path.Combine(Datos, "guias"));
    public static string GuiasIncluidas => Path.Combine(AppContext.BaseDirectory, "contenido");
    /// <summary>3.8: un archivo de datos: el corregido que se descargó, si es más nuevo que el de esta versión y está entero; si no, el incluido.</summary>
    public static string Contenido(string nombre) => AlfaWars.Datos.DatosNuevos.Ruta(nombre) ?? Path.Combine(GuiasIncluidas, nombre);
    private static string Crear(string r) { Directory.CreateDirectory(r); return r; }
}


