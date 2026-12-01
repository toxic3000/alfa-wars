using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Interfaz;

/// <summary>
/// 1.3: lo que se olvida por aburrido y los modos que antes no salían: la rutina diaria (agentes del Pacto, residencia y tu lista que
/// se reinicia sola), tu partida de Mundo contra Mundo, tu JcJ y las pilas repartidas entre personajes y banco.
/// </summary>
public partial class VentanaAlfa
{
    // ---------------- rutina diaria (Hoy) ----------------

    /// <summary>El día de la rutina: cambia con el reinicio diario (00:00 UTC).</summary>
    internal static string DiaRutina(DateTime utc) => utc.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Si cambió el día desde la última vez, lo marcado vuelve a estar sin hacer.</summary>
    internal static bool ReiniciarRutina(Guias.Progreso a, DateTime utc)
    {
        var hoy = DiaRutina(utc);
        if (a.RutinaDia == hoy) return false;
        foreach (var t in a.Rutina) t.Hecho = false;
        a.RutinaDia = hoy;
        return true;
    }

    private string _rutinaEscrita = "";
    private bool _rutinaConFoco;

    private Border TarjetaRutina(DatosCuenta? c)
    {
        var ahora = DateTime.UtcNow;
        if (ReiniciarRutina(A, ahora)) A.Guardar();
        var s = new StackPanel();
        var dos = new RejillaAdaptable { Columnas = 2 };

        // Los agentes del Pacto de hoy
        var psna = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        psna.Children.Add(new TextBlock { Text = "AGENTES DE SUMINISTROS DEL PACTO", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 6) });
        var hoy = Psna.Hoy(ahora).ToList();
        foreach (var (agente, sitio) in hoy)
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var copiar = new Button { Content = "⧉", Padding = new Thickness(6, 0, 6, 0), ToolTip = $"Copiar {sitio.Chat} para pegarlo en el chat", VerticalAlignment = VerticalAlignment.Center };
            copiar.Click += (_, _) => PieEstado.Text = Textos.Copiar(sitio.Chat) ? $"Copiado {sitio.Chat}: pégalo en el chat del juego" : "No se pudo copiar: el portapapeles está ocupado";
            DockPanel.SetDock(copiar, Dock.Right);
            f.Children.Add(copiar);
            var t = new StackPanel();
            t.Children.Add(new TextBlock { Text = $"{sitio.Zona} · {sitio.Lugar}", TextWrapping = TextWrapping.Wrap });
            t.Children.Add(new TextBlock { Text = $"{agente.Nombre} ({agente.Region})", FontSize = 11, Foreground = (Brush)FindResource("Tenue") });
            f.Children.Add(t);
            psna.Children.Add(f);
        }
        var todos = new Button { Content = "⧉  Copiar los 6", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 0) };
        var texto = string.Join(" ", hoy.Select(x => x.sitio.Chat));
        todos.Click += (_, _) => PieEstado.Text = Textos.Copiar(texto) ? "Copiados los 6 agentes: pégalos en el chat del juego" : "No se pudo copiar: el portapapeles está ocupado";
        psna.Children.Add(todos);
        psna.Children.Add(new TextBlock { Text = $"Cambian de sitio a las {Psna.Cambio(ahora).ToLocalTime():HH:mm} (las 08:00 UTC). Cada uno vende 1 cosa al día por karma, si tienes la maestría «Gestión de la línea de suministro».",
            Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
        dos.Children.Add(psna);

        // Tu lista: alts aparcados, nodos, lo que haces cada día
        var lista = new StackPanel();
        lista.Children.Add(new TextBlock { Text = "TU RUTINA (SE REINICIA CADA DÍA)", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 6) });
        var nodos = new TextBlock { Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        lista.Children.Add(nodos);
        if (c is not null)
            _ = ClienteGw2.NodosCasa(c).ContinueWith(t => Dispatcher.BeginInvoke(() =>
            {
                if (t.IsCompletedSuccessfully && t.Result is { Count: > 0 } n)
                    nodos.Text = $"Tu residencia tiene {Textos.N(n.Count, "nodo de recolección", "nodos de recolección")}: recógelos una vez al día.";
            }));
        foreach (var r in A.Rutina.ToList())
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var borrar = new Button { Content = "✕", Padding = new Thickness(6, 0, 6, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), ToolTip = "Quitar de tu rutina" };
            System.Windows.Automation.AutomationProperties.SetName(borrar, "Quitar de tu rutina: " + r.Texto);
            borrar.Click += (_, _) =>
            {
                int i = A.Rutina.IndexOf(r);
                A.Rutina.Remove(r); A.Guardar(); PintarHoy();
                OfrecerDeshacer($"Quitado de tu rutina: «{Privacidad.Texto(r.Texto)}»", () => { A.Rutina.Insert(Math.Clamp(i, 0, A.Rutina.Count), r); A.Guardar(); PintarHoy(); });   // 1.8
            };
            DockPanel.SetDock(borrar, Dock.Right);
            f.Children.Add(borrar);
            var marca = new CheckBox { Content = Privacidad.Texto(r.Texto), IsChecked = r.Hecho, VerticalAlignment = VerticalAlignment.Center };
            marca.Click += (_, _) =>
            {
                if (ReiniciarRutina(A, DateTime.UtcNow)) { A.Guardar(); PintarHoy(); return; }   // pasó el reinicio con la tarjeta abierta
                r.Hecho = marca.IsChecked == true; A.Guardar();
            };
            f.Children.Add(marca);
            lista.Children.Add(f);
        }
        var nueva = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        // Lo que estás escribiendo sobrevive a que Hoy se repinte (como en tus pendientes)
        var caja = new TextBox { Text = _rutinaEscrita, ToolTip = "Por ejemplo: «Alt aparcado en el cofre de Gyala», «Nodos de la residencia», «Fabricar el material ascendido»" };
        System.Windows.Automation.AutomationProperties.SetName(caja, "Nueva tarea de tu rutina");
        caja.TextChanged += (_, _) => _rutinaEscrita = caja.Text;
        caja.GotKeyboardFocus += (_, _) => _rutinaConFoco = true;
        caja.LostKeyboardFocus += (_, e) => { if (e.NewFocus is not null) _rutinaConFoco = false; };
        if (_rutinaConFoco) Dispatcher.BeginInvoke(() => { caja.Focus(); caja.CaretIndex = caja.Text.Length; }, System.Windows.Threading.DispatcherPriority.Input);
        var anadir = new Button { Content = "Añadir", Margin = new Thickness(6, 0, 0, 0) };
        void Anadir()
        {
            var x = caja.Text.Trim();
            if (x.Length == 0) return;
            A.Rutina.Add(new Guias.Progreso.Pendiente { Texto = x });
            _rutinaEscrita = ""; A.Guardar(); PintarHoy();
        }
        anadir.Click += (_, _) => Anadir();
        caja.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Anadir(); };
        DockPanel.SetDock(anadir, Dock.Right);
        nueva.Children.Add(anadir);
        nueva.Children.Add(caja);
        lista.Children.Add(nueva);
        lista.Children.Add(new TextBlock { Text = "Lo aburrido que da oro: alts aparcados junto a un cofre o nodo, los nodos de la residencia… Se desmarca solo con el reinicio diario.",
            Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
        dos.Children.Add(lista);
        s.Children.Add(dos);
        return Tarjeta("RUTINA DIARIA", s);
    }

    // ---------------- Mundo contra Mundo (Hoy) ----------------

    private static readonly Dictionary<string, string> NombreColor = new() { ["red"] = "Rojo", ["blue"] = "Azul", ["green"] = "Verde" };

    private bool _eligiendoEquipo;

    private Border TarjetaMcM(DatosCuenta c)
    {
        var s = new StackPanel();
        var esperando = Linea("Consultando tu partida…");
        s.Children.Add(esperando);
        var tEquipo = ClienteGw2.Equipo(c);
        var tReasig = ClienteGw2.Reasignacion();
        _ = Task.WhenAll(tEquipo, tReasig).ContinueWith(async listo =>
        {
            int deApi = tEquipo.IsCompletedSuccessfully ? tEquipo.Result : 0;
            var reasig = tReasig.IsCompletedSuccessfully ? tReasig.Result : new();
            int elegido = await Dispatcher.InvokeAsync(() =>
            {
                // Lo elegido a mano caduca cuando se rehacen los equipos (después de elegirlo)
                if (A.EquipoMcM > 0 && A.EquipoMcMHasta is DateTime hasta && DateTime.UtcNow >= hasta) { A.EquipoMcM = 0; A.EquipoMcMHasta = null; A.Guardar(); }
                else if (A.EquipoMcM > 0 && A.EquipoMcMHasta is null)
                {
                    // Elegido con la 1.3-1.8 (o sin saber la reasignación): la regla de antes y, si ya se sabe, hasta la próxima
                    if (reasig.Values.Any(r => r > A.EquipoMcMFecha && r <= DateTime.UtcNow)) { A.EquipoMcM = 0; A.Guardar(); }
                    else if (reasig.TryGetValue(A.EquipoMcM < 12000 ? "na" : "eu", out var proxima) && proxima > DateTime.UtcNow) { A.EquipoMcMHasta = proxima; A.Guardar(); }
                }
                return A.EquipoMcM;
            });
            int equipo = deApi > 0 ? deApi : elegido;
            var partida = equipo > 0 && !_eligiendoEquipo ? await ClienteGw2.Partida(equipo) : null;
            _ = Dispatcher.BeginInvoke(() =>
            {
                try
                {
                    s.Children.Remove(esperando);
                    if (deApi > 0) _eligiendoEquipo = false;   // 1.9: si la API ya da tu equipo, manda ella
                    if (equipo <= 0 || _eligiendoEquipo) { ElegirEquipo(s, deApi > 0, reasig); return; }
                    if (partida is null) s.Children.Add(Linea($"No se pudo leer la partida de {ClienteGw2.NombreEquipo(equipo)} ahora mismo."));
                    else PintarPartida(s, partida, equipo, reasig);
                    if (deApi <= 0)
                    {
                        var cambiar = new Button { Content = "Cambiar de equipo", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
                        cambiar.Click += (_, _) => { _eligiendoEquipo = true; PintarHoy(); };
                        s.Children.Add(cambiar);
                    }
                }
                catch (Exception ex) { Registro.Escribir("McM (tarjeta): " + ex.Message); s.Children.Add(Linea("No se pudo leer tu partida de McM.")); }
            });
        }).Unwrap();
        return Tarjeta("MUNDO CONTRA MUNDO", s);
    }

    /// <summary>La API no dio tu equipo (cuenta sin asignar o sin conexión): lo eliges tú y se recuerda hasta que se rehagan los equipos.</summary>
    private void ElegirEquipo(StackPanel s, bool hayApi, Dictionary<string, DateTime> reasig)
    {
        s.Children.Add(Linea(hayApi ? "Elige tu equipo:" : "Tu cuenta no tiene equipo de McM asignado ahora (se asigna al entrar en McM). Si quieres seguir uno, elígelo y lo recuerdo hasta que se rehagan los equipos:"));
        var elegir = new ComboBox { Margin = new Thickness(0, 4, 0, 0), MaxWidth = 320, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var (id, nombre) in ClienteGw2.EquiposMcM) elegir.Items.Add(new ComboBoxItem { Content = $"{nombre} ({(id < 12000 ? "Norteamérica" : "Europa")})", Tag = id });
        elegir.SelectionChanged += (_, _) =>
        {
            if (elegir.SelectedItem is not ComboBoxItem { Tag: int id }) return;
            A.EquipoMcM = id; A.EquipoMcMFecha = DateTime.UtcNow; _eligiendoEquipo = false;
            A.EquipoMcMHasta = reasig.TryGetValue(id < 12000 ? "na" : "eu", out var r) && r > DateTime.UtcNow ? r : null;
            A.Guardar(); PintarHoy();
        };
        s.Children.Add(elegir);
        if (_eligiendoEquipo && A.EquipoMcM > 0)
        {
            // 1.9: volver atrás sin cambiar (antes no había forma de salir del desplegable)
            var cancelar = new Button { Content = "Cancelar", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
            cancelar.Click += (_, _) => { _eligiendoEquipo = false; PintarHoy(); };
            s.Children.Add(cancelar);
        }
    }

    private void PintarPartida(StackPanel s, PartidaMcM m, int equipo, Dictionary<string, DateTime> reasig)
    {
        var ahora = DateTime.UtcNow;
        s.Children.Add(new TextBlock { Text = $"{ClienteGw2.NombreEquipo(equipo)} · {NombreColor.GetValueOrDefault(m.Color, m.Color)} · vas {m.Puesto}.º de 3 esta semana",
            FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        // Escaramuzas de 2 horas desde el inicio de la partida
        var finEsc = m.Inicio.AddHours(2 * Math.Max(1, m.Escaramuza));
        if (finEsc > ahora && ahora < m.Fin)
            s.Children.Add(Linea($"Escaramuza {m.Escaramuza}: acaba en {Estado.Duracion(finEsc - ahora)} ({finEsc.ToLocalTime():HH:mm})"));
        foreach (var color in m.Victoria.OrderByDescending(v => v.Value).Select(v => v.Key))
        {
            string quien = (color == m.Color ? "▶ " : "") + (m.EquipoPorColor.GetValueOrDefault(color) is int id and > 0 ? ClienteGw2.NombreEquipo(id) : NombreColor.GetValueOrDefault(color, color));
            s.Children.Add(FilaDoble($"{quien} · escaramuza {m.PuntosEscaramuza.GetValueOrDefault(color):N0} · bajas {m.Bajas.GetValueOrDefault(color):N0} / muertes {m.Muertes.GetValueOrDefault(color):N0}",
                $"{m.Victoria.GetValueOrDefault(color):N0} PV"));
        }
        var lineas = new List<string> { $"La partida acaba el {m.Fin.ToLocalTime().ToString("dddd 'a las' HH:mm", Textos.Es)}." };
        if (reasig.TryGetValue(m.Region, out var r) && r > ahora)
            lineas.Add($"Los equipos se rehacen el {r.ToLocalTime().ToString("dddd d 'de' MMMM 'a las' HH:mm", Textos.Es)} (faltan {Estado.Duracion(r - ahora)}).");
        s.Children.Add(new TextBlock { Text = string.Join(" ", lineas) + " PV: puntos de victoria (se ganan en cada escaramuza).",
            Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
    }

    // ---------------- JcJ (Cuenta) ----------------

    private Border TarjetaJcJ(DatosCuenta c)
    {
        var s = new StackPanel();
        if (!c.PermisosClave.Contains("pvp"))
        {
            s.Children.Add(Linea("Tu clave no tiene el permiso «pvp». Si quieres ver aquí tu JcJ (rango, liga y últimas partidas), crea otra clave con ese permiso (🔑)."));
            return Tarjeta("JcJ", s);
        }
        var esperando = Linea("Consultando tu JcJ…");
        s.Children.Add(esperando);
        _ = ClienteGw2.JcJ(c).ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
          try
          {
            s.Children.Remove(esperando);
            if (!t.IsCompletedSuccessfully || t.Result is not { } j) { s.Children.Add(Linea("No se pudo leer tu JcJ ahora mismo.")); return; }
            int total = j.Victorias + j.Derrotas;
            s.Children.Add(new TextBlock { Text = $"Rango {j.Rango} · {j.Victorias:N0} victorias y {j.Derrotas:N0} derrotas" + (total > 0 ? $" ({(double)j.Victorias / total:P0})" : ""),
                FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            if (j.Liga is not null)
                s.Children.Add(Linea($"{j.Liga}" + (j.Division is not null ? $" · división {j.Division}" : "") + (j.Rating is int ra ? $" · rating {ra:N0}" : "")));
            if (j.Partidas.Count > 0)
            {
                s.Children.Add(new TextBlock { Text = "ÚLTIMAS PARTIDAS", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 8, 0, 4) });
                foreach (var p in j.Partidas.Take(10))
                {
                    string res = p.resultado switch { "Victory" => "✔ Victoria", "Defeat" => "✖ Derrota", "Desertion" => "Abandono", "Forfeit" => "Rendición", "Bye" => "Sin rival", _ => p.resultado };
                    string modo = p.modo switch { "Ranked" => "clasificatoria", "Unranked" => "sin clasificar", "None" => "partida libre", "Placeholder" => "colocación", "" => "", _ => p.modo };
                    s.Children.Add(FilaDoble($"{res} · {Profesion(p.profesion)}" + (modo.Length > 0 ? $" · {modo}" : "") + $" · {p.fin.ToLocalTime():dd/MM HH:mm}", $"{p.nuestros} – {p.suyos}"));
                }
            }
          }
          catch (Exception ex) { Registro.Escribir("JcJ (tarjeta): " + ex.Message); s.Children.Add(Linea("No se pudo enseñar tu JcJ.")); }
        }));
        return Tarjeta("JcJ", s);
    }

    private static string Profesion(string p) => p switch
    {
        "Guardian" => "Guardián", "Warrior" => "Guerrero", "Engineer" => "Ingeniero", "Ranger" => "Guardabosques", "Thief" => "Ladrón",
        "Elementalist" => "Elementalista", "Mesmer" => "Hipnotizador", "Necromancer" => "Nigromante", "Revenant" => "Retornado", _ => p,
    };

    // ---------------- pilas repartidas (Cuenta) ----------------

    /// <summary>Lo que se apila seguro (el catálogo no guarda el tamaño de pila: cajas, minis o artilugios pueden no apilarse).</summary>
    private static readonly HashSet<string> Apilables = new() { "CraftingMaterial", "Trophy", "Consumable", "UpgradeComponent" };
    /// <summary>Lo que cabe en cada hueco del almacén de materiales sin ampliarlo.</summary>
    private const int AlmacenBase = 250;

    /// <summary>
    /// Lo apilable que tienes repartido en varios sitios (personajes, banco, inventario compartido): juntarlo libera huecos. Sin lo que
    /// llevas puesto, la armería, la entrega del Bazar ni lo engarzado. De más a menos sitios.
    /// </summary>
    internal static List<(int id, List<(string lugar, int n)> lugares, bool almacen)> Repartidos(DatosCuenta c, Func<int, Objeto?> buscar)
    {
        var r = new List<(int, List<(string, int)>, bool)>();
        foreach (var (id, ls) in c.Ubicaciones)
        {
            if (buscar(id) is not { } o || !Apilables.Contains(o.Tipo)) continue;
            var sueltos = ls.Where(l => !DatosCuenta.NoSeVende(l.lugar) && l.lugar != DatosCuenta.Entrega && l.lugar != "Almacén de materiales" && l.n > 0).ToList();
            // Al almacén solo si ese material ya tiene hueco allí y no está lleno (con el almacén sin ampliar)
            bool almacen = ls.Any(l => l.lugar == "Almacén de materiales" && l.n < AlmacenBase);
            // Materiales que también están en el almacén: depositarlos los junta (aunque solo estén en un sitio). Lo repartido, solo si
            // juntarlo libera algún hueco (250 en el banco + 1 en un personaje siguen ocupando 2)
            if ((almacen && sueltos.Count >= 1) || (sueltos.Count >= 2 && Huecos(sueltos) > 0)) r.Add((id, sueltos, almacen));
        }
        return r.OrderByDescending(x => x.Item3).ThenByDescending(x => x.Item2.Count).ThenByDescending(x => x.Item2.Sum(l => l.Item2)).ToList();
    }

    /// <summary>Huecos que se liberan al juntar las pilas (de 250).</summary>
    internal static int Huecos(IEnumerable<(string lugar, int n)> lugares)
    {
        var l = lugares.ToList();
        return l.Sum(x => (x.n + 249) / 250) - (l.Sum(x => x.n) + 249) / 250;
    }

    private Border? TarjetaPilas(DatosCuenta c)
    {
        var cat = Estado.Catalogo;
        if (cat is null || c.Ubicaciones.Count == 0) return null;
        var lista = Repartidos(c, cat.Buscar);
        if (lista.Count == 0) return null;
        var s = new StackPanel();
        int deposita = lista.Count(x => x.almacen);
        s.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6),
            Text = (deposita > 0 ? $"{Textos.N(deposita, "material", "materiales")} que caben en tu almacén de materiales: «Depositar todos los materiales» en el juego los guarda. " : "")
                 + (lista.Count - deposita > 0 ? $"{Textos.N(lista.Count - deposita, "objeto repartido", "objetos repartidos")} en varios sitios: júntalos y liberas {Textos.N(lista.Where(x => !x.almacen).Sum(x => Huecos(x.lugares)), "hueco", "huecos")}." : "") });
        foreach (var (id, lugares, almacen) in lista.Take(15))
            s.Children.Add(FilaDoble($"{cat.Buscar(id)?.Nombre ?? "Objeto " + id}: " + string.Join(" · ", lugares.Select(l => $"{l.lugar} ({l.n:N0})")),
                almacen ? "al almacén" : $"libera {Huecos(lugares)}"));
        if (lista.Count > 15) s.Children.Add(Linea($"…y {lista.Count - 15} más."));
        return Tarjeta("PILAS REPARTIDAS", s);
    }
}
