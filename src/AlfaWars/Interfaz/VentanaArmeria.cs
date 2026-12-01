using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Interfaz;

/// <summary>
/// 2.2: tu armería legendaria (Cuenta): qué huecos cubren tus legendarias (armadura de cada peso, abalorios, mejoras y armas),
/// cuáles te faltan y qué legendarias tienes más cerca según lo que ya guardas (con sus rutas).
/// </summary>
public partial class VentanaAlfa
{
    /// <summary>Las secciones de la armería que abriste para ver cada hueco (mientras la app esté abierta).</summary>
    private readonly HashSet<string> _armeriaAbierta = new();

    /// <summary>Lo calculado de las más cercanas, por cuenta y por lo que tienes (se recalcula cuando cambia lo tuyo, y cada 30 minutos por los precios).</summary>
    private static (string firma, Task<List<Armeria.Cercania>?> t)? _cercanas;

    internal const string TituloArmeria = "ARMERÍA LEGENDARIA";

    private Border TarjetaArmeria(DatosCuenta c)
    {
        var s = new StackPanel();
        if (!(c.PermisosClave.Contains("inventories") && c.PermisosClave.Contains("unlocks")))
        {
            s.Children.Add(Linea("Tu clave no tiene los permisos «inventories» y «unlocks». Con ellos verás aquí tus legendarias, los huecos que te faltan y cuál tienes más cerca (🔑)."));
            return Tarjeta(TituloArmeria, s);
        }
        // 2.7: si la armería no se pudo leer, no se dice que no tienes legendarias (ni se proponen las que ya tienes)
        if (c.Errores.Any(e => e.StartsWith("account/legendaryarmory")))
        {
            s.Children.Add(Linea("No se pudo leer tu armería legendaria ahora mismo. Se vuelve a intentar en la próxima lectura de tu cuenta."));
            return Tarjeta(TituloArmeria, s);
        }
        int cuantas = Armeria.Cuantas(c);   // revisión 2.2: sin el aviso viejo que la API guarda como legendaria
        s.Children.Add(new TextBlock { Text = cuantas == 0 ? "Aún no tienes legendarias en la armería." : $"Tienes {Textos.N(cuantas, "legendaria", "legendarias")} en la armería.",
            FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
        s.Children.Add(new TextBlock { Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8),
            Text = "Cada legendaria de la armería sirve a todos tus personajes y cambia de estadísticas gratis: con una de cada hueco ya no necesitas más equipo para ese hueco." });
        var huecos = new StackPanel();
        var utiles = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };   // 2.8: lo que más te sirve, según tus personajes
        var cerca = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        s.Children.Add(huecos);
        s.Children.Add(utiles);
        s.Children.Add(cerca);
        huecos.Children.Add(Linea("Leyendo las legendarias que hay…"));
        _ = Personajes.Fichas.PiezasLegendarias().ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            try
            {
                if (!t.IsCompletedSuccessfully || t.Result is not { Count: > 0 } piezas)
                {
                    huecos.Children.Clear();
                    huecos.Children.Add(Linea("No se pudo leer la lista de legendarias ahora mismo (¿sin conexión?). Prueba otra vez en un rato."));
                    return;
                }
                var tuyas = Armeria.Tuyas(c);
                var grupos = Armeria.Grupos(piezas, tuyas);
                PintarHuecos(huecos, grupos, tuyas);
                PintarCercanas(cerca, c, grupos, tuyas, null);   // revisión 2.8: sin esperar a tus personajes
                _ = UsoDeTusPersonajes(c).ContinueWith(u => Dispatcher.BeginInvoke(() =>
                {
                    try
                    {
                        if (!u.IsCompletedSuccessfully || u.Result is not { } pjs) return;
                        int de80 = pjs.Count(p => p.Nivel >= 80);
                        if (de80 == 0) return;
                        var uso = Armeria.Uso(grupos, pjs);
                        // Sin el permiso «builds» (o sin armas leídas) no se sabe qué armas llevan: las armas, sin cifra (antes, «ninguno»)
                        bool armas = c.PermisosClave.Contains("builds") && pjs.Any(p => p.Armas.Count > 0);
                        if (!armas) foreach (var k in uso.Keys.Where(k => k.StartsWith("Weapon:")).ToList()) uso.Remove(k);
                        PintarUtiles(utiles, grupos, tuyas, uso, de80, armas);
                        PintarCercanas(cerca, c, grupos, tuyas, uso);
                    }
                    catch (Exception ex) { Registro.Escribir("Armería (lo que más te sirve): " + ex.Message); }
                }));
            }
            catch (Exception ex) { Registro.Escribir("Armería (tarjeta): " + ex.Message); }
        }));
        return Tarjeta(TituloArmeria, s);
    }

    private void PintarHuecos(StackPanel huecos, List<GrupoArmeria> grupos, Dictionary<int, int> tuyas)
    {
        huecos.Children.Clear();
        // Una fila por bloque: cada peso de armadura, los abalorios, las mejoras y las armas (y lo de bajo el agua, si tienes algo)
        var bloques = new List<(string clave, string nombre, string avance, bool completo, List<GrupoArmeria> grupos)>();
        foreach (var (peso, nombre) in Armeria.Pesos)
        {
            var g = grupos.Where(x => x.Seccion == Armeria.Armadura && x.Grupo.StartsWith($"Armor:{peso}:")).ToList();
            var (t, total) = Armeria.Peso(grupos, peso);
            if (total > 0) bloques.Add(("peso:" + peso, "Armadura " + nombre, $"{t}/{total} piezas", t >= total, g));
        }
        foreach (var sec in new[] { Armeria.Abalorios, Armeria.Mejoras })
        {
            var g = grupos.Where(x => x.Seccion == sec).ToList();
            var (cub, tot) = Armeria.Seccion(grupos, sec);
            if (g.Count > 0) bloques.Add((sec, sec == Armeria.Mejoras ? "Runas, sellos y reliquia" : sec, $"{cub}/{tot}", cub >= tot, g));
        }
        var armas = grupos.Where(x => x.Seccion == Armeria.Armas).ToList();
        if (armas.Count > 0) bloques.Add((Armeria.Armas, "Armas", $"{armas.Count(x => x.Tienes > 0)} de {armas.Count} tipos", armas.All(x => x.Tienes > 0), armas));
        var agua = grupos.Where(x => x.Seccion == Armeria.Acuatico).ToList();
        if (agua.Any(x => x.Tienes > 0)) bloques.Add((Armeria.Acuatico, "Bajo el agua", $"{agua.Count(x => x.Tienes > 0)} de {agua.Count}", agua.All(x => x.Tienes > 0), agua));

        foreach (var b in bloques)
        {
            var abierta = _armeriaAbierta.Contains(b.clave);
            var cab = FilaDoble((abierta ? "▾ " : "▸ ") + b.nombre, b.completo ? "✓ " + b.avance : b.avance);
            var clave = b.clave;
            huecos.Children.Add(Clic.Boton(cab, () => { if (!_armeriaAbierta.Remove(clave)) _armeriaAbierta.Add(clave); PintarHuecos(huecos, grupos, tuyas); },
                $"{b.nombre}: {(abierta ? "ocultar" : "ver")} cada hueco"));
            if (!abierta) continue;
            foreach (var g in b.grupos)
            {
                var mias = g.Piezas.Where(p => tuyas.ContainsKey(p.Id)).Select(p => p.Nombre).ToList();
                var der = g.Lleno ? "✓" + (g.Huecos > 1 ? $" {g.Cubiertos}/{g.Huecos}" : "") : g.Huecos > 1 ? $"{g.Cubiertos}/{g.Huecos}" : "falta";
                var nombreHueco = g.Seccion == Armeria.Armadura ? g.Nombre.Split(" (")[0] : g.Nombre;   // dentro de «Armadura ligera», «Cabeza» a secas
                var fila = FilaDoble(nombreHueco + (mias.Count > 0 ? " · " + string.Join(", ", mias) : ""), der);
                fila.Margin = new Thickness(14, 2, 0, 0);
                if (!g.Lleno) fila.ToolTip = "Legendarias de este hueco: " + string.Join(", ", g.Piezas.Select(p => p.Nombre));
                huecos.Children.Add(fila);
            }
        }
    }

    /// <summary>2.8: tus personajes, para saber qué huecos aprovecharían (guardado 10 minutos por cuenta).</summary>
    private static (string cuenta, DateTime cuando, Task<List<Armeria.UsoPersonaje>?> t)? _usoPjs;

    private static Task<List<Armeria.UsoPersonaje>?> UsoDeTusPersonajes(DatosCuenta c)
    {
        if (_usoPjs is { } u && u.cuenta == c.Cuenta && (!u.t.IsCompleted || (DateTime.UtcNow - u.cuando < TimeSpan.FromMinutes(10) && u.t.Result is not null))) return u.t;   // un fallo, no se guarda
        var t = Leer();
        _usoPjs = (c.Cuenta, DateTime.UtcNow, t);
        return t;

        static async Task<List<Armeria.UsoPersonaje>?> Leer()
        {
            try
            {
                var fichas = await Personajes.Fichas.Leer();
                // El tipo de cada arma (de todas sus plantillas de equipo; sin las de bajo el agua)
                var armas = fichas.SelectMany(f => f.Equipo).Where(p => p.Ranura.StartsWith("Weapon") && !p.Ranura.Contains("Aquatic")).Select(p => p.Id).Distinct();
                var obj = await Personajes.Fichas.Detalles("items", armas);
                string? Tipo(int id) => obj.TryGetValue(id, out var o) && o.TryGetProperty("details", out var d) && d.TryGetProperty("type", out var t) ? t.GetString() : null;
                return fichas.Select(f => new Armeria.UsoPersonaje(f.Profesion, f.Nivel,
                    f.Equipo.Where(p => p.Ranura.StartsWith("Weapon") && !p.Ranura.Contains("Aquatic")).Select(p => Tipo(p.Id)).OfType<string>().ToHashSet())).ToList();
            }
            catch (Exception ex) { Registro.Escribir("Armería (personajes): " + ex.Message); return null; }
        }
    }

    private void PintarUtiles(StackPanel utiles, List<GrupoArmeria> grupos, Dictionary<int, int> tuyas, Dictionary<string, int> uso, int de80, bool armas)
    {
        utiles.Children.Clear();
        var lista = Armeria.MasUtil(grupos, tuyas, uso);
        if (de80 == 0 || lista.Count == 0) return;
        utiles.Children.Add(new TextBlock { Text = "LO QUE MÁS TE SIRVE", Style = (Style)FindResource("TextoTenue"), FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 4) });
        foreach (var u in lista)
        {
            var pr = u.Nombre.StartsWith("Armadura") ? "la" : "lo";   // la armadura; el mandoble, el rifle…
            var fila = FilaDoble(u.Nombre + (u.Falta.Length > 0 ? $" · {u.Falta}" : ""), u.Personajes == de80 ? (de80 == 1 ? $"{pr} usaría tu personaje" : $"{pr} usarían tus {de80} personajes")
                : u.Personajes == 1 ? $"{pr} usaría 1 de tus {de80} personajes" : $"{pr} usarían {u.Personajes} de tus {de80} personajes");
            fila.ToolTip = "Legendarias de este hueco: " + string.Join(", ", grupos.Where(g => u.Grupos.Contains(g.Grupo)).SelectMany(g => g.Piezas).Select(p => p.Nombre).Distinct().Take(12));
            utiles.Children.Add(fila);
        }
        utiles.Children.Add(new TextBlock { Style = (Style)FindResource("TextoTenue"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0),
            Text = $"Según tus personajes de nivel 80: la armadura, por su peso; las armas, por las que llevan en sus plantillas de equipo. Los abalorios, las runas, los sellos y la reliquia sirven a {(de80 == 1 ? "tu personaje" : $"tus {de80} personajes")}."
                + (armas ? "" : " Para las armas hace falta el permiso «builds» en tu clave (🔑).") });
    }

    private void PintarCercanas(StackPanel cerca, DatosCuenta c, List<GrupoArmeria> grupos, Dictionary<int, int> tuyas, Dictionary<string, int>? uso)
    {
        cerca.Children.Clear();
        cerca.Children.Add(new TextBlock { Text = "LAS QUE TIENES MÁS CERCA", Style = (Style)FindResource("TextoTenue"), FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 4) });
        if (Estado.Catalogo is not { } cat)
        {
            cerca.Children.Add(Linea("Para saber qué legendaria tienes más cerca hace falta la enciclopedia: descárgala en Inicio."));
            return;
        }
        var candidatas = Armeria.Candidatas(grupos, tuyas);
        if (candidatas.Count == 0) { cerca.Children.Add(Linea("Tienes todos los huecos llenos. 🐺")); return; }
        var cargando = Linea("Mirando las rutas de cada legendaria con lo que ya guardas…");
        cerca.Children.Add(cargando);
        _ = Cercanas(cat, c, candidatas).ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            try
            {
                cerca.Children.Remove(cargando);
                if (!t.IsCompletedSuccessfully || t.Result is not { Count: > 0 } todas)
                {
                    cerca.Children.Add(Linea("No se pudieron calcular las rutas ahora mismo."));
                    return;
                }
                var proximas = Eventos.Calendario.Proximos(DateTime.UtcNow, 25);   // revisión 2.9: una vez, no por fila
                foreach (var x in Armeria.MasCerca(todas, 4, uso))
                {
                    var fila = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                    var botones = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    DockPanel.SetDock(botones, Dock.Right);
                    var id = x.Pieza.Id;
                    var ver = new Button { Content = "Ver ruta", Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(8, 0, 0, 0), ToolTip = "Abrir su ficha con la ruta completa" };
                    ver.Click += (_, _) => IrAComando("objeto:" + id);
                    botones.Children.Add(ver);
                    bool sigues = A.Objetivos.Contains(id);
                    var seguir = new Button { Content = sigues ? "★ La sigues" : "☆ Seguir", Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(6, 0, 0, 0),
                        ToolTip = sigues ? "Ya es uno de tus objetivos: ir a ella" : "Añadirla a tus objetivos" };
                    seguir.Click += (_, _) =>
                    {
                        if (!A.Objetivos.Contains(id)) { Estado.Seguir(id); A.ObjetivoActivo = id; A.Guardar(); Estado.Avisar(); }
                        IrAComando("objetivo:" + id);
                    };
                    botones.Children.Add(seguir);
                    fila.Children.Add(botones);
                    fila.Children.Add(new Image { Source = Imagen(x.Pieza.Icono), Width = 26, Height = 26, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Top });
                    var texto = new StackPanel();
                    var (seccion, hueco) = Armeria.Nombre(x.Pieza.Grupo);
                    texto.Children.Add(new TextBlock { Text = $"{x.Pieza.Nombre} · {hueco}", FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis,
                        ToolTip = $"La más cercana de {seccion.ToLowerInvariant()}" });
                    texto.Children.Add(new TextBlock { Text = TextoCercania(x, uso is not null && uso.TryGetValue(x.Pieza.Grupo, out var nUso) ? nUso : null), Style = (Style)FindResource("TextoTenue"), FontSize = 12, TextWrapping = TextWrapping.Wrap });
                    if (x.Bloqueos.Count > 0)
                        texto.Children.Add(new TextBlock { Text = "Se consigue jugando: " + string.Join("; ", x.Bloqueos.Take(3)) + (x.Bloqueos.Count > 3 ? $"; y {x.Bloqueos.Count - 3} más (en su ruta)" : "") + ".",
                            Style = (Style)FindResource("TextoTenue"), FontSize = 11, TextWrapping = TextWrapping.Wrap });
                    // 2.9: el próximo metaevento que da algo de lo que le falta
                    if (x.Metas is { Count: > 0 } metas && MetasDeMapa.Proximo(metas.Select(m => (new NodoRuta { Id = 0, NombreAlt = m.objeto, Necesitas = m.faltan }, m.faltan, m.fase, m.mapa)),
                            DateTime.UtcNow, TimeSpan.FromHours(24), proximas, Eventos.Calendario.Hecho) is { } pm)
                    {
                        var evento = Eventos.Calendario.Nombre(pm.o.Fase, A.NombresEnIngles);
                        var linea = new TextBlock { Style = (Style)FindResource("TextoTenue"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Cursor = System.Windows.Input.Cursors.Hand,
                            Text = $"🗺 «{evento}» ({pm.mapa}) {MetasDeMapa.Cuando(pm.o, DateTime.UtcNow)}: da {pm.nodo.Nombre}, que le falta." };
                        texto.Children.Add(Clic.Boton(linea, () => IrAComando("evento:" + evento), $"Ver «{evento}» en Eventos"));
                    }
                    fila.Children.Add(texto);
                    cerca.Children.Add(fila);
                }
                cerca.Children.Add(new TextBlock { Style = (Style)FindResource("TextoTenue"), FontSize = 11, TextWrapping = TextWrapping.Wrap,
                    Text = $"Se compararon {Textos.N(todas.Count, "legendaria", "legendarias")} de los huecos que te faltan, con lo que tienes y los precios del Bazar de ahora. Sale la más cercana de cada tipo: armadura, abalorios, mejoras y armas" + (uso is not null ? ", de las que usarían tus personajes." : ".") });
            }
            catch (Exception ex) { Registro.Escribir("Armería (cercanas): " + ex.Message); }
        }));
    }

    public static string TextoCercania(Armeria.Cercania x, int? personajes = null)
    {
        var partes = new List<string> { $"tienes el {x.Porcentaje} % de lo que pide" };
        if (personajes is int n) partes.Add(n == 0 ? "no la usaría ninguno de tus personajes de nivel 80" : n == 1 ? "la usaría 1 de tus personajes de nivel 80" : $"la usarían {n} de tus personajes de nivel 80");   // 2.8
        if (x.Oro > 0) partes.Add($"faltan ~{GeneradorRuta.Moneda(x.Oro)} en compras");
        if (x.Dias > 1) partes.Add($"al menos {x.Dias} días");
        if (x.Bloqueos.Count > 0) partes.Add(x.Bloqueos.Count == 1 ? "1 cosa que se consigue jugando" : $"{x.Bloqueos.Count} cosas que se consiguen jugando");
        return string.Join(" · ", partes);
    }

    /// <summary>
    /// La ruta de cada candidata con lo que tienes (en segundo plano: son unas 150). Si faltan precios del Bazar, se piden y se
    /// calcula otra vez. Revisión 2.2: la firma es lo que cambia el resultado (tus objetos usables, tu cartera, las candidatas y,
    /// como mucho cada 30 minutos, los precios), no la hora de la lectura de la cuenta, que cambia cada minuto. Todo en el hilo de
    /// la ventana menos el cálculo de las rutas.
    /// </summary>
    private static Task<List<Armeria.Cercania>?> Cercanas(Catalogo cat, DatosCuenta c, List<PiezaLegendaria> candidatas)
    {
        var firma = Firma(c, candidatas) + "|" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(cat);   // 2.7: otra enciclopedia, otro cálculo
        if (_cercanas is { } ya && ya.firma == firma && !ya.t.IsFaulted) return ya.t;
        // 2.7: jugando, lo tuyo cambia en cada lectura: como mucho un cálculo cada 10 minutos por cuenta (con la misma enciclopedia)
        if (_cercanas is { } ult && !ult.t.IsFaulted && ult.firma.StartsWith(c.Cuenta + "|") && ult.firma.EndsWith("|" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(cat))
            && DateTime.UtcNow - _cuandoCercanas < TimeSpan.FromMinutes(10)) return ult.t;
        _cuandoCercanas = DateTime.UtcNow;
        var tuyas = Armeria.Tuyas(c);
        var disp = Application.Current?.Dispatcher;
        var t = Task.Run(async () =>
        {
            var faltan = new HashSet<int>();
            var sinFuente = new HashSet<int>();
            var r = Calcular(cat, c, candidatas, faltan, tuyas, sinFuente);
            bool otraVez = false;
            if (faltan.Count > 0)
            {
                // Los precios se piden desde la ventana (lo ya pedido no es para varios hilos). Si ya iban de camino, se espera un poco
                bool nuevos = disp is null ? await Estado.PedirPrecios(faltan) : await disp.InvokeAsync(() => Estado.PedirPrecios(faltan)).Task.Unwrap();
                if (!nuevos) await Task.Delay(TimeSpan.FromSeconds(8));
                otraVez = true;
            }
            if (otraVez) r = Calcular(cat, c, candidatas, new HashSet<int>(), tuyas);
            // 2.5: lo que «no se sabe de dónde sale», a la wiki (vendedores y cajas), como hacen tus objetivos. Sin esperar (revisión):
            // cuando acaba, lo calculado se olvida y la tarjeta se recalcula en la siguiente vuelta, ya con lo que dijo la wiki
            if (disp is not null && sinFuente.Count > 0)
                _ = disp.InvokeAsync(async () =>
                {
                    if (!sinFuente.Any(VendedoresWiki.HaceFalta)) return;
                    await Estado.CompletarVendedores(sinFuente);
                    for (int i = 0; i < 120 && Estado.ConsultandoVendedores; i++) await Task.Delay(5000);   // si ya había una en marcha, lo nuestro va en su cola
                    // 2.7: solo si la wiki contestó algo (sin conexión, antes se recalculaba cada 20 s)
                    if (sinFuente.Any(VendedoresWiki.HaceFalta)) return;
                    if (_cercanas is { } ya && ya.firma == firma) _cercanas = null;
                });
            return (List<Armeria.Cercania>?)r;
        });
        _cercanas = (firma, t);
        var cuenta = c.Cuenta;
        _ = t.ContinueWith(x => { if (x.IsCompletedSuccessfully && x.Result is { } r) _ultimasCercanas = (cuenta, r); },
            disp is null ? TaskScheduler.Default : TaskScheduler.FromCurrentSynchronizationContext());
        return t;
    }

    /// <summary>Lo último terminado de cada cuenta: el plan lo sigue usando mientras se recalcula (antes, el aviso parpadeaba).</summary>
    private static (string cuenta, List<Armeria.Cercania> r)? _ultimasCercanas;
    private static DateTime _cuandoCercanas;

    internal static string Firma(DatosCuenta c, IEnumerable<PiezaLegendaria> candidatas)
    {
        var h = new HashCode();
        foreach (var (id, n) in c.Usables().OrderBy(x => x.Key)) { h.Add(id); h.Add(n); }
        foreach (var (id, v) in c.Cartera.OrderBy(x => x.id)) { h.Add(id); h.Add(v); }
        foreach (var p in candidatas) h.Add(p.Id);
        return $"{c.Cuenta}|{h.ToHashCode()}|{DateTime.UtcNow.Ticks / TimeSpan.FromMinutes(30).Ticks}";
    }

    /// <summary>Lo último calculado para esta cuenta (para el plan, que no espera), o null.</summary>
    internal static List<Armeria.Cercania>? CercanasYa(DatosCuenta c) =>
        _cercanas is { } ya && ya.firma.StartsWith(c.Cuenta + "|") && ya.t.IsCompletedSuccessfully && ya.t.Result is { } r ? r
        : _ultimasCercanas is { } u && u.cuenta == c.Cuenta ? u.r : null;

    /// <summary>Para el plan: calcula las más cercanas en segundo plano si cambió lo tuyo (lo mismo que hace la tarjeta).</summary>
    internal static void PrepararCercanas(DatosCuenta c)
    {
        if (Estado.Catalogo is not { } cat || !(c.PermisosClave.Contains("inventories") && c.PermisosClave.Contains("unlocks"))) return;
        if (c.Errores.Any(e => e.StartsWith("account/legendaryarmory"))) return;   // 2.7: sin tu armería, no se propone nada
        if (Application.Current?.Dispatcher is not { } disp) return;
        _ = Personajes.Fichas.PiezasLegendarias().ContinueWith(t => disp.BeginInvoke(() =>
        {
            if (!t.IsCompletedSuccessfully || t.Result is not { Count: > 0 } piezas) return;
            var tuyas = Armeria.Tuyas(c);
            var cand = Armeria.Candidatas(Armeria.Grupos(piezas, tuyas), tuyas);
            if (cand.Count > 0) _ = Cercanas(cat, c, cand);   // con la misma firma, devuelve lo que ya hay
        }), TaskScheduler.Default);
    }

    /// <summary>¿Tu cartera cubre las monedas (no oro) que piden los vendedores de la ruta? Y lo que no es de vendedor ni del Bazar, ¿lo tienes o se fabrica?</summary>
    private static bool MonedasAlcanzan(NodoRuta raiz, DatosCuenta? c)
    {
        if (c is null) return false;
        var cartera = c.Cartera.GroupBy(x => x.id).ToDictionary(g => g.Key, g => (long)g.Sum(x => x.valor));
        if (!GeneradorRuta.CosteVendedores(raiz).Where(k => k.Key != 1).All(k => cartera.GetValueOrDefault(k.Key) >= k.Value)) return false;
        // Lo demás: Bazar con precio, vendedor (ya mirado), fabricar o forjar con disciplina, abrir, o ya lo tienes
        return GeneradorRuta.Recorrer(raiz).Where(n => n != raiz && n.Faltan > 0).All(n => n.Fuente switch
        {
            Fuente.Bazar => n.Precio is > 0,
            Fuente.Vendedor => n.Venta is not null,
            Fuente.Receta or Fuente.Forja => !n.SinDisciplina,
            Fuente.Abrir => n.Hijos.Count > 0,
            Fuente.Tienes => true,
            _ when n.PorRegistrar => true,
            _ => false,
        });
    }

    internal static List<Armeria.Cercania> Calcular(Catalogo cat, DatosCuenta? c, IEnumerable<PiezaLegendaria> candidatas, HashSet<int> faltanPrecios,
        IReadOnlyDictionary<int, int>? tuyas = null, HashSet<int>? sinFuente = null)
    {
        var r = new List<Armeria.Cercania>();
        foreach (var p in candidatas)
        {
            if (!cat.PorId.ContainsKey(p.Id)) continue;
            try
            {
                var g = new GeneradorRuta(cat, c, null, Estado.Precios, ModoRuta.Barato);
                // Revisión 2.2: las copias que ya tienes en la armería son tuyas: se pide una más (antes, el segundo anillo salía «ya lo tienes»)
                var raiz = g.Generar(p.Id, (tuyas?.GetValueOrDefault(p.Id) ?? 0) + 1);
                faltanPrecios.UnionWith(g.PreciosQueFaltan);
                sinFuente?.UnionWith(GeneradorRuta.Recorrer(raiz).Where(n => n.Id > 0 && n.Faltan > 0 && n.Fuente == Fuente.Desconocida).Select(n => n.Id));
                // Sin forma conocida de hacerla (ni receta, ni forja, ni colección), no se compara
                if (raiz.Hijos.Count == 0) continue;
                var (dias, _, bloqueos) = GeneradorRuta.Plazos(raiz);
                r.Add(new Armeria.Cercania(p, Estado.Avance(raiz), GeneradorRuta.OroRestante(raiz), dias, bloqueos.Select(b => b.nombre).ToList(),
                    bloqueos.Count == 0 && dias <= 1 && GeneradorRuta.SoloConOro(raiz) || bloqueos.Count == 0 && MonedasAlcanzan(raiz, c),
                    MetasDeMapa.DeRuta(raiz).Select(m => (m.nodo.Nombre, m.faltan, m.fase, m.mapa)).ToList()));
            }
            catch (Exception ex) { Registro.Escribir($"Armería: ruta de {p.Id}: {ex.Message}"); }
        }
        return r;
    }
}
