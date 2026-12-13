using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Exploracion;

namespace AlfaWars.Interfaz;

/// <summary>3.4: junta lo que hace falta para «¿Qué hago ahora?» (Inicio y el menú del lobo) y empieza lo elegido.</summary>
internal static class Ahora
{
    private static Guias.Progreso A => Estado.Ajustes;

    /// <summary>Las misiones hechas de un personaje, según la API (las pone quien las lea).</summary>
    internal static (string personaje, HashSet<int>? hechas) Misiones;

    private static int Nivel => Estado.Cuenta?.Personajes.FirstOrDefault(p => p.Nombre == Explorador.Personaje)?.Nivel ?? 80;

    internal static List<Idea> Ideas(int minutos, bool soloFlechas)
    {
        var ahora = DateTime.UtcNow;
        var j = Estado.Jugador;
        var pj = Estado.Cuenta?.Personajes.FirstOrDefault(p => p.Nombre == Explorador.Personaje);
        var mision = Misiones.personaje == Explorador.Personaje ? DatosMapas.Siguientes(Misiones.hechas, pj?.Raza, Nivel).FirstOrDefault(q => Explorador.Comienzo(q) is { } c
            && (Mapas.Buscar((uint)c.Mapa) is not { } mm || Expansion.Tienes(Expansion.De(mm), Estado.Cuenta?.Expansiones))) : null;   // 3.8: ni a expansiones que no tienes
        var rutas = new List<RutaPosible>();
        var aqui = j is null ? null : Mapas.Buscar(j.MapaId);
        foreach (var modo in new[] { TipoRuta.Heroe, TipoRuta.Dominio, TipoRuta.Todo })
        {
            // Sin saber cuáles tienes ya, mandarte a por puntos que a lo mejor hiciste no ayuda
            if (Explorador.TipoDe(modo) is { } t && !Explorador.Confirmado(t)) continue;
            if (aqui is not null && Explorador.Quedan(aqui.Id, modo).quedan is > 0 and var q) rutas.Add(new(modo, aqui, q, true));
            else if (Explorador.SiguienteMapa(modo, aqui?.Id ?? 0, Nivel) is { } s) rutas.Add(new(modo, s.mapa, s.quedan, false));
        }
        var tareas = new List<Tarea>();
        if (!soloFlechas)
        {
            var hoy = Planificador.Dia(ahora);
            tareas = PlanDeHoy.Calcular(Planificador.Datos(null, soloCalculadas: true).datos, 50).Where(t => t.Clave is null || A.PlanHoyNo.GetValueOrDefault(t.Clave) != hoy).ToList();
        }
        var (metaEventos, farmeos) = ParaTusMetas();
        var ideas = QueHago.Ideas(minutos, ahora, EventosGuia.Proximas(ahora, 1, Nivel), A.EventosFavoritos, mision,
            mision is null ? "" : Mapas.Buscar((uint)Explorador.Comienzo(mision)!.Mapa)?.Nombre ?? "", rutas, tareas, m => (VisualRuta.Icono(m), VisualRuta.Color(m)),
            A.IdeasElegidas, A.IdeasSaltadas, m => Viaje(aqui?.Id, m), A.Tiempos, A.IdeasNo,
            metaEventos, farmeos, A.Juegas, c => Hasta(c.Mapa, c.Sitio.X, c.Sitio.Y));
        // En el juego, solo lo que se hace en el juego
        return soloFlechas ? ideas.Where(i => i.ConFlechas).ToList() : ideas;
    }

    /// <summary>
    /// 3.9: lo que le falta a tus metas y se consigue jugando: los metaeventos que lo dan y los materiales que se pueden farmear. Solo
    /// con las rutas ya calculadas (calcularlas aquí, con el juego delante, tardaría).
    /// </summary>
    internal static (Dictionary<string, ParaMeta> eventos, List<FarmeoPosible> farmeos) ParaTusMetas()
    {
        var eventos = new Dictionary<string, ParaMeta>();
        var farmeos = new List<FarmeoPosible>();
        var actual = Objetivos.Farmeo.Actual;
        foreach (var id in A.Objetivos.Where(o => !A.Conseguidos.Contains(o)).Take(5))
        {
            if (!Estado.RutaEnCache(id) || Estado.Ruta(id) is not { } raiz) continue;
            foreach (var (nodo, faltan, fase, _) in MetasDeMapa.DeRuta(raiz))
                eventos.TryAdd(fase, new ParaMeta(raiz.Nombre, nodo.Nombre, faltan));
            foreach (var n in Objetivos.GeneradorRuta.Recorrer(raiz).Where(n => n != raiz && n.Faltan > 0 && !n.Reutilizado).DistinctBy(n => n.Id))
                if (farmeos.All(f => f.Objeto != n.Id) && Objetivos.Farmeo.Opciones(n.Id) is { Count: > 0 } ops)
                {
                    var o = actual?.objeto == n.Id ? actual.Value.opcion : ops[0];
                    farmeos.Add(new FarmeoPosible(n.Id, n.Nombre, o, n.Faltan, raiz.Nombre, actual?.objeto == n.Id));
                }
        }
        // El farmeo que sigues, aunque ya no esté en tus metas de ahora
        if (actual is { } f && farmeos.All(x => x.Objeto != f.objeto) && Objetivos.Farmeo.Cuenta(Estado.Cuenta) is { Faltan: > 0 } a)
            farmeos.Add(new FarmeoPosible(f.objeto, Estado.Catalogo?.Buscar(f.objeto)?.Nombre ?? "material", f.opcion, a.Faltan, "tu farmeo", true));
        return (eventos, farmeos.OrderByDescending(x => x.EnMarcha).Take(3).ToList());
    }

    /// <summary>3.8: minutos hasta un mapa: en el mismo, 1; a otro, abrir el mapa, viajar y la carga (tu media, si ya se sabe); con el juego cerrado, abrirlo también.</summary>
    internal static double Viaje(int? aqui, int mapa)
    {
        if (aqui == mapa) return 1;
        double v = Tiempos.De(A.Tiempos, "viaje", 3).min;
        return Estado.Jugador is null ? v + 3 : v;
    }

    /// <summary>3.9: minutos hasta un sitio concreto, contando lo que se anda (desde ti o desde el punto de ruta más cercano).</summary>
    internal static double Hasta(int mapa, float x, float y) =>
        Llegar.Minutos(Estado.Jugador, mapa, x, y, Mapas.PuntosEnCache(mapa), Tiempos.De(A.Tiempos, "viaje", 3).min, Llegar.Velocidad(A.Tiempos, Estado.Jugador?.Montura ?? 0).metrosMinuto);

    // ---- 3.5: aprende de lo que eliges (solo en tu PC) y el plan de una sesión
    internal static void Elegida(Idea i) { Sumar(A.IdeasElegidas, QueHago.Tipo(i)); Usos.Contar("idea: llévame"); }
    internal static void Saltada(Idea i) { Sumar(A.IdeasSaltadas, QueHago.Tipo(i)); Usos.Contar("idea: otra"); }
    /// <summary>3.8: «No me interesa»: 30 días sin proponerlo (se puede deshacer).</summary>
    internal static void NoInteresa(Idea i, bool no = true)
    {
        if (no) A.IdeasNo[QueHago.ClaveNo(i)] = DateTime.UtcNow; else A.IdeasNo.Remove(QueHago.ClaveNo(i));
        Usos.Contar("idea: no me interesa"); A.Guardar();
    }
    private static void Sumar(Dictionary<string, int> d, string k) { A.IdeasFecha = QueHago.Envejecer(A.IdeasFecha, DateTime.UtcNow, A.IdeasElegidas, A.IdeasSaltadas); d[k] = d.GetValueOrDefault(k) + 1; A.Guardar(); }

    /// <summary>Lo que queda del plan de la sesión (lo primero ya está en marcha).</summary>
    internal static readonly List<Idea> Cola = new();

    internal static async Task<bool> EmpezarPlan(List<Idea> plan)
    {
        Cola.Clear();
        if (plan.Count == 0) return false;
        Usos.Contar("plan de sesión");
        foreach (var i in plan) Sumar(A.IdeasElegidas, QueHago.Tipo(i));
        Cola.AddRange(plan.Skip(1));
        return await Empezar(plan[0], enPlan: true);
    }

    /// <summary>Al acabar algo del plan, lo siguiente (si ya no vale, el de después). Null si no queda nada.</summary>
    internal static async Task<Idea?> SiguienteDelPlan()
    {
        while (Cola.Count > 0)
        {
            var i = Cola[0]; Cola.RemoveAt(0);
            try { if (await Empezar(i, enPlan: true)) return i; } catch (Exception ex) { Registro.Escribir("Plan de sesión: " + ex.Message); }
        }
        return null;
    }

    internal static string TextoPlan(List<Idea> plan) => string.Join("  →  ", plan.Select(i => $"{i.Icono} {i.Titulo}"));

    /// <summary>Empieza lo elegido con las flechas. False si no se pudo (o no es de las que llevan flechas).</summary>
    /// <param name="enPlan">3.9: dentro de un plan, lo que va por partes se acaba al llegar a las suyas (y sigue lo siguiente).</param>
    internal static async Task<bool> Empezar(Idea i, bool enPlan = false)
    {
        Limite = null;
        bool ok;
        if (i.Evento is { } c) ok = c.O.FinUtc > DateTime.UtcNow && EventosGuia.Ir(c.O);
        else if (i.Mision is { } q) ok = Explorador.IniciarMision(q);
        else if (i.Ruta is { } r) ok = await Explorador.Iniciar(r.mapa, r.modo) == true;
        else if (i.Farmeo is { } f) ok = Objetivos.Farmeo.Actual?.objeto == f.objeto && Objetivos.Farmeo.Actual?.opcion.Ruta.Clave == f.opcion.Ruta.Clave
            ? Objetivos.Farmeo.Llevar() : Objetivos.Farmeo.Empezar(f.objeto, f.opcion, f.faltan, Estado.Cuenta);
        else return false;
        if (ok && enPlan && i.PorPartes)
            Limite = i.Ruta is not null ? new Tope("ruta", Explorador.CuentaRuta().hechos + i.Partes) : new Tope("farmeo", A.FarmeoVueltas + i.Partes);
        return ok;
    }

    /// <summary>3.9: en un plan, cuándo acaba lo que va por partes (puntos hechos de la ruta o vueltas de farmeo).</summary>
    internal sealed record Tope(string Que, int Cuantos);
    internal static Tope? Limite;

    /// <summary>¿Ya hiciste las partes que tocaban? (Si cambiaste de ruta o paraste el farmeo, se olvida.)</summary>
    internal static bool LimiteCumplido()
    {
        if (Limite is not { } l) return false;
        if (l.Que == "ruta" ? !Explorador.Activo || Explorador.TipoDe(Explorador.Modo) is TipoPunto.Destino : Objetivos.Farmeo.Actual is null) { Limite = null; return false; }
        return (l.Que == "ruta" ? Explorador.CuentaRuta().hechos : A.FarmeoVueltas) >= l.Cuantos;
    }

    /// <summary>Las misiones de tu personaje, para proponer la que sigue aunque el juego esté cerrado.</summary>
    internal static async Task LeerMisiones()
    {
        var pj = Explorador.Personaje;
        if (Misiones.personaje == pj || Estado.Cuenta is not { } c || !c.PermisosClave.Contains("progression") || !c.PermisosClave.Contains("characters") || !c.Personajes.Any(p => p.Nombre == pj)) return;
        if (await ClienteGw2.MisionesHechas(pj) is { } h) Misiones = (pj, h);
    }
}

public partial class VentanaAlfa
{
    private bool _ahoraAbierto;
    private string? _ideaClave;

    /// <summary>El botón grande «¿Qué hago ahora?» de Inicio o, abierto, la idea: un dibujo, una frase y «Llévame».</summary>
    private void PintarAhora()
    {
        InicioAhora.Children.Clear();
        PintarPartida();   // 3.8
        if (!_ahoraAbierto)
        {
            var oscuro = Textos.Pincel("#101410");
            var fila = new StackPanel
            {
                Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center,
                Children =
                {
                    new TextBlock { Text = "✦", FontSize = 32, FontFamily = new FontFamily("Segoe UI Symbol"), Foreground = oscuro, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) },
                    new StackPanel { Children =
                    {
                        new TextBlock { Text = "¿Qué hago ahora?", FontSize = 22, FontWeight = FontWeights.Bold, Foreground = oscuro },
                        new TextBlock { Text = "Dime cuánto tiempo tienes y elijo por ti", FontSize = 13, Foreground = oscuro },
                    } },
                },
            };
            var caja = new Border { Background = (Brush)FindResource("Acento"), CornerRadius = new CornerRadius(14), Padding = new Thickness(20, 14, 20, 14), Child = fila };
            var b = Clic.Boton(caja, AbrirAhora, "¿Qué hago ahora? Dime cuánto tiempo tienes y elijo por ti");
            b.Margin = new Thickness(0, 0, 12, 14);
            InicioAhora.Children.Add(b);
            return;
        }
        var ideas = Ahora.Ideas(A.AhoraMinutos, soloFlechas: false);
        var i = QueHago.Actual(ideas, _ideaClave);
        _ideaClave = i?.Clave;

        var tiempos = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var min in QueHago.Tiempos)
        {
            var t = new RadioButton { Content = min == 60 ? "1 hora" : $"{min} min", IsChecked = A.AhoraMinutos == min, GroupName = "AhoraTiempo", Style = (Style)FindResource("Pestana"), FontSize = 15, Margin = new Thickness(0, 0, 6, 0) };
            t.Click += (_, _) => { A.AhoraMinutos = min; A.Guardar(); _ideaClave = null; PintarAhora(); };
            tiempos.Children.Add(t);
        }
        var cerrar = new Button { Content = "✕", Padding = new Thickness(8, 2, 8, 2), ToolTip = "Cerrar", VerticalAlignment = VerticalAlignment.Top };
        cerrar.Click += (_, _) => { _ahoraAbierto = false; PintarAhora(); };
        DockPanel.SetDock(cerrar, Dock.Right);
        var dentro = new StackPanel { Children = { new DockPanel { Children = { cerrar, tiempos } } } };
        if (i is null)
            dentro.Children.Add(new TextBlock { Text = "No encuentro nada para ese rato: prueba con más tiempo.", FontSize = 15, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 24, 0, 18) });
        else
        {
            var color = Textos.Pincel(i.Color);
            dentro.Children.Add(new TextBlock { Text = i.Icono, FontSize = 64, Foreground = color, FontFamily = new FontFamily("Segoe UI Symbol, Segoe UI Emoji"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) });
            dentro.Children.Add(new TextBlock { Text = Privacidad.Texto(i.Titulo), FontSize = 24, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap });
            dentro.Children.Add(new TextBlock { Text = Privacidad.Texto(i.Porque), FontSize = 14, Foreground = color, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
            var tarda = new TextBlock { Text = $"unos {i.Minutos} min", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            var marca = MarcaOrigen.Crear(i.Medido ? Origen.Medido : Origen.Estimado);
            marca.ToolTip = i.Medido ? "Lo que sueles tardar, medido mientras juegas (se queda en tu PC)" : "Estimado: cuando lo hagas 3 veces, uso lo que tardas tú";
            dentro.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0), Children = { tarda, marca } });
            var ir = new Button { Content = i.ConFlechas ? "➤  Llévame" : "➤  Ver", Style = (Style)FindResource("BotonPrincipal"), FontSize = 18, Padding = new Thickness(36, 10, 36, 10) };
            ir.Click += (_, _) => HacerIdea(i);
            var otra = new Button { Content = "↻  Otra idea", FontSize = 15, Padding = new Thickness(16, 8, 16, 8), Margin = new Thickness(10, 0, 0, 0), IsEnabled = ideas.Count > 1, VerticalAlignment = VerticalAlignment.Center };
            otra.Click += (_, _) => { Ahora.Saltada(i); _ideaClave = QueHago.Siguiente(ideas, i.Clave)?.Clave; PintarAhora(); };
            dentro.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 16, 0, 2), Children = { ir, otra } });
            // 3.8: «otra» es «ahora no»; esto es «no me lo propongas»
            var no = new Button { Content = "No me interesa", FontSize = 12, Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Center, Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                ToolTip = $"No te lo vuelvo a proponer en {QueHago.DiasSinProponer} días" };
            no.Click += (_, _) =>
            {
                Ahora.NoInteresa(i); _ideaClave = null; PintarAhora();
                OfrecerDeshacer($"No te propongo esto en {QueHago.DiasSinProponer} días", () => { Ahora.NoInteresa(i, false); _ideaClave = i.Clave; PintarAhora(); });
            };
            dentro.Children.Add(no);
            // 3.5: con una hora, un plan: varias cosas seguidas y las flechas pasan solas de una a otra
            if (A.AhoraMinutos >= 60 && QueHago.Plan(ideas, A.AhoraMinutos) is { Count: >= 2 } plan)
            {
                var bp = new Button { Content = "🗺  Plan de 1 hora: " + Privacidad.Texto(Ahora.TextoPlan(plan)), Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 12, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center, ToolTip = "Al acabar cada cosa, las flechas pasan solas a la siguiente" };
                bp.Click += async (_, _) =>
                {
                    bool ok;
                    try { ok = await Ahora.EmpezarPlan(plan); } catch (Exception ex) { Registro.Escribir("Plan de sesión: " + ex.Message); ok = false; }
                    if (!ok) { PieEstado.Text = "Eso ya no se puede hacer ahora: mira otra idea."; _ideaClave = null; PintarAhora(); return; }
                    _ahoraAbierto = false; PieEstado.Text = TextoListo; PintarMosaicos();
                };
                dentro.Children.Add(bp);
            }
        }
        InicioAhora.Children.Add(new Border
        {
            Background = (Brush)FindResource("Tarjeta"), BorderBrush = i is null ? (Brush)FindResource("Borde") : Textos.Pincel(i.Color), BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(14), Padding = new Thickness(20, 14, 20, 18), Margin = new Thickness(0, 0, 12, 14), Child = dentro,
        });
    }

    private async void AbrirAhora()
    {
        _ahoraAbierto = true; _ideaClave = null;
        PintarAhora();
        try
        {
            await Mapas.Lista();
            await Ahora.LeerMisiones(); await LeerHechos();
            if (_ahoraAbierto && PagInicio.Visibility == Visibility.Visible) PintarAhora();
        }
        catch (Exception ex) { Registro.Escribir("¿Qué hago ahora?: " + ex.Message); }
    }

    private async void HacerIdea(Idea i)
    {
        Ahora.Elegida(i); Ahora.Cola.Clear();
        if (i.Accion is { } a) { IrAComando(a); return; }
        bool bien;
        try { bien = await Ahora.Empezar(i); } catch (Exception ex) { Registro.Escribir("¿Qué hago ahora?: " + ex.Message); bien = false; }
        if (!bien) { PieEstado.Text = "Eso ya no se puede hacer ahora: mira otra idea."; _ideaClave = null; PintarAhora(); return; }
        _ahoraAbierto = false;
        PieEstado.Text = TextoListo;
        PintarMosaicos();
    }

    private static string TextoListo => Estado.Jugador is null ? "➤ Listo: abre Guild Wars 2 y sigue las flechas." : "➤ Listo: vuelve al juego y sigue las flechas.";
}
