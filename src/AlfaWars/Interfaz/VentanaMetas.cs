using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Interfaz;

/// <summary>
/// 3.1: Metas (pestaña) y «Para ti» (Inicio). Recomendaciones con icono, avance y un botón: «¿Quieres completar Amanecer? Ya tienes
/// Alba», colecciones a punto de acabar, objetos de tu inventario que son un paso de algo. Y metas por tipo: hacer oro (con un plan
/// y un tiempo estimado a tu ritmo), subir de nivel y legendarias y colecciones.
/// </summary>
public partial class VentanaAlfa
{
    private (string cuenta, long fecha, List<Recomendacion> r)? _recs;
    private string _categoriaMeta = "oro";
    private PlanOro? _planOro;
    private bool _calculandoOro;
    private string? _planOroDe;

    /// <summary>Las recomendaciones de tu cuenta (guardadas hasta la siguiente lectura de la cuenta).</summary>
    private List<Recomendacion> RecomendacionesDeCuenta()
    {
        if (Estado.Cuenta is not { } c || Estado.Catalogo is not { } cat) return new();
        if (_planOroDe != c.Cuenta) { _planOro = null; _planOroDe = c.Cuenta; }   // otra cuenta: su plan no vale
        if (_recs is { } x && x.cuenta == c.Cuenta && x.fecha == c.Fecha.Ticks) return x.r;
        var r = new List<Recomendacion>();
        try
        {
            var tuyas = new HashSet<int>(Armeria.Tuyas(c).Keys);
            r.AddRange(Recomendaciones.Precursores(cat, c, tuyas));
            // La legendaria más cercana de la armería (si ya se calculó)
            if (CercanasYa(c) is { Count: > 0 } cerc && Armeria.MasCerca(cerc, 1).FirstOrDefault() is { } leg)
                r.Add(new Recomendacion("legendaria", $"¿Quieres completar «{leg.Pieza.Nombre}»?", $"Es la legendaria que tienes más cerca: ya tienes el {leg.Porcentaje} % de lo que pide.",
                    leg.Hecho, "objeto:" + leg.Pieza.Id, leg.Pieza.Icono, 25));
            r.AddRange(Recomendaciones.ColeccionesCasi(cat, c));
            r.AddRange(Recomendaciones.PasosQueTienes(cat, c));
        }
        catch (Exception ex) { Registro.Escribir("Recomendaciones: " + ex.Message); }
        _recs = (c.Cuenta, c.Fecha.Ticks, r);
        return r;
    }

    /// <summary>Una tarjeta visual de recomendación: icono, qué, por qué, avance y un botón.</summary>
    private Border TarjetaRecomendacion(Recomendacion r)
    {
        var fila = new DockPanel();
        var icono = new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top,
            Background = (Brush)FindResource("AcentoSuave"), BorderBrush = (Brush)FindResource("Borde"), BorderThickness = new Thickness(1) };
        if (r.Icono.Length > 0) icono.Child = new Image { Source = Imagen(r.Icono), Margin = new Thickness(4) };
        else icono.Child = new TextBlock { Text = r.Tipo switch { "coleccion" => "🏆", "paso" => "📦", "precursor" or "legendaria" => "⚜", _ => "✦" }, FontSize = 22,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(icono, Dock.Left);
        fila.Children.Add(icono);
        var boton = new Button { Content = r.Tipo is "precursor" or "legendaria" ? "Ver su ruta" : "Ver", Padding = new Thickness(12, 4, 12, 4), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        boton.Click += (_, _) => IrAComando(r.Accion);
        DockPanel.SetDock(boton, Dock.Right);
        fila.Children.Add(boton);
        var t = new StackPanel();
        t.Children.Add(new TextBlock { Text = r.Titulo, FontWeight = FontWeights.SemiBold, FontSize = 14, TextWrapping = TextWrapping.Wrap });
        t.Children.Add(new TextBlock { Text = r.Detalle, Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 2, 0, 0) });
        if (r.Avance is double a) t.Children.Add(new ProgressBar { Value = a, Maximum = 1, Height = 5, Margin = new Thickness(0, 6, 0, 0) });
        fila.Children.Add(t);
        var color = r.Tipo switch { "coleccion" => "#E0B04B", "paso" => "#62A4DA", _ => "#B57BFF" };
        return new Border { Style = (Style)FindResource("TarjetaAlfa"), BorderBrush = Textos.Pincel(color), BorderThickness = new Thickness(3, 0, 0, 0), Child = fila };
    }

    // ---------------- «Para ti» (Inicio) ----------------

    private void PintarParaTi()
    {
        InicioParaTi.Children.Clear();
        var recs = RecomendacionesDeCuenta();
        // Una de cada tipo primero (la mezcla es más útil que cuatro del mismo), hasta 4
        var elegidas = recs.GroupBy(r => r.Tipo).Select(g => g.First()).Concat(recs).Distinct().Take(4).ToList();
        InicioParaTiTitulo.Visibility = elegidas.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var r in elegidas) InicioParaTi.Children.Add(TarjetaRecomendacion(r));
    }

    // ---------------- la pestaña Metas ----------------

    private void PintarMetas()
    {
        MetasContenido.Children.Clear();
        var c = Estado.Cuenta;
        // Las categorías, como botones grandes con icono
        var cats = new RejillaAdaptable { Columnas = 3 };
        foreach (var (clave, icono, titulo, sub) in new[]
        {
            ("oro", "◉", "Hacer oro", "Ponte una meta y te digo de dónde sacarlo y cuánto tardas"),
            ("nivel", "⬆", "Subir de nivel", "Tus personajes por subir y lo que ya tienes para subirlos"),
            ("legendarias", "⚜", "Legendarias y colecciones", "Lo que tienes más cerca y lo que ya guardas que sirve"),
        })
        {
            bool activa = _categoriaMeta == clave;
            var s = new StackPanel();
            s.Children.Add(new TextBlock { Text = icono, FontSize = 26, Foreground = (Brush)FindResource(activa ? "Acento" : "Tenue") });
            s.Children.Add(new TextBlock { Text = titulo, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 2) });
            s.Children.Add(new TextBlock { Text = sub, Style = (Style)FindResource("TextoTenue") });
            var b = new Border { Style = (Style)FindResource("TarjetaAlfa"), Child = s, Cursor = Cursors.Hand,
                BorderBrush = (Brush)FindResource(activa ? "Acento" : "Borde"), BorderThickness = new Thickness(activa ? 2 : 1), Background = (Brush)FindResource(activa ? "AcentoSuave" : "Tarjeta") };
            var k = clave;
            cats.Children.Add(Clic.Boton(b, () => { _categoriaMeta = k; PintarMetas(); }, titulo));
        }
        MetasContenido.Children.Add(cats);
        if (c is null) { MetasContenido.Children.Add(AvisoClave("Conecta tu clave de API para tus metas: tu oro, tus personajes y lo que guardas.")); return; }
        switch (_categoriaMeta)
        {
            case "oro": PintarMetaOro(c); break;
            case "nivel": PintarMetaNivel(c); break;
            default: PintarMetaLegendarias(); break;
        }
    }

    private void PintarMetaOro(DatosCuenta c)
    {
        var s = new StackPanel();
        var fila = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        fila.Children.Add(new TextBlock { Text = "Mi meta:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), FontSize = 14 });
        // Si ya tienes tu meta, se propone una por encima de lo que tienes (antes, «¡Ya la tienes!» nada más abrir)
        long oroAhora = c.SinCartera ? 0 : c.Oro / 10_000;
        int metaVista = A.MetaOro > oroAhora ? A.MetaOro : (int)(Math.Ceiling((oroAhora + 200) / 100.0) * 100);
        var caja = new TextBox { Text = metaVista.ToString(), Width = 90, FontSize = 14, Padding = new Thickness(6, 3, 6, 3) };
        System.Windows.Automation.AutomationProperties.SetName(caja, "Meta de oro");
        fila.Children.Add(caja);
        fila.Children.Add(new TextBlock { Text = "de oro", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 12, 0), FontSize = 14 });
        var calc = new Button { Content = _calculandoOro ? "Calculando…" : "◉  Calcular mi plan", Style = (Style)FindResource("BotonPrincipal"), IsEnabled = !_calculandoOro, HorizontalAlignment = HorizontalAlignment.Left };
        calc.Click += async (_, _) =>
        {
            if (!int.TryParse(caja.Text.Trim(), out var meta) || meta <= 0) { caja.Text = "200"; meta = 200; }
            A.MetaOro = meta; A.Guardar();
            _calculandoOro = true; PintarMetas();
            try { _planOro = await CalcularPlanOro(c, meta * 10_000L); }
            catch (Exception ex) { Registro.Escribir("Meta de oro: " + ex.Message); _planOro = null; }
            finally { _calculandoOro = false; if (TabMetas.IsChecked == true) PintarMetas(); }
        };
        fila.Children.Add(calc);
        s.Children.Add(fila);
        if (c.SinCartera) { s.Children.Add(Linea("Tu clave no tiene el permiso «wallet»: no se ve tu oro.")); MetasContenido.Children.Add(Tarjeta("HACER ORO", s)); return; }
        if (_planOro is { } p)
        {
            s.Children.Add(new TextBlock { Text = p.Conseguida ? $"¡Ya la tienes! Tienes {GeneradorRuta.Moneda(p.Tienes)}." : $"Te faltan {GeneradorRuta.Moneda(p.Falta)} para {GeneradorRuta.Moneda(p.Meta)}",
                FontSize = 18, FontWeight = FontWeights.SemiBold });
            s.Children.Add(new ProgressBar { Maximum = Math.Max(1, p.Meta), Value = Math.Min(p.Meta, p.Tienes), Height = 8, Margin = new Thickness(0, 8, 0, 12) });
            int n = 0;
            foreach (var (paso, detalle, oro, accion) in p.Pasos)
            {
                n++;
                var t = new StackPanel();
                t.Children.Add(new TextBlock { Text = $"{n}. {paso}", FontWeight = FontWeights.SemiBold, FontSize = 14 });
                t.Children.Add(new TextBlock { Text = detalle, Style = (Style)FindResource("TextoTenue") });
                var d = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
                var ir = new Button { Content = "Ir →", Padding = new Thickness(10, 3, 10, 3), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
                var acc = accion; ir.Click += (_, _) => IrAComando(acc);
                DockPanel.SetDock(ir, Dock.Right); d.Children.Add(ir);
                var cifra = new TextBlock { Text = "+" + GeneradorRuta.Moneda(oro), Foreground = (Brush)FindResource("Oro"), FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
                DockPanel.SetDock(cifra, Dock.Right); d.Children.Add(cifra);
                d.Children.Add(t);
                s.Children.Add(d);
            }
            if (!p.Conseguida)
                s.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Thickness(0, 4, 0, 0),
                    Text = p.Horas is double h ? $"⏱ Tiempo estimado: unas {Math.Ceiling(h * 2) / 2:0.#} h de farmeo, además de vender y fabricar."
                        : p.Pasos.Sum(x => x.oro) >= p.Falta ? "⏱ Solo vendiendo y fabricando ya llegas." :
                        $"⏱ Con vender y fabricar llegas a {GeneradorRuta.Moneda(p.Tienes + p.Pasos.Sum(x => x.oro))}. Para el resto, mide tu ritmo con una sesión de farmeo (Oro → Sesión) y te digo cuánto tardas." });
            // Lo que se puede hacer hoy y da oro: los jefes del mundo que te faltan (cada uno da su cofre una vez al día)
            if (c.PermisosClave.Contains("progression"))
            {
                int faltan = Diarios.Jefes.Count(j => !Diarios.Hecho(c.JefesHoy, j.id));
                if (faltan > 0) s.Children.Add(new TextBlock { Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 6, 0, 0),
                    Text = $"Hoy te faltan {Textos.N(faltan, "jefe del mundo", "jefes del mundo")}: cada uno da su cofre (con oro y materiales) una vez al día. Sus horas, en Eventos." });
            }
        }
        else s.Children.Add(Linea("Pon cuánto oro quieres juntar y pulsa «Calcular mi plan»: te digo qué vender, qué fabricar y, a tu ritmo de farmeo, cuánto tardas."));
        MetasContenido.Children.Add(Tarjeta("HACER ORO", s));
    }

    private async Task<PlanOro> CalcularPlanOro(DatosCuenta c, long meta)
    {
        long vendible = 0;
        if (Estado.Catalogo is not null && await Comercio.Analisis.Valorar() is { } v)
            vendible = Comercio.Analisis.QueVender(v).Sum(x => x.Valor.Rapido);
        var fabricar = new List<(string, long)>();
        try
        {
            if (Estado.Catalogo is not null)
                // Revisión 3.1: la ganancia (venta menos lo que cuestan sus materiales), no la venta entera: sus materiales ya cuentan en
                // «vende lo que no necesitas». Y solo la mejor receta, para no contar dos veces los mismos materiales
                fabricar = (await Comercio.Analisis.Rentables(false)).Where(r => r.Puedes > 0 && !r.PocaDemanda && r.Beneficio > 0)
                    .Select(r => (r.Salida.Nombre, r.Beneficio * Math.Min(r.Puedes, 25))).OrderByDescending(x => x.Item2).Take(1).ToList();
        }
        catch (Exception ex) { Registro.Escribir("Meta de oro (fabricar): " + ex.Message); }
        var mejor = Comercio.Sesiones.PorNombre(Comercio.Sesiones.Hechas).FirstOrDefault(x => x.media is > 0);
        return MetaOro.Calcular(meta, c.Oro, vendible, fabricar, mejor.media is long m ? (mejor.nombre, m) : null);
    }

    private void PintarMetaNivel(DatosCuenta c)
    {
        var s = new StackPanel();
        var bajos = c.Personajes.Where(p => p.Nivel < 80).OrderByDescending(p => p.Nivel).ToList();
        if (bajos.Count == 0) s.Children.Add(new TextBlock { Text = "Todos tus personajes están a nivel 80. ✔", FontSize = 15, Foreground = (Brush)FindResource("Acento") });
        foreach (var p in bajos)
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var der = new TextBlock { Text = $"nivel {p.Nivel} · te faltan {80 - p.Nivel}", Foreground = (Brush)FindResource("Tenue"), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(der, Dock.Right); f.Children.Add(der);
            var t = new StackPanel();
            t.Children.Add(new TextBlock { Text = $"{Privacidad.Texto(p.Nombre)} · {Textos.Profesion(p.Profesion)}", FontWeight = FontWeights.SemiBold, FontSize = 14 });
            t.Children.Add(new ProgressBar { Maximum = 80, Value = p.Nivel, Height = 6, Margin = new Thickness(0, 4, 12, 0) });
            f.Children.Add(t);
            s.Children.Add(f);
        }
        if (Estado.Catalogo is { } cat)
        {
            var tienes = MetaNivel.LoQueTienes(cat, c);
            if (tienes.Count > 0)
            {
                s.Children.Add(new TextBlock { Text = "LO QUE YA TIENES PARA SUBIR", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 10, 0, 4) });
                foreach (var (nombre, cuantos, icono) in tienes)
                    s.Children.Add(TarjetaRecomendacion(new Recomendacion("nivel", $"{cuantos} × {nombre}",
                        nombre.StartsWith("Tomo") ? $"Cada uno sube un nivel al personaje que lo usa: con estos, hasta {cuantos} niveles." : "Dan experiencia al usarlos (en el juego ves cuánta).",
                        null, "buscar:" + nombre, icono)));
            }
            else if (bajos.Count > 0) s.Children.Add(Linea("No guardas tomos de conocimiento ni escritos de experiencia. Salen, por ejemplo, de las pistas de recompensas de McM y JcJ y de la Bóveda del Brujo."));
        }
        MetasContenido.Children.Add(Tarjeta("SUBIR DE NIVEL", s));
    }

    private void PintarMetaLegendarias()
    {
        var recs = RecomendacionesDeCuenta();
        var s = new StackPanel();
        if (recs.Count == 0) s.Children.Add(Linea(Estado.Catalogo is null ? "Hace falta la enciclopedia." : "Ahora mismo no hay nada que recomendarte: cuando tengas algo a medias, sale aquí."));
        foreach (var grupo in recs.GroupBy(r => r.Tipo))
        {
            s.Children.Add(new TextBlock { Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 6, 0, 6),
                Text = grupo.Key switch { "precursor" => "YA TIENES PARTE DE ESTAS LEGENDARIAS", "legendaria" => "LA LEGENDARIA QUE TIENES MÁS CERCA", "coleccion" => "COLECCIONES A PUNTO DE ACABAR", "paso" => "OBJETOS TUYOS QUE SON UN PASO DE ALGO", _ => grupo.Key.ToUpperInvariant() } });
            foreach (var r in grupo) s.Children.Add(TarjetaRecomendacion(r));
        }
        s.Children.Add(new TextBlock { Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 6, 0, 0),
            Text = "Lo que ya completaste no sale. Más detalle de tus legendarias en Cuenta → Armería legendaria." });
        MetasContenido.Children.Add(Tarjeta("LEGENDARIAS Y COLECCIONES", s));
    }
}
