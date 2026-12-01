using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using AlfaWars.Personajes;

namespace AlfaWars.Interfaz;

public sealed record PersonajeVM(Ficha Ficha, string Titulo, string Detalle, string Extra, Brush Color)
{
    public override string ToString() => $"{Titulo}, {Detalle}";
}

/// <summary>Pestaña Personajes: equipo, estadísticas, build, plantillas, oficios y comparar.</summary>
public partial class VentanaAlfa
{
    private List<Ficha> _fichas = new();
    // 0.9.17: sin estos permisos la API no da el equipo / las bolsas: no es que estén vacíos (antes «0 libres» en rojo, «No lleva nada puesto»)
    private static bool SinBuilds => Estado.Cuenta is { PermisosClave.Length: > 0 } c && !c.PermisosClave.Contains("builds");
    private static bool SinInventario => Estado.Cuenta is { SinInventario: true };
    /// <summary>
    /// 0.9.12: el nombre como se enseña, con la lista de estas fichas (pueden ser más nuevas que las de la cuenta). Antes, un personaje
    /// nuevo o renombrado, o la lista de la cuenta sin leer, enseñaban el nombre de verdad con el modo para retransmitir.
    /// </summary>
    private string Nombre(Ficha f) => Datos.Privacidad.Personaje(f.Nombre, Estado.Ajustes.OcultarCuenta,
        (Estado.Cuenta?.Personajes.Select(p => p.Nombre) ?? Enumerable.Empty<string>()).Concat(_fichas.Select(x => x.Nombre)).Distinct().ToList());
    private Ficha? _fichaPj;
    private Dictionary<int, JsonElement> _objPj = new(), _statsPj = new(), _specsPj = new(), _rasgosPj = new(), _habsPj = new(), _titulosPj = new();
    private string? _compararCon;

    private static readonly string[] OrdenRanuras =
    {
        "Helm", "Shoulders", "Coat", "Gloves", "Leggings", "Boots", "Backpack", "Amulet", "Accessory1", "Accessory2", "Ring1", "Ring2",
        "WeaponA1", "WeaponA2", "WeaponB1", "WeaponB2", "Relic", "HelmAquatic", "WeaponAquaticA", "WeaponAquaticB", "Sickle", "Axe", "Pick", "FishingRod",
    };

    private async void PjActualizar_Click(object s, RoutedEventArgs e) => await PintarPersonajes(true);

    /// <summary>Abre la pestaña Personajes en ese personaje (desde Cuenta o el panel).</summary>
    public void AbrirPersonaje(string nombre)
    {
        _compararCon = null;
        TabPersonajes.IsChecked = true;
        if (PjLista.ItemsSource is List<PersonajeVM> l) PjLista.SelectedItem = l.FirstOrDefault(v => v.Ficha.Nombre == nombre);
        else _pjPendiente = nombre;
    }
    private string? _pjPendiente;

    private async Task PintarPersonajes(bool forzar = false)
    {
        if (Estado.Cuenta is null) { PjContenido.Children.Clear(); PjContenido.Children.Add(AvisoClave("Conecta tu clave de API para ver tus personajes: equipo, atributos, build y plantillas.")); return; }
        PjResumen.Text = "Leyendo tus personajes…";
        try
        {
            _fichas = await Fichas.Leer(forzar);
            var ids = _fichas.SelectMany(f => f.Equipo.SelectMany(p => p.Mejoras.Concat(p.Infusiones).Append(p.Id))).ToList();
            _objPj = await Fichas.Detalles("items", ids);
            var prefijos = _fichas.SelectMany(f => f.Equipo).Select(p => Prefijo(p)).OfType<int>();
            _statsPj = await Fichas.Detalles("itemstats", prefijos);
            _specsPj = await Fichas.Detalles("specializations", _fichas.SelectMany(f => f.Builds.SelectMany(b => b.Especializaciones.Select(x => x.Id))));
            _rasgosPj = await Fichas.Detalles("traits", _fichas.SelectMany(f => f.Builds.SelectMany(b => b.Especializaciones.SelectMany(x => x.Rasgos))));
            _habsPj = await Fichas.Detalles("skills", _fichas.SelectMany(f => f.Builds.SelectMany(b => b.Habilidades.OfType<int>())));
            _titulosPj = await Fichas.Detalles("titles", _fichas.Where(f => f.Titulo is int).Select(f => f.Titulo!.Value));
        }
        catch (Exception ex) { PjResumen.Text = "No se pudieron leer: " + Textos.Error(ex); Api.Registro.Escribir("Personajes: " + ex.Message); return; }

        var enJuego = Estado.Jugador?.Personaje;
        var lista = _fichas.OrderByDescending(f => f.Nombre == enJuego).ThenByDescending(f => f.Horas).Select(f =>
        {
            string elite = Elite(f) is string el ? $" · {el}" : "";
            return new PersonajeVM(f, (f.Nombre == enJuego ? "📍 " : "") + Nombre(f), $"{Textos.Profesion(f.Profesion)}{elite} · nivel {f.Nivel}",
                $"{f.Horas:N0} h" + (Fichas.AtributosEquipo(f, _objPj).GetValueOrDefault("AgonyResistance") is var ag and > 0 ? $" · agonía {ag}" : "")
                    + (SinInventario ? "" : $" · {Textos.N(f.HuecosTotales - f.HuecosUsados, "hueco", "huecos")} libres")
                    + (Revisar(f) is { Count: > 0 } rv ? $" · ⚠ {RevisionEquipo.Piezas(rv)} por revisar" : "")
                    + (f.Creado != default && Cumpleanos.EsHoy(f.Creado, DateTime.UtcNow) ? " · 🎂" : ""),
                Textos.Pincel(Textos.ColorProfesion(f.Profesion)));
        }).ToList();
        var antes = (PjLista.SelectedItem as PersonajeVM)?.Ficha.Nombre ?? _pjPendiente;
        _pjPendiente = null;
        PjLista.ItemsSource = lista;
        PjResumen.Text = $"{Textos.N(lista.Count, "personaje", "personajes")} · {lista.Sum(v => v.Ficha.Horas):N0} h en total · {lista.Sum(v => v.Ficha.Muertes):N0} muertes"
            + (Fichas.DeLaCopia is DateTime dc ? $" · ⚠ la API no responde: datos del {dc:dd/MM HH:mm}" : "");
        PjLista.SelectedItem = lista.FirstOrDefault(v => v.Ficha.Nombre == antes) ?? lista.FirstOrDefault();
    }

    /// <summary>El prefijo de una pieza: el elegido (si es seleccionable) o el que trae el objeto.</summary>
    private int? Prefijo(Pieza p) => p.Prefijo ?? (_objPj.TryGetValue(p.Id, out var o) && o.TryGetProperty("details", out var d)
        && d.TryGetProperty("infix_upgrade", out var ix) && ix.TryGetProperty("id", out var id) ? id.GetInt32() : null);

    /// <summary>Especialización de élite de la build activa (si la lleva).</summary>
    private string? Elite(Ficha f) => f.BuildActiva?.Especializaciones
        .Where(x => _specsPj.TryGetValue(x.Id, out var s) && s.TryGetProperty("elite", out var e) && e.GetBoolean())
        .Select(x => Fichas.Nombre(_specsPj, x.Id)).FirstOrDefault();

    private void PjLista_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (PjLista.SelectedItem is PersonajeVM v) { _fichaPj = v.Ficha; PintarFicha(v.Ficha); }
    }

    private void PintarFicha(Ficha f)
    {
        var p = PjContenido;
        p.Children.Clear();
        var color = Textos.ColorProfesion(f.Profesion);
        var atrib = Fichas.AtributosEquipo(f, _objPj);
        var rarezas = Fichas.Rarezas(f, _objPj);

        // Cabecera
        var cab = new StackPanel();
        cab.Children.Add(new TextBlock { Text = Nombre(f) + (f.Nombre == Estado.Jugador?.Personaje ? "  📍 jugando ahora" : ""), FontSize = 22, FontWeight = FontWeights.SemiBold });
        cab.Children.Add(new TextBlock { Text = $"{Textos.Profesion(f.Profesion)}{(Elite(f) is string el ? " · " + el : "")} · {Textos.Razas.GetValueOrDefault(f.Raza, f.Raza)} · nivel {f.Nivel}", Foreground = Textos.Pincel(color), FontSize = 14 });
        var linea = new List<string>();
        if (f.Titulo is int t && Fichas.Nombre(_titulosPj, t) is { Length: > 0 } tn) linea.Add($"«{tn}»");
        linea.Add($"creado el {f.Creado:dd/MM/yyyy}");
        if (f.Creado != default) linea.Add(Cumpleanos.Texto(f.Creado.ToUniversalTime(), DateTime.UtcNow.Date));   // 2.4: el regalo; 2.7: con el día UTC, como la lista y el plan
        cab.Children.Add(new TextBlock { Text = string.Join(" · ", linea), Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 4, 0, 0) });
        var gremio = new TextBlock { Style = (Style)FindResource("TextoTenue") };
        cab.Children.Add(gremio);
        if (f.Gremio is string g) _ = Task.Run(async () => await Fichas.Gremio(g)).ContinueWith(r => Dispatcher.Invoke(() => gremio.Text = r.Result is string n && !A.OcultarCuenta ? $"Gremio: {n}" : ""));   // el gremio tampoco al retransmitir
        var borde = new Border { Style = (Style)FindResource("TarjetaAlfa"), BorderBrush = Textos.Pincel(color), BorderThickness = new Thickness(3, 0, 0, 0), Child = cab };
        p.Children.Add(borde);

        // Cifras
        // También la mano izquierda, si lleva algo (antes solo se miraba la derecha)
        string[] importantes = Fichas.Armadura.Concat(Fichas.Abalorios).Append("WeaponA1").Concat(rarezas.ContainsKey("WeaponA2") ? new[] { "WeaponA2" } : Array.Empty<string>()).ToArray();
        int asc = importantes.Count(r => rarezas.GetValueOrDefault(r) is "Ascended" or "Legendary");
        int leg = importantes.Count(r => rarezas.GetValueOrDefault(r) == "Legendary");
        var cifras = new RejillaAdaptable { Columnas = 5 };
        cifras.Children.Add(Cifra("RESISTENCIA A LA AGONÍA", SinBuilds ? "—" : atrib.GetValueOrDefault("AgonyResistance").ToString(), SinBuilds ? "falta el permiso «builds»" : f.Nivel >= 80 ? "para fractales altos hace falta 150+" : "cuenta en los fractales, a nivel 80", "#B57BFF"));
        cifras.Children.Add(Cifra("ASCENDIDO O MEJOR", $"{asc} / {importantes.Length}", leg > 0 ? Textos.N(leg, "legendaria", "legendarias") : "armadura, abalorios y arma", "#FB3E8D"));
        cifras.Children.Add(Cifra("HORAS", f.Horas.ToString("N0"), $"{f.Muertes:N0} muertes", "#62A4DA"));
        cifras.Children.Add(SinInventario ? Cifra("BOLSAS", "—", "falta el permiso «inventories»", "#8F998F")
            : Cifra("BOLSAS", (f.HuecosTotales - f.HuecosUsados == 1 ? "1 libre" : $"{f.HuecosTotales - f.HuecosUsados} libres"), $"{f.HuecosUsados} de {f.HuecosTotales} ocupados", f.HuecosTotales - f.HuecosUsados < 10 ? "#E0674B" : "#8BE04E"));
        cifras.Children.Add(Cifra("DISCIPLINAS", f.Disciplinas.Count(d => d.Activa).ToString(), string.Join(", ", f.Disciplinas.Where(d => d.Activa).Select(d => $"{Textos.Disciplinas.GetValueOrDefault(d.Nombre, d.Nombre)} {d.Nivel}")), "#E0B04B"));
        p.Children.Add(cifras);

        var dos = new RejillaAdaptable { Columnas = 2 };
        dos.Children.Add(Tarjeta(TituloEquipo(f), PanelEquipo(f)));
        var der = new StackPanel();
        der.Children.Add(Tarjeta("ATRIBUTOS", PanelAtributos(f, atrib)));
        der.Children.Add(Tarjeta("BUILD ACTIVA", PanelBuild(f)));
        dos.Children.Add(der);
        p.Children.Add(dos);
        p.Children.Add(Tarjeta("COMPARAR CON LA BUILD DE UNA GUÍA", PanelBuildGuia(f)));   // 1.4

        var tres = new RejillaAdaptable { Columnas = 2 };
        tres.Children.Add(Tarjeta("PLANTILLAS", PanelPlantillas(f)));
        if (!SinBuilds) tres.Children.Add(Tarjeta("REVISAR EL EQUIPO", PanelRevisar(f)));   // 2.4: antes «Mejorar a ascendido» (solo la rareza)
        p.Children.Add(tres);
        p.Children.Add(Tarjeta("COMPARAR CON OTRO PERSONAJE", PanelComparar(f, atrib)));
    }

    private string TituloEquipo(Ficha f)
    {
        var nombre = f.PlantillasEquipo.FirstOrDefault(t => t.tab == f.PlantillaEquipo).nombre;
        return $"EQUIPO PUESTO · PLANTILLA {f.PlantillaEquipo}" + (string.IsNullOrWhiteSpace(nombre) ? "" : $" «{nombre.ToUpperInvariant()}»");
    }

    private UIElement PanelEquipo(Ficha f)
    {
        var s = new StackPanel();
        var puesto = f.Puesto.GroupBy(x => x.Ranura).ToDictionary(g => g.Key, g => g.First());
        foreach (var ranura in OrdenRanuras.Where(puesto.ContainsKey))
        {
            var pz = puesto[ranura];
            var o = _objPj.GetValueOrDefault(pz.Id);
            string nombre = o.ValueKind == JsonValueKind.Object ? o.GetProperty("name").GetString() ?? "" : $"Objeto {pz.Id}";
            string rareza = o.ValueKind == JsonValueKind.Object ? o.GetProperty("rarity").GetString() ?? "" : "";
            var partes = new List<string> { Fichas.NombreRanura(ranura) };
            if (Prefijo(pz) is int pr && Fichas.Nombre(_statsPj, pr) is { Length: > 0 } pn) partes.Add(pn);
            partes.AddRange(pz.Mejoras.Select(m => Fichas.Nombre(_objPj, m)).Where(x => x.Length > 0));
            if (pz.Infusiones.Length > 0) partes.Add(pz.Infusiones.Length == 1 ? "1 infusión" : $"{Textos.N(pz.Infusiones.Length, "infusión", "infusiones")}");
            if (pz.Ubicacion.Contains("Legendary")) partes.Add("armería legendaria");
            var fila = new DockPanel { Margin = new Thickness(0, 0, 0, 6), Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = "Abrir su ficha" };
            var id = pz.Id;
            var img = new Image { Source = Imagen(o.ValueKind == JsonValueKind.Object && o.TryGetProperty("icon", out var ic) ? ic.GetString() ?? "" : ""), Width = 30, Height = 30, Margin = new Thickness(0, 0, 10, 0) };
            DockPanel.SetDock(img, Dock.Left);
            fila.Children.Add(img);
            var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            t.Children.Add(new TextBlock { Text = nombre, Foreground = (Brush)new ColorRareza().Convert(rareza, null!, null!, null!), TextTrimming = TextTrimming.CharacterEllipsis });
            t.Children.Add(new TextBlock { Text = string.Join(" · ", partes), FontSize = 11, Foreground = (Brush)FindResource("Tenue"), TextWrapping = TextWrapping.Wrap });   // las armas con dos sellos e infusiones no cabían
            fila.Children.Add(t);
            s.Children.Add(Clic.Boton(fila, () => AbrirFicha(id), $"{Fichas.NombreRanura(ranura)}: {nombre}. Abrir su ficha"));
        }
        if (s.Children.Count == 0) s.Children.Add(new TextBlock { Text = SinBuilds ? "Tu clave no tiene el permiso «builds»: no se puede ver su equipo ni su build." : "No lleva nada puesto.", Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap });
        return s;
    }

    private UIElement PanelAtributos(Ficha f, Dictionary<string, int> atrib)
    {
        var s = new StackPanel();
        var totales = Fichas.AtributosTotales(f, _objPj);
        var runas = Fichas.Runas(f, _objPj);
        int max = Math.Max(1, totales.Values.DefaultIfEmpty(1).Max());
        foreach (var (a, n) in totales.OrderBy(x => Array.IndexOf(OrdenAtributos, x.Key) is int i && i >= 0 ? i : 99))
        {
            int deEquipo = atrib.GetValueOrDefault(a), deRunas = runas.GetValueOrDefault(a), deBase = n - deEquipo - deRunas;
            var partes = new List<string>();
            if (deBase > 0) partes.Add($"{deBase:N0} de base");
            if (deEquipo > 0) partes.Add($"{deEquipo:N0} del equipo");
            if (deRunas > 0) partes.Add($"{deRunas:N0} de runas");
            var fila = new DockPanel { Margin = new Thickness(0, 0, 0, 5), ToolTip = string.Join(" + ", partes), Background = Brushes.Transparent };
            var valor = new TextBlock { Text = $"{n:N0}", Width = 60, TextAlignment = TextAlignment.Right };
            DockPanel.SetDock(valor, Dock.Right);
            var nombre = new TextBlock { Text = Fichas.NombreAtributo(a), Width = 150 };
            DockPanel.SetDock(nombre, Dock.Left);
            fila.Children.Add(valor); fila.Children.Add(nombre);
            fila.Children.Add(new ProgressBar { Maximum = max, Value = n, Height = 6, VerticalAlignment = VerticalAlignment.Center });
            s.Children.Add(fila);
        }
        if (f.Nivel >= 80)
        {
            var d = Fichas.Calcular(f, totales, _objPj);
            var der = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            foreach (var (t, v) in new[] { ("Crítico", $"{d.Critico:0.#} %"), ("Daño crítico", $"{d.DanoCritico:0.#} %"), ("Salud", $"{d.Salud:N0}"), ("Armadura", $"{d.Armadura:N0}"),
                                           ("Duración de condiciones", $"+{d.DuracionCondiciones:0.#} %"), ("Duración de ventajas", $"+{d.DuracionVentajas:0.#} %") })
                der.Children.Add(Chip.Crear($"{t}: {v}", "#62A4DA"));
            s.Children.Add(der);
        }
        s.Children.Add(new TextBlock { Text = (f.Nivel >= 80 ? "Como en el panel de héroe: base de nivel 80 + prefijos e infusiones de lo que lleva puesto (armadura, abalorios y arma A) + runas. " : "Prefijos, infusiones y runas de lo que lleva puesto (la base cambia con el nivel y no se suma). ")
                                            + "Sin rasgos, ventajas ni comida. Pasa el ratón por un atributo para ver de dónde sale.",
            Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap });
        return s;
    }

    private static readonly string[] OrdenAtributos = { "Power", "Precision", "Toughness", "Vitality", "Ferocity", "ConditionDamage", "Expertise", "Concentration", "HealingPower" };

    private UIElement PanelBuild(Ficha f)
    {
        var s = new StackPanel();
        var b = f.BuildActiva;
        if (b is null) { s.Children.Add(new TextBlock { Text = SinBuilds ? "Falta el permiso «builds» en tu clave." : "Sin build.", Style = (Style)FindResource("TextoTenue") }); return s; }
        s.Children.Add(new TextBlock { Text = $"Plantilla {b.Plantilla}" + (b.Nombre.Length > 0 ? $" «{b.Nombre}»" : ""), Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 6) });
        foreach (var e in b.Especializaciones)
        {
            var fila = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var img = new Image { Source = Imagen(Fichas.Icono(_specsPj, e.Id)), Width = 30, Height = 30, Margin = new Thickness(0, 0, 10, 0) };
            DockPanel.SetDock(img, Dock.Left);
            fila.Children.Add(img);
            var t = new StackPanel();
            t.Children.Add(new TextBlock { Text = Fichas.Nombre(_specsPj, e.Id), FontWeight = FontWeights.SemiBold });
            var rasgos = new WrapPanel();
            foreach (var r in e.Rasgos.Where(r => r > 0))
            {
                var rp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 10, 0), ToolTip = TextoRasgo(r) };
                rp.Children.Add(new Image { Source = Imagen(Fichas.Icono(_rasgosPj, r)), Width = 18, Height = 18, Margin = new Thickness(0, 0, 4, 0) });
                rp.Children.Add(new TextBlock { Text = Fichas.Nombre(_rasgosPj, r), FontSize = 11, Foreground = (Brush)FindResource("Tenue") });
                rasgos.Children.Add(rp);
            }
            t.Children.Add(rasgos);
            fila.Children.Add(t);
            s.Children.Add(fila);
        }
        var habs = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        string[] tipo = { "Curación", "Utilidad", "Utilidad", "Utilidad", "Élite" };
        for (int i = 0; i < b.Habilidades.Length; i++)
        {
            if (b.Habilidades[i] is not int h) continue;
            var hp = new StackPanel { Margin = new Thickness(0, 0, 8, 4), Width = 72, ToolTip = $"{tipo[Math.Min(i, 4)]}: {Fichas.Nombre(_habsPj, h)}" };
            hp.Children.Add(new Image { Source = Imagen(Fichas.Icono(_habsPj, h)), Width = 36, Height = 36 });
            hp.Children.Add(new TextBlock { Text = Fichas.Nombre(_habsPj, h), FontSize = 10, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Foreground = (Brush)FindResource("Tenue") });
            habs.Children.Add(hp);
        }
        s.Children.Add(habs);
        var copiar = new Button { Content = "⧉ Copiar la build como texto", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
        copiar.Click += (_, _) => { Textos.Copiar(TextoBuild(f, b)); PieEstado.Text = "Build copiada al portapapeles"; };
        s.Children.Add(copiar);
        return s;
    }

    private string TextoRasgo(int id) =>
        _rasgosPj.TryGetValue(id, out var r) && r.TryGetProperty("description", out var d) ? $"{Fichas.Nombre(_rasgosPj, id)}\n{d.GetString()}" : Fichas.Nombre(_rasgosPj, id);

    private string TextoBuild(Ficha f, Build b)
    {
        var sb = new StringBuilder($"{Nombre(f)} · {Textos.Profesion(f.Profesion)}{(Elite(f) is string el ? " (" + el + ")" : "")}\n");
        foreach (var e in b.Especializaciones)
            sb.Append($"{Fichas.Nombre(_specsPj, e.Id)}: {string.Join(", ", e.Rasgos.Where(r => r > 0).Select(r => Fichas.Nombre(_rasgosPj, r)))}\n");
        sb.Append("Habilidades: " + string.Join(", ", b.Habilidades.OfType<int>().Select(h => Fichas.Nombre(_habsPj, h))) + "\n");
        sb.Append("Equipo: " + string.Join(", ", f.Puesto.Select(Prefijo).OfType<int>().Select(x => Fichas.Nombre(_statsPj, x)).Where(x => x.Length > 0).GroupBy(x => x).Select(g => $"{g.Key} ×{g.Count()}")));
        return sb.ToString();
    }

    private UIElement PanelPlantillas(Ficha f)
    {
        var s = new StackPanel();
        s.Children.Add(new TextBlock { Text = "Builds", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 0, 0, 4) });
        foreach (var b in f.Builds)
            s.Children.Add(new TextBlock { Text = $"{(b.Activa ? "▶" : "·")} {b.Plantilla}. " + (b.Nombre.Length > 0 ? b.Nombre
                    : b.Especializaciones.Count == 0 ? "(vacía)" : string.Join(" / ", b.Especializaciones.Select(x => Fichas.Nombre(_specsPj, x.Id)))),
                Foreground = (Brush)FindResource(b.Activa ? "Texto" : "Tenue"), Margin = new Thickness(0, 0, 0, 3) });
        s.Children.Add(new TextBlock { Text = "Equipo", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 8, 0, 4) });
        foreach (var (tab, nombre) in f.PlantillasEquipo)
            s.Children.Add(new TextBlock { Text = $"{(tab == f.PlantillaEquipo ? "▶" : "·")} {tab}. {(string.IsNullOrWhiteSpace(nombre) ? "(sin nombre)" : nombre)} · {Textos.N(f.Equipo.Count(p => p.Plantillas.Contains(tab)), "pieza", "piezas")}",
                Foreground = (Brush)FindResource(tab == f.PlantillaEquipo ? "Texto" : "Tenue"), Margin = new Thickness(0, 0, 0, 3) });
        return s;
    }

    /// <summary>2.4: lo que mejorar en lo que lleva puesto (a nivel 80; antes no tiene sentido ascender ni infusionar).</summary>
    private List<AvisoEquipo>? Revisar(Ficha f) => SinBuilds || f.Nivel < 80 || !f.Puesto.Any() ? null : RevisionEquipo.Revisar(f.Puesto, _objPj);   // sin equipo leído, nada (antes, 13 «no llevas nada»)

    private UIElement PanelRevisar(Ficha f)
    {
        var s = new StackPanel();
        if (f.Nivel < 80) { s.Children.Add(new TextBlock { Text = "Cuando llegue a nivel 80 te digo qué mejorar de su equipo.", Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap }); return s; }
        var avisos = Revisar(f) ?? new();
        if (avisos.Count == 0) { s.Children.Add(new TextBlock { Text = "Todo en orden: ascendido o legendario, con runas, sellos e infusiones. ✔", Foreground = (Brush)FindResource("Acento"), TextWrapping = TextWrapping.Wrap }); return s; }
        s.Children.Add(new TextBlock { Text = RevisionEquipo.Resumen(avisos) + ".", FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        var iconos = new Dictionary<string, string> { [RevisionEquipo.Vacio] = "○", [RevisionEquipo.Ascender] = "▲", [RevisionEquipo.Runa] = "◆", [RevisionEquipo.Sello] = "◆", [RevisionEquipo.Infusion] = "◇" };
        foreach (var (tipo, titulo, detalle) in RevisionEquipo.Agrupar(avisos))
        {
            var tb = new TextBlock { Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap };
            tb.Inlines.Add(new System.Windows.Documents.Run($"{iconos.GetValueOrDefault(tipo, "·")} {titulo}: ") { FontWeight = FontWeights.SemiBold });
            tb.Inlines.Add(new System.Windows.Documents.Run(detalle));
            s.Children.Add(tb);
        }
        s.Children.Add(new TextBlock { Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap,
            Text = "Solo lo que lleva puesto en esta plantilla. Para una pieza ascendida, búscala en la Enciclopedia y síguela como objetivo: tendrás su ruta." });
        return s;
    }

    private UIElement PanelComparar(Ficha f, Dictionary<string, int> atrib)
    {
        var s = new StackPanel();
        var otros = _fichas.Where(x => x.Nombre != f.Nombre).Select(x => x.Nombre).ToList();
        // Antes era un desplegable vacío y sin título (y con un solo personaje no decía nada)
        if (otros.Count == 0) { s.Children.Add(new TextBlock { Text = "Solo tienes un personaje: no hay con quién comparar.", Style = (Style)FindResource("TextoTenue") }); return s; }
        s.Children.Add(new TextBlock { Text = "Elige otro personaje para comparar sus atributos con los de " + Nombre(f) + ":", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 6) });
        var combo = new ComboBox { Width = 260, HorizontalAlignment = HorizontalAlignment.Left, ItemsSource = otros };
        // Con el modo para retransmitir, la lista tampoco enseña los nombres (el valor elegido sigue siendo el de verdad)
        var texto = new FrameworkElementFactory(typeof(TextBlock));
        texto.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding { Converter = new Datos.AlPrivado() });
        combo.ItemTemplate = new DataTemplate { VisualTree = texto };
        System.Windows.Automation.AutomationProperties.SetName(combo, "Personaje con el que comparar");
        combo.SelectedItem = _compararCon;
        var resultado = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        void Pintar()
        {
            resultado.Children.Clear();
            if (combo.SelectedItem is not string otro || _fichas.FirstOrDefault(x => x.Nombre == otro) is not { } o) return;
            _compararCon = otro;
            // 0.9.17: de quién es cada número; y por debajo de 80 los atributos base no se comparan
            resultado.Children.Add(new TextBlock { Text = $"{Nombre(f)} frente a {Nombre(o)}", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
            if (f.Nivel < 80 || o.Nivel < 80) resultado.Children.Add(new TextBlock { Text = "Uno de los dos no es nivel 80: sus atributos base son otros y la diferencia sale mayor.", Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
            var b = Fichas.AtributosTotales(o, _objPj); b["AgonyResistance"] = Fichas.AtributosEquipo(o, _objPj).GetValueOrDefault("AgonyResistance");
            atrib = Fichas.AtributosTotales(f, _objPj); atrib["AgonyResistance"] = Fichas.AtributosEquipo(f, _objPj).GetValueOrDefault("AgonyResistance");
            foreach (var a in atrib.Keys.Union(b.Keys).OrderBy(x => x == "AgonyResistance" ? 0 : 1).ThenByDescending(x => atrib.GetValueOrDefault(x)))
            {
                int x1 = atrib.GetValueOrDefault(a), x2 = b.GetValueOrDefault(a), d = x1 - x2;
                resultado.Children.Add(FilaDoble($"{Fichas.NombreAtributo(a)}: {x1:N0} frente a {x2:N0}", d == 0 ? "=" : d > 0 ? $"+{d:N0}" : $"{d:N0}"));
            }
            int h1 = f.Horas, h2 = o.Horas;
            resultado.Children.Add(FilaDoble($"Horas: {h1:N0} frente a {h2:N0}", h1 - h2 >= 0 ? $"+{h1 - h2:N0}" : $"{h1 - h2:N0}"));
        }
        combo.SelectionChanged += (_, _) => Pintar();
        s.Children.Add(combo);
        s.Children.Add(resultado);
        Pintar();
        return s;
    }
}
