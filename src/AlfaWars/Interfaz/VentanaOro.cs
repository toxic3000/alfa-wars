using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using AlfaWars.Comercio;
using AlfaWars.Guias;
using AlfaWars.Objetivos;
using Microsoft.Win32;

namespace AlfaWars.Interfaz;

/// <summary>Pestaña Oro: valor de la cuenta, qué vender, fabricar para ganar, órdenes, precios vigilados, gemas y monedas.</summary>
public partial class VentanaAlfa
{
    private string _seccionOro = "Resumen";
    private Valoracion? _valoracion;
    private List<Rentable>? _rentables;
    private DateTime _rentablesFecha;
    private (bool todas, DateTime fecha, Task<List<Rentable>> tarea)? _calculoRentables;

    /// <summary>
    /// Las recetas rentables, calculadas una sola vez aunque las pidan a la vez Fabricar y «Cómo ganar oro hoy»
    /// (antes se calculaban dos veces en paralelo). Valen 5 minutos, como los precios.
    /// </summary>
    private Task<List<Rentable>> Rentables(bool todas, IProgress<double>? avance = null)
    {
        if (_calculoRentables is { } c && c.todas == todas && DateTime.Now - c.fecha < Bazar.Validez && !c.tarea.IsFaulted) return c.tarea;
        var t = Analisis.Rentables(todas, avance);
        _calculoRentables = (todas, DateTime.Now, t);
        return t;
    }
    private bool _verFlojos;

    private static string M(long cobre) => GeneradorRuta.Moneda(cobre);

    private void OroSeccion_Cambio(object s, RoutedEventArgs e)
    {
        if (s is RadioButton { Tag: string t }) { _seccionOro = t; _ = PintarOro(); PintarAyuda(); }
    }

    /// <summary>Abre la pestaña Oro (atajo Ctrl + Alt + G).</summary>
    public void IrAOro() { TabOro.IsChecked = true; Activate(); }
    public void IrAEventos() { TabEventos.IsChecked = true; Activate(); }
    public void IrAHoy() { TabHoy.IsChecked = true; Activate(); }
    public void IrAGuias() { TabGuias.IsChecked = true; Activate(); }

    private int _versionOro;

    private async Task PintarOro()
    {
        if (OroContenido is null) return;
        // Cada pintado va a su propia capa: si se pide otro antes de que acabe (cambiar de sección, ✕, «no vender»…), el viejo
        // sigue en una capa que ya no se ve. Antes los dos escribían en el mismo sitio y salía contenido mezclado o repetido.
        int version = ++_versionOro;
        var p = new StackPanel();
        OroContenido.Children.Clear();
        OroContenido.Children.Add(p);
        // Gemas no necesita la enciclopedia (antes se bloqueaba todo Oro); el resto avisa con un botón para descargarla
        if (Estado.Catalogo is null && _seccionOro != "Gemas")
        {
            p.Children.Add(Aviso("Esta parte de Oro necesita la enciclopedia (todos los objetos y recetas del juego). Mientras, «Gemas y monedas» ya funciona."));
            var bajar = new Button { Content = "⬇  Descargar enciclopedia", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
            bajar.Click += (_, _) => IrA(Datos.Destino.Enciclopedia);
            p.Children.Add(bajar);
            return;
        }
        bool necesitaCuenta = _seccionOro is "Resumen" or "Vender" or "Bazar" or "Sesion";
        if (necesitaCuenta && Estado.Cuenta is null)
        {
            p.Children.Add(AvisoClave(_seccionOro switch
            {
                "Vender" => "Conecta tu clave de API para saber qué te sobra y cuánto te dan por ello.",
                "Sesion" => "Conecta tu clave de API para medir lo que ganas en una sesión de farmeo.",
                "Bazar" => "Conecta tu clave de API (con el permiso «tradingpost») para ver tus órdenes y tu historial del Bazar.",
                _ => "Conecta tu clave de API para ver tu oro, lo que vale tu cuenta y cómo ganar oro hoy con lo que tienes.",
            }));
            if (_seccionOro == "Resumen")
            {
                // Lo que funciona sin clave, con su botón
                var t = new StackPanel();
                foreach (var (sec, texto) in new[] { (SecOroReventa, "Revender: qué comprar barato en el Bazar y a cuánto venderlo"), (SecOroFabricar, "Fabricar para ganar: recetas que dejan beneficio"),
                             (SecOroSeguimiento, "Precios que vigilas: avisos cuando un objeto baja o sube"), (SecOroGemas, "Gemas: cuánto oro cuesta una gema y cuánto te dan por ellas") })
                {
                    var b = new Button { Content = texto, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 6) };
                    var destino = sec;
                    b.Click += (_, _) => destino.IsChecked = true;
                    t.Children.Add(b);
                }
                p.Children.Add(Tarjeta("ESTO FUNCIONA SIN CLAVE", t));
            }
            return;
        }
        OroEstado.Text = "Consultando el Bazar…";
        try
        {
            switch (_seccionOro)
            {
                case "Resumen": await OroResumen(p); break;
                case "Vender": await OroVender(p); break;
                case "Fabricar": await OroFabricar(p); break;
                case "Reventa": await OroReventa(p); break;
                case "Bazar": await OroBazar(p); break;
                case "Seguimiento": await OroSeguimiento(p); break;
                case "Gemas": await OroGemas(p); break;
                case "Sesion": await OroSesion(p); break;
            }
            if (version != _versionOro) return;
            OroEstado.Text = Bazar.UltimaActualizacion is DateTime f
                ? (Bazar.SinConexion ? $"⚠ El Bazar no responde: precios guardados del {f:dd/MM HH:mm}" : $"Precios del Bazar de las {f:HH:mm} (se renuevan cada 5 minutos)") + " · comisión del Bazar: 15 %"
                : "";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException or IOException)
        {
            // Sin conexión: un aviso claro en vez del mensaje técnico de Windows (que va al registro)
            OroEstado.Text = $"⚠ No se pudo leer el Bazar ({Textos.Error(ex)}): se enseña lo que hay guardado en este equipo.";   // 0.9.11: el motivo de verdad
            Api.Registro.Escribir("Oro (sin conexión): " + ex.Message);
        }
        catch (Exception ex) { OroEstado.Text = "No se pudo consultar el Bazar: " + Textos.Error(ex) + "."; Api.Registro.Escribir("Oro: " + ex); }
    }

    // ---------------- resumen ----------------

    private async Task OroResumen(StackPanel p)
    {
        _valoracion = await Analisis.Valorar();
        if (_valoracion is not { } v) return;
        var c = Estado.Cuenta!;
        var semana = Historial.Diferencia(Historial.D.ValorCuenta, 7, Historial.Metodos);
        var cifras = new RejillaAdaptable { Columnas = 4 };
        cifras.Children.Add(Cifra("VALOR DE TU CUENTA", M(v.Total), v.EnBazar > 0 ? $"oro + objetos si vendes ya + {M(v.EnBazar)} en el Bazar" : "oro + objetos si vendes ya", "#E0B04B"));
        cifras.Children.Add(Cifra("ORO", M(v.Oro), Avisos.OroSesion is long s && s != 0 ? $"{(s > 0 ? "+" : "−")}{M(Math.Abs(s))} en esta sesión" : "en la cartera", "#E0B04B"));
        cifras.Children.Add(Cifra("SI VENDES YA", M(v.Rapido), $"a la venta: {M(v.Venta)} (ya sin el 15 %)", "#8BE04E"));
        cifras.Children.Add(Cifra("ESTA SEMANA", semana is long d ? (d >= 0 ? "+" : "−") + M(Math.Abs(d)) : "—", semana is null ? "se ve cuando tengas apuntado un día de hace una semana o más" : "cambio del valor total", "#62A4DA"));
        p.Children.Add(cifras);

        // «Cómo ganar oro hoy» se rellena cuando esté: el resto del resumen se ve ya (antes esperaba ~2,5 s a todo)
        var hueco = new StackPanel();
        hueco.Children.Add(Tarjeta("CÓMO GANAR ORO HOY", new TextBlock { Text = "Calculando qué te da más oro hoy…", Style = (Style)FindResource("TextoTenue") }));
        p.Children.Add(hueco);
        _ = RellenarHoy(hueco, v);

        var dos = new RejillaAdaptable { Columnas = 2 };
        var lugares = new StackPanel();
        foreach (var (lugar, valor) in v.PorLugar)
            lugares.Children.Add(FilaDoble(lugar, M(valor)));
        lugares.Children.Add(new TextBlock { Text = v.Ligados == 1 ? "1 objeto ligado o sin precio no cuenta." : $"{v.Ligados} objetos ligados o sin precio no cuentan.", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 6, 0, 0) });
        dos.Children.Add(Tarjeta("VALOR POR LUGAR (SI VENDES YA)", lugares));

        var serie = new StackPanel();
        // 1.7: la gráfica de tu valor en 7, 30, 90 o 365 días, con tu mejor y tu peor día (solo entre días contados igual)
        var rangoOro = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        foreach (var n in new[] { 7, 30, 90, 365 })
        {
            var b = new RadioButton { Content = n == 365 ? "1 año" : $"{n} días", GroupName = "DiasOro", Style = (Style)FindResource("Pestana"), IsChecked = _diasOro == n, Margin = new Thickness(0, 0, 6, 0) };
            b.Click += (_, _) => { _diasOro = n; _ = PintarOro(); };
            rangoOro.Children.Add(b);
        }
        serie.Children.Add(rangoOro);
        var desdeOro = DateTime.Now.Date.AddDays(-_diasOro).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var enRango = Historial.D.ValorCuenta.Where(x => string.CompareOrdinal(x.Key, desdeOro) >= 0 && Datos.Fechas.TryDia(x.Key, out _)).ToList();
        var metodosG = Historial.Metodos;
        var grafica = new Grafica
        {
            Puntos = enRango.Select(x => (Datos.Fechas.Dia(x.Key), (double)x.Value)).ToList(),
            Cortes = enRango.Zip(enRango.Skip(1)).Where(z => metodosG.GetValueOrDefault(z.First.Key) != metodosG.GetValueOrDefault(z.Second.Key)).Select(z => Datos.Fechas.Dia(z.Second.Key)).ToList(),
            Formato = x => M((long)x), Color = Textos.Pincel("#E0B04B"),
        };
        serie.Children.Add(grafica);
        var cambios = Comercio.Historial.CambiosDiarios(enRango, metodosG, Historial.MetodoActual);
        if (cambios.Count > 0)
        {
            var mejorDia = cambios.MaxBy(x => x.cambio); var peorDia = cambios.MinBy(x => x.cambio);
            long totalRango = cambios.Sum(x => x.cambio);
            serie.Children.Add(new TextBlock { Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8),
                Text = $"En el periodo: {(totalRango >= 0 ? "+" : "−")}{M(Math.Abs(totalRango))} (sumando los días seguidos que abriste Alfa Wars) · mejor día {Datos.Fechas.Dia(mejorDia.dia):dd/MM} ({(mejorDia.cambio >= 0 ? "+" : "−")}{M(Math.Abs(mejorDia.cambio))})"
                     + $" · peor día {Datos.Fechas.Dia(peorDia.dia):dd/MM} ({(peorDia.cambio >= 0 ? "+" : "−")}{M(Math.Abs(peorDia.cambio))})" });
        }
        // 0.9.5: el cambio de cada día y una raya donde cambió la forma de contar (la bajada de ese día no fue oro perdido)
        var dias = Historial.D.ValorCuenta.Reverse().Take(8).ToList();
        var metodos = Historial.Metodos;   // 0.9.16: los días de otra cuenta, como contados de otra forma
        for (int i = 0; i < Math.Min(7, dias.Count); i++)
        {
            var (fecha, valor) = dias[i];
            int metodo = metodos.GetValueOrDefault(fecha);
            var antes = i + 1 < dias.Count ? dias[i + 1] : (KeyValuePair<string, long>?)null;
            int metodoAntes = antes is { } a0 ? metodos.GetValueOrDefault(a0.Key) : metodo;
            string cambio = antes is { } a1 && metodo == metodoAntes && metodo == Historial.MetodoActual && valor != a1.Value
                ? $"  ({(valor > a1.Value ? "+" : "−")}{M(Math.Abs(valor - a1.Value))})" : "";
            serie.Children.Add(FilaDoble(Datos.Fechas.Dia(fecha).ToString("ddd dd/MM"), M(valor) + cambio));
            if (antes is not null && metodo != metodoAntes)
                serie.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"), FontSize = 11, Margin = new Thickness(0, 2, 0, 6),
                    Text = "─── Desde aquí el valor se cuenta de otra forma (o es de otra cuenta): la diferencia con los días de abajo no es oro ganado ni perdido." });
        }
        if (serie.Children.Count < 2) serie.Children.Add(new TextBlock { Text = "Cada día que abras Alfa Wars se guarda el valor de tu cuenta aquí.", Style = (Style)FindResource("TextoTenue") });
        dos.Children.Add(Tarjeta("TU VALOR DÍA A DÍA", serie));
        p.Children.Add(dos);

        var cats = await Analisis.PorCategoriaDeMaterial(v);
        var dup = Analisis.Duplicados(v);
        var dos2 = new RejillaAdaptable { Columnas = 2 };
        var mat = new StackPanel();
        foreach (var (categoria, valor, n) in cats) mat.Children.Add(FilaDoble($"{categoria} ({n})", M(valor)));
        if (mat.Children.Count == 0) mat.Children.Add(new TextBlock { Text = "Tu almacén de materiales está vacío.", Style = (Style)FindResource("TextoTenue") });
        dos2.Children.Add(Tarjeta("ALMACÉN DE MATERIALES POR CATEGORÍA", mat));
        var du = new StackPanel();
        foreach (var x in dup.Take(8)) du.Children.Add(FilaObjeto(x.Objeto.Id, x.Objeto.Nombre, x.Lugares, ""));
        if (du.Children.Count == 0) du.Children.Add(new TextBlock { Text = "Nada repartido: cada objeto está en un solo personaje.", Style = (Style)FindResource("TextoTenue") });
        else du.Children.Add(new TextBlock { Text = $"{Textos.N(dup.Count, "objeto", "objetos")} están en varios personajes: júntalos en el banco para liberar huecos.", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 4, 0, 0) });
        dos2.Children.Add(Tarjeta("REPARTIDO ENTRE PERSONAJES", du));
        p.Children.Add(dos2);

        var top = new StackPanel();
        foreach (var x in v.Objetos.Take(20)) top.Children.Add(FilaObjeto(x.Objeto.Id, $"{x.Objeto.Nombre} ×{x.Cantidad:N0}", x.Lugares, M(x.Rapido)));
        var exportar = new Button { Content = "⬇ Exportar inventario valorado (CSV)", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 0) };
        exportar.Click += (_, _) => ExportarCsv(v);
        top.Children.Add(exportar);
        p.Children.Add(Tarjeta("LO MÁS VALIOSO QUE TIENES", top));
    }

    /// <summary>
    /// «Cómo ganar oro hoy»: lo que dan las demás secciones, en una sola lista ordenada por oro y sin contar dos veces lo mismo
    /// (fabricar cuenta solo lo que ganas de más frente a vender los materiales; las monedas, solo las que no pide un objetivo).
    /// </summary>
    private async Task RellenarHoy(StackPanel hueco, Valoracion v)
    {
        var nuevo = new StackPanel();
        try { await OroHoy(nuevo, v); }
        catch (Exception ex) { Api.Registro.Escribir("Oro hoy: " + ex); nuevo.Children.Add(Aviso("No se pudo calcular: " + Textos.Error(ex) + ".")); }
        hueco.Children.Clear();
        foreach (var x in nuevo.Children.Cast<UIElement>().ToList()) { nuevo.Children.Remove(x); hueco.Children.Add(x); }
    }

    private async Task OroHoy(StackPanel p, Valoracion v)
    {
        var c = Estado.Cuenta!;
        var ideas = new List<Analisis.Idea>();
        if (c.BazarOroPorRecoger > 0 || c.BazarObjetosPorRecoger > 0)
            ideas.Add(new("📥", "Recoge lo del Bazar", $"te esperan {M(c.BazarOroPorRecoger)}" + (c.BazarObjetosPorRecoger > 0 ? $" y {c.BazarObjetosPorRecoger} objetos" : "") + " en la entrega del Bazar",
                c.BazarOroPorRecoger, "ya", null));
        var vender = Analisis.QueVender(v);
        if (vender.Count > 0)
            ideas.Add(new("💰", "Vende lo que te sobra", $"{Textos.N(vender.Count, "objeto", "objetos")} que no piden tus metas, a la mejor oferta de compra (ya sin el 15 %)",
                vender.Sum(x => x.Valor.Rapido), "ya", "Vender"));
        try
        {
            // Si Fabricar ya lo calculó hace poco (con las mismas opciones), se reutiliza
            var rentables = await Rentables(false);
            var fab = rentables.Where(r => r.Puedes > 0 && !r.MercadoFlojo && r.FrenteAVender > 0 && r.Hoja == 0 && !r.PorDescubrir)   // 0.9.14: que ya sepas hacer
                .OrderByDescending(r => r.FrenteAVender * Math.Min(r.Puedes, r.Tanda)).ToList();
            if (fab.FirstOrDefault() is { } f)
                ideas.Add(new("🔨", $"Fabrica {f.Salida.Nombre}", $"con lo que ya tienes, {Textos.N(Math.Min(f.Puedes, f.Tanda), "vez", "veces")}: ganas eso de más que vendiendo los materiales"
                    + (fab.Count > 1 ? $" (y {Textos.N(fab.Count - 1, "receta", "recetas")} más; comparten materiales, así que solo cuenta la mejor)" : ""),
                    f.FrenteAVender * Math.Min(f.Puedes, f.Tanda), "unos minutos", "Fabricar"));
        }
        catch (Exception ex) { Api.Registro.Escribir("Oro hoy (fabricar): " + ex.Message); }
        try
        {
            var pedidas = A.Objetivos.Select(Estado.Ruta).OfType<NodoRuta>().SelectMany(r => GeneradorRuta.CosteVendedores(r).Keys).ToHashSet();
            var monedas = (await Analisis.ValorMonedas()).Where(m => m.Mejor is not null && !pedidas.Contains(m.Moneda) && Analisis.Convertible(m) > 0).ToList();
            if (monedas.Count > 0)
                ideas.Add(new("💱", "Convierte monedas que no usas", string.Join(", ", monedas.OrderByDescending(Analisis.Convertible).Take(3).Select(m => m.Nombre))
                    + (monedas.Count > 3 ? $" y {monedas.Count - 3} más" : "") + ": cómpralo al vendedor y véndelo en el Bazar",
                    monedas.Sum(Analisis.Convertible), "unos minutos", "Gemas"));
        }
        catch (Exception ex) { Api.Registro.Escribir("Oro hoy (monedas): " + ex.Message); }
        long presupuesto = c.Oro * A.ReventaPorcentaje / 100;
        if (_reventas is not null && DateTime.Now - _reventasFecha < TimeSpan.FromHours(1))
        {
            var plan = Reventas.Plan(_reventas.Where(r => r.Precio.Compra >= 100 && r.Roi >= 0.03), presupuesto);
            if (plan.Count > 0) ideas.Add(new("🔁", "Revende en el Bazar", $"{Textos.N(plan.Count, "orden", "órdenes")} de compra con el {A.ReventaPorcentaje} % de tu oro ({M(plan.Sum(r => r.Inversion))})",
                plan.Sum(r => r.Ganancia), "horas o días", "Reventa"));
        }
        else if (presupuesto >= 10_000)
            ideas.Add(new("🔁", "Revende en el Bazar", $"con el {A.ReventaPorcentaje} % de tu oro ({M(presupuesto)}): ábrelo para leer el Bazar entero y ver el plan (unos 15 s)", 0, "horas o días", "Reventa"));

        var filas = new StackPanel();
        foreach (var i in ideas.OrderByDescending(i => i.Oro))
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 8), Background = Brushes.Transparent };
            if (i.Seccion is string sec)
            {
                var ir = new Button { Content = "Ir →", Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = "Abrir esa sección" };
                ir.Click += (_, _) => { if (FindName("SecOro" + sec) is RadioButton rb) rb.IsChecked = true; };
                DockPanel.SetDock(ir, Dock.Right);
                f.Children.Add(ir);
            }
            var oro = new TextBlock { Text = i.Oro > 0 ? "+" + M(i.Oro) : "", Foreground = (Brush)FindResource("Oro"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            DockPanel.SetDock(oro, Dock.Right);
            f.Children.Add(oro);
            var icono = new TextBlock { Text = i.Icono, FontSize = 18, Width = 32, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(icono, Dock.Left);
            f.Children.Add(icono);
            var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            t.Children.Add(new TextBlock { Text = $"{i.Titulo} · {i.Cuando}", TextWrapping = TextWrapping.Wrap });
            t.Children.Add(new TextBlock { Text = i.Detalle, FontSize = 11, Foreground = (Brush)FindResource("Tenue"), TextWrapping = TextWrapping.Wrap });
            f.Children.Add(t);
            filas.Children.Add(f);
        }
        long total = ideas.Sum(i => i.Oro);
        if (ideas.Count == 0) filas.Children.Add(new TextBlock { Text = "Hoy no hay nada claro que convertir en oro: todo lo que tienes lo piden tus metas o no tiene mercado.", Style = (Style)FindResource("TextoTenue") });
        else filas.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 2, 0, 0),
            Text = $"En total, ≈ {M(total)}. Calculado con los precios del Bazar de ahora y lo que de verdad se paga; no cuenta lo que piden tus metas." });
        p.Children.Add(Tarjeta("CÓMO GANAR ORO HOY", filas));
    }

    private void ExportarCsv(Valoracion v)
    {
        var d = new SaveFileDialog { FileName = $"alfawars-inventario-{DateTime.Now:yyyy-MM-dd}.csv", Filter = "CSV|*.csv" };
        if (d.ShowDialog(this) != true) return;
        var sb = new StringBuilder("objeto;id;cantidad;oferta de compra (c);venta más barata (c);si vendes ya (c);a la venta (c);dónde\n");
        foreach (var x in v.Objetos)
            sb.Append($"\"{x.Objeto.Nombre.Replace("\"", "\"\"")}\";{x.Objeto.Id};{x.Cantidad};{x.Precio.Compra};{x.Precio.Venta};{x.Rapido};{x.Venta};\"{x.Lugares.Replace("\"", "\"\"")}\"\n");
        File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true));
        PieEstado.Text = $"Inventario exportado: {d.FileName}";
    }

    // ---------------- qué vender ----------------

    private bool _venderPorValor;

    private async Task OroVender(StackPanel p)
    {
        _valoracion ??= await Analisis.Valorar();
        if (_valoracion is not { } v) return;
        var lista = Analisis.QueVender(v);
        long total = lista.Sum(x => x.Valor.Rapido);
        p.Children.Add(Aviso($"Si vendes lo de esta lista ganas ~{M(total)} ya mismo (o ~{M(lista.Sum(x => (long)Math.Floor(Analisis.PrecioPoner(x.Valor.Precio) * 0.85) * x.Sobran))} poniéndolo a la venta a los precios de abajo). " +
                             "No incluye lo que piden tus metas ni lo que marques como «No vender»."));
        p.Children.Add(MarcaOrigen.Crear(Origen.Bazar));   // 3.8
        var filas = new StackPanel();
        // Huecos: cada montón (hasta 250) fuera del almacén de materiales ocupa uno
        int huecos = lista.Sum(x => (Estado.Cuenta!.Ubicaciones.GetValueOrDefault(x.Valor.Objeto.Id) ?? new())
            .Where(l => l.lugar != "Almacén de materiales" && l.lugar != Api.DatosCuenta.Entrega && !Api.DatosCuenta.NoSeVende(l.lugar)).Sum(l => (int)Math.Ceiling(l.n / 250.0)));
        filas.Children.Add(new TextBlock { Text = huecos > 0 ? $"Venderlo todo libera ~{huecos} huecos en bolsas y banco (el almacén de materiales no ocupa sitio)." : "Casi todo está en el almacén de materiales: venderlo no libera bolsa.",
            Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 8) });
        // Por lugar (para ir sacándolo de cada sitio) o por valor (lo que más oro da, primero)
        var orden = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        orden.Children.Add(new TextBlock { Text = "Ordenar:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), Style = (Style)FindResource("TextoTenue") });
        foreach (var (texto, porValor) in new[] { ("por lugar", false), ("por valor", true) })
        {
            var b = new RadioButton { Content = texto, GroupName = "OrdenVender", IsChecked = _venderPorValor == porValor, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Foreground = (Brush)FindResource("Texto") };
            b.Checked += (_, _) => { if (_venderPorValor == porValor) return; _venderPorValor = porValor; _ = PintarOro(); };
            orden.Children.Add(b);
        }
        filas.Children.Add(orden);
        string? lugarAnterior = null;
        var ordenados = (_venderPorValor ? lista.Take(150) : lista.Take(150).OrderBy(x => x.Valor.Lugares.Split(" ×")[0]).ThenByDescending(x => x.Valor.Rapido)).ToList();
        // Se pintan 40 y el resto con «Ver más»: antes salían las 150 de golpe (~6.800 elementos, casi medio segundo)
        int pintadas = 0;
        var verMas = new Button { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
        void PintarMas(int cuantas)
        {
            filas.Children.Remove(verMas);
            foreach (var x in ordenados.Skip(pintadas).Take(cuantas)) Fila(x);
            pintadas = Math.Min(ordenados.Count, pintadas + cuantas);
            if (pintadas < ordenados.Count) { verMas.Content = $"Ver {Math.Min(40, ordenados.Count - pintadas)} más (quedan {ordenados.Count - pintadas})"; filas.Children.Add(verMas); }
        }
        verMas.Click += (_, _) => PintarMas(40);
        void Fila(VentaSugerida x)
        {
            var lugar = x.Valor.Lugares.Split(" ×")[0];
            if (!_venderPorValor && lugar != lugarAnterior)
            {
                filas.Children.Add(new TextBlock { Text = Datos.Privacidad.Texto(lugar).ToUpperInvariant(), Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 10, 0, 6) });
                lugarAnterior = lugar;
            }
            var f = FilaObjeto(x.Valor.Objeto.Id, $"{x.Valor.Objeto.Nombre} ×{x.Sobran:N0}", $"{x.Motivo}\n📍 {x.Valor.Lugares}", M(x.Valor.Rapido));
            var no = new Button { Content = "No vender", Padding = new Thickness(6, 1, 6, 1), Margin = new Thickness(8, 0, 0, 0), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            var id = x.Valor.Objeto.Id;
            no.Click += (_, _) => { A.NoVender.Add(id); A.Guardar(); _ = PintarOro(); };
            var copiar = new Button { Content = "⧉", Padding = new Thickness(6, 1, 6, 1), Margin = new Thickness(6, 0, 0, 0), FontSize = 11, ToolTip = "Copiar el nombre para buscarlo en el Bazar", VerticalAlignment = VerticalAlignment.Center };
            var nombre = x.Valor.Objeto.Nombre;
            copiar.Click += (_, _) => { Textos.Copiar(nombre); PieEstado.Text = $"Copiado: {nombre}"; };
            DockPanel.SetDock(no, Dock.Right); DockPanel.SetDock(copiar, Dock.Right);
            f.Children.Insert(0, no); f.Children.Insert(0, copiar);
            filas.Children.Add(f);
        }
        PintarMas(40);
        p.Children.Add(Tarjeta($"QUÉ VENDER ({lista.Count})", filas));
        if (A.NoVender.Count > 0)
        {
            var b = new Button { Content = $"Volver a sugerir los {A.NoVender.Count} que marcaste como «No vender»", HorizontalAlignment = HorizontalAlignment.Left };
            b.Click += (_, _) =>
            {
                // 0.9.14: pregunta antes (antes un clic borraba meses de «No vender» sin poder deshacerlo)
                if (MessageBox.Show(this, $"¿Volver a sugerir los {A.NoVender.Count} objetos que marcaste como «No vender»? Tendrás que marcarlos otra vez si cambias de idea.",
                        "Alfa Wars", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                A.NoVender.Clear(); A.Guardar(); _ = PintarOro();
            };
            p.Children.Add(b);
        }
    }

    // ---------------- fabricar ----------------

    /// <summary>Textos de una receta rentable: línea principal, consejos (segunda línea) y avisos (aparte, en ámbar).</summary>
    internal static (string detalle, string aviso) TextosFabricar(Rentable r, string? nombreHoja, int? precioHoja)
    {
        string M(long c) => GeneradorRuta.Moneda(c);
        var principal = $"{r.Disciplina} · cuesta {M(r.Coste)} → te llevas {M(r.NetoVenta)} (+{r.Margen:P0}) · haz como mucho {r.Tanda} de una vez";
        var consejos = new List<string>();
        if (r.BeneficioRapido > 0) consejos.Add($"vendiéndolo ya a la mejor oferta: +{M(r.BeneficioRapido)}");
        if (r.BeneficioConOrdenes > r.Beneficio * 11 / 10) consejos.Add($"comprando los ingredientes con órdenes: +{M(r.BeneficioConOrdenes)}");
        if (r.Fabricados.Count > 0) consejos.Add($"fabrica tú: {string.Join(", ", r.Fabricados.Take(2))}{(r.Fabricados.Count > 2 ? $" y {r.Fabricados.Count - 2} más" : "")}");
        var avisos = new List<string>();
        if (r.Hoja > 0) avisos.Add($"🔒 antes aprende la receta con «{nombreHoja ?? "su hoja"}»" + (precioHoja is int ph ? $" ({M(ph)})" : ""));
        if (r.PorDescubrir) avisos.Add("🔍 receta por descubrir: pon sus ingredientes en la estación");
        if (r.HorquillaAncha) avisos.Add($"se pide {M(r.NetoListado)}, pero casi nadie lo paga");
        if (r.MercadoFlojo) avisos.Add("⚠ poco movimiento");
        return (principal + (consejos.Count > 0 ? "\n" + string.Join(" · ", consejos) : ""), string.Join(" · ", avisos));
    }

    private async Task OroFabricar(StackPanel p)
    {
        var opciones = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        var todas = new CheckBox { Content = "Incluir recetas que tus personajes aún no pueden hacer", IsChecked = A.FabricarTodas, Margin = new Thickness(0, 0, 16, 0) };
        var flojos = new CheckBox { Content = "Ver también mercados con poco movimiento", IsChecked = _verFlojos, Margin = new Thickness(0, 0, 16, 0) };
        var conocidas = new CheckBox { Content = "Solo recetas que ya conoces", IsChecked = A.FabricarConocidas, ToolTip = "Ocultar las que antes hay que aprender con una hoja o descubrir en la estación" };
        conocidas.Click += (_, _) => { A.FabricarConocidas = conocidas.IsChecked == true; A.Guardar(); _ = PintarOro(); };
        todas.Click += (_, _) => { A.FabricarTodas = todas.IsChecked == true; A.Guardar(); _rentables = null; _ = PintarOro(); };
        flojos.Click += (_, _) => { _verFlojos = flojos.IsChecked == true; _ = PintarOro(); };
        var margen = CajaPrecio((int)A.MargenMinimo, "Beneficio mínimo por receta (en plata)");
        margen.LostFocus += (_, _) => { if (PlataValida(margen, A.MargenMinimo) is int x && x != A.MargenMinimo) { A.MargenMinimo = x; A.Guardar(); _ = PintarOro(); } };
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 0, 0, 0) };
        fila.Children.Add(new TextBlock { Text = "Beneficio mínimo (plata):", VerticalAlignment = VerticalAlignment.Center });
        fila.Children.Add(margen);
        if (Estado.Cuenta is not null) opciones.Children.Add(todas);
        else opciones.Children.Add(new TextBlock { Text = "Sin clave de API: todas las recetas (no se sabe qué disciplinas tienen tus personajes).", Style = (Style)FindResource("TextoTenue"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) });
        opciones.Children.Add(flojos);
        if (Estado.Cuenta?.RecetasConocidas is not null) opciones.Children.Add(conocidas);
        opciones.Children.Add(fila);
        p.Children.Add(opciones);
        p.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "Beneficio = lo que te llevas al ponerlo a la venta (ya sin el 15 %) − lo que cuestan sus ingredientes comprados al instante " +
                       "(o fabricados, si sus intermedios salen más baratos hechos por ti: lingotes, tablones, inscripciones…). " +
                       "Si la venta más barata está muy por encima de la mejor compra, se cuenta como mucho un 25 % sobre la compra: es lo que de verdad se paga.", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 8) });

        // Se recalcula si los precios ya tienen más de 5 minutos (antes se quedaba con los del primer cálculo hasta cerrar la app)
        if (_rentables is null || DateTime.Now - _rentablesFecha > Bazar.Validez)
        {
            OroEstado.Text = "Calculando el beneficio de cada receta…";
            _rentables = await Rentables(A.FabricarTodas, new Progress<double>(x => OroEstado.Text = $"Consultando precios… {x:P0}"));
            _rentablesFecha = DateTime.Now;
        }
        var lista = _rentables.Where(r => (_verFlojos || !r.MercadoFlojo) && r.Beneficio >= A.MargenMinimo && (!A.FabricarConocidas || (r.Hoja == 0 && !r.PorDescubrir))).Take(60).ToList();
        var conLoQueTienes = _rentables.Where(r => r.Puedes > 0 && !r.MercadoFlojo).Take(10).ToList();
        if (conLoQueTienes.Count > 0)
        {
            var t = new StackPanel();
            foreach (var r in conLoQueTienes)
                t.Children.Add(FilaObjeto(r.Salida.Id, $"{r.Salida.Nombre}",
                    $"{r.Disciplina} · puedes hacer {r.Puedes} con lo que tienes · " + (r.FrenteAVender > 0
                        ? $"te da {M(r.FrenteAVender)} más que vender los materiales"
                        : $"⚠ vender los materiales te da {M(-r.FrenteAVender)} más"), r.Receta.Cantidad > 1 ? $"+{M(r.Beneficio)} por cada {r.Receta.Cantidad}" : $"+{M(r.Beneficio)} c/u"));   // 0.9.11: era por fabricación, no «c/u»
            p.Children.Add(Tarjeta("CON LO QUE YA TIENES", t));
        }
        var filas = new StackPanel();
        foreach (var r in lista)
        {
            var (detalleFab, avisoFab) = TextosFabricar(r, Estado.Catalogo?.Buscar(r.Hoja)?.Nombre, Bazar.Precio(r.Hoja) is { Venta: > 0 } ph ? ph.Venta : null);
            var f = FilaObjeto(r.Salida.Id, r.Salida.Nombre + (r.Receta.Cantidad > 1 ? $" ×{r.Receta.Cantidad}" : ""), detalleFab, $"+{M(r.Beneficio)}", avisoFab);
            var seguir = new Button { Content = "🎯", Padding = new Thickness(6, 1, 6, 1), Margin = new Thickness(8, 0, 0, 0), ToolTip = "Seguir como meta (lista de compras incluida)", VerticalAlignment = VerticalAlignment.Center };
            var id = r.Salida.Id;
            seguir.Click += (_, _) =>
            {
                if (!A.Objetivos.Contains(id)) { A.Modos[id] = ModoRuta.Comprar.ToString(); Estado.Seguir(id); }
                A.Guardar(); Estado.Avisar(); PieEstado.Text = $"Sigues «{r.Salida.Nombre}» en Mis metas";
            };
            DockPanel.SetDock(seguir, Dock.Right);
            f.Children.Insert(0, seguir);
            filas.Children.Add(f);
        }
        if (lista.Count == 0) filas.Children.Add(new TextBlock { Text = "Ninguna receta deja beneficio ahora mismo con estos filtros.", Style = (Style)FindResource("TextoTenue") });
        p.Children.Add(Tarjeta($"LAS MÁS RENTABLES AHORA ({_rentables.Count(r => _verFlojos || !r.MercadoFlojo)} con beneficio)", filas));
    }

    // ---------------- reventa ----------------

    private List<Reventa>? _reventas;
    private DateTime _reventasFecha;

    /// <summary>Textos de una reventa: qué hacer (línea 1), el mercado (línea 2) y avisos aparte (orden tuya, nada vendido, precio inflado).</summary>
    internal static (string detalle, string aviso) TextosReventa(Reventa r, (int n, int precio)? mia)
    {
        string M(long c) => GeneradorRuta.Moneda(c);
        var principal = $"orden de compra a {M(r.Pagar)} → véndelo a {M(r.Poner)} · +{M(r.Beneficio)} c/u ({r.Roi:P1}) · inviertes {M(r.Inversion)}";
        var mercado = $"mercado {r.Liquidez} (piden {r.Precio.Demanda:N0}, ofrecen {r.Precio.Oferta:N0})" + (r.Vendidos is int v && v > 0 ? $" · 📦 {v:N0} " + (v == 1 ? "vendido" : "vendidos") : "");
        var avisos = new List<string>();
        if (mia is { } m) avisos.Add($"✔ ya tienes una orden de compra de {m.n:N0} a {M(m.precio)}" + (m.precio < r.Precio.Compra ? " (te superaron)" : " (es la mejor: no la subas)"));
        if (r.Vendidos is 0) avisos.Add("⚠ no se vendió ninguno");
        // Solo si el precio de venta se recortó por el tope (si ya es la venta más barata − 1 c, el aviso confundía)
        if (r.Poner < r.Precio.Venta - 1) avisos.Add($"se pide {M(r.Precio.Venta)}, pero casi nadie lo paga");
        return (principal + "\n" + mercado, string.Join(" · ", avisos));
    }

    private async Task OroReventa(StackPanel p)
    {
        p.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 8), Text =
            "Revender: pones una orden de compra 1 c por encima de la mejor y, cuando se llena, lo vendes 1 c por debajo de la venta más barata. " +
            "El beneficio ya descuenta el 15 % del Bazar y nunca cuenta con vender a más de un 25 % sobre la mejor compra (lo que de verdad se paga). " +
            "Las órdenes tardan en llenarse: cuanto más mercado (piden y ofrecen), antes." });
        if (_reventas is null || DateTime.Now - _reventasFecha > Bazar.Validez)
        {
            OroEstado.Text = "Leyendo el Bazar entero…";
            _reventas = await Reventas.Buscar(new Progress<double>(x => OroEstado.Text = $"Leyendo el Bazar entero… {x:P0}"));
            _reventasFecha = DateTime.Now;
        }
        var cat = Estado.Catalogo!;
        var todas = _reventas.Where(r => r.Precio.Compra >= 100 && r.Roi >= 0.03).ToList();

        var opciones = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        var flojos = new CheckBox { Content = "Ver también mercados con poco movimiento", IsChecked = _verFlojos, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
        flojos.Click += (_, _) => { _verFlojos = flojos.IsChecked == true; _ = PintarOro(); };
        opciones.Children.Add(flojos);
        long oro = Estado.Cuenta?.Oro ?? 0;
        if (Estado.Cuenta is not null)
        {
            var parte = new TextBox { Text = A.ReventaPorcentaje.ToString(), Width = 44, Margin = new Thickness(6, 0, 4, 0), TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "Qué parte de tu oro quieres usar para revender" };
            parte.LostFocus += (_, _) => { if (int.TryParse(parte.Text, out var x) && Math.Clamp(x, 1, 100) != A.ReventaPorcentaje) { A.ReventaPorcentaje = Math.Clamp(x, 1, 100); A.Guardar(); _ = PintarOro(); } };
            opciones.Children.Add(new TextBlock { Text = "Usar", VerticalAlignment = VerticalAlignment.Center });
            opciones.Children.Add(parte);
            opciones.Children.Add(new TextBlock { Text = $"% de tu oro ({M(oro)})", VerticalAlignment = VerticalAlignment.Center });
        }
        var otra = new Button { Content = "↻ Volver a mirar", Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(16, 0, 0, 0), ToolTip = "Leer otra vez el Bazar entero" };
        otra.Click += (_, _) => { _reventasFecha = DateTime.MinValue; _ = PintarOro(); };
        opciones.Children.Add(otra);
        p.Children.Add(opciones);

        var desde = Reventas.MovimientoDesde;
        p.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 8), Text = Bazar.SinConexion
            ? "⚠ El Bazar no responde: son los precios guardados en este equipo y no se puede medir lo que se vende ahora. Vuelve a mirar cuando haya conexión."
            : desde is DateTime d
            ? $"📦 Vendidos: lo que bajó la oferta desde la lectura de las {d:HH:mm} del {d:dd/MM} (aproximado: también baja si alguien retira lo suyo; la API no da las ventas). Los que no vendieron ninguno no entran en el plan."
            : "📦 La API oficial no dice cuánto se vende. Alfa Wars lo mide comparando dos lecturas: vuelve en 10 minutos o más y verás cuántos se vendieron de cada uno." });

        // Tus órdenes de compra actuales: si ya tienes una de ese objeto, se dice (para no duplicarla sin querer)
        var mias = new Dictionary<int, (int n, int precio)>();
        if (Estado.Cuenta is not null)
            try { foreach (var g in (await Bazar.Ordenes()).Where(x => x.Compra).GroupBy(x => x.Id)) mias[g.Key] = (g.Sum(x => x.Cantidad), g.Max(x => x.Precio)); }
            catch (Exception) { /* sin permiso o sin conexión: no se marca */ }
        DockPanel Fila(Reventa r, string derecha)
        {
            var nombre = cat.Buscar(r.Id)?.Nombre ?? $"Objeto {r.Id}";
            var (detalleRev, avisoRev) = TextosReventa(r, mias.TryGetValue(r.Id, out var mia) ? mia : null);
            var f = FilaObjeto(r.Id, $"{nombre} ×{r.Cantidad:N0}", detalleRev, derecha, avisoRev);
            var copiar = new Button { Content = "⧉", Padding = new Thickness(6, 1, 6, 1), Margin = new Thickness(6, 0, 0, 0), FontSize = 11, ToolTip = "Copiar el nombre para buscarlo en el Bazar", VerticalAlignment = VerticalAlignment.Center };
            copiar.Click += (_, _) => { Textos.Copiar(nombre); PieEstado.Text = $"Copiado: {nombre}"; };
            var vigilar = new Button { Content = "👁", Padding = new Thickness(6, 1, 6, 1), Margin = new Thickness(6, 0, 0, 0), FontSize = 11, ToolTip = "Vigilar su precio: te avisa cuando te paguen lo que pide la reventa", VerticalAlignment = VerticalAlignment.Center };
            vigilar.Click += (_, _) =>
            {
                if (!A.Vigilados.Any(v => v.Id == r.Id)) A.Vigilados.Add(new Progreso.Vigilado { Id = r.Id, Sobre = r.Poner });
                A.Guardar(); PieEstado.Text = $"Vigilas «{nombre}»: te avisa si te pagan {M(r.Poner)} o más";
            };
            DockPanel.SetDock(copiar, Dock.Right); DockPanel.SetDock(vigilar, Dock.Right);
            f.Children.Insert(0, vigilar); f.Children.Insert(0, copiar);
            return f;
        }

        if (Estado.Cuenta is not null)
        {
            long presupuesto = oro * A.ReventaPorcentaje / 100;
            var plan = Reventas.Plan(todas, presupuesto);
            var cifras = new RejillaAdaptable { Columnas = 3 };
            cifras.Children.Add(Cifra("PRESUPUESTO", M(presupuesto), $"{A.ReventaPorcentaje} % de tu oro", "#E0B04B"));
            cifras.Children.Add(Cifra("INVIERTES", M(plan.Sum(r => r.Inversion)), $"{Textos.N(plan.Count, "orden", "órdenes")} de compra", "#E0674B"));
            cifras.Children.Add(Cifra("GANARÍAS", "+" + M(plan.Sum(r => r.Ganancia)), "si se llenan y se venden todas", "#8BE04E"));
            p.Children.Add(cifras);
            var t = new StackPanel();
            foreach (var r in plan) t.Children.Add(Fila(r, "+" + M(r.Ganancia)));
            if (plan.Count == 0) t.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"),
                Text = presupuesto < 1000 ? "Con este presupuesto no llega para ninguna orden que merezca la pena (sube el % o junta algo de oro primero)." : "Ninguna reventa con mercado de verdad ahora mismo." });
            else t.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 6, 0, 0),
                Text = $"Como mucho un {Reventas.TopePorObjeto:P0} del presupuesto en cada objeto, y nunca más de lo que se vio venderse. Si alguien te supera, Oro → Tus órdenes te lo dice." });
            p.Children.Add(Tarjeta($"PLAN CON TU ORO ({plan.Count})", t));
        }

        var lista = todas.Where(r => _verFlojos || !r.Floja).OrderByDescending(r => r.Ganancia * Math.Min(1.0, r.Profundidad / 1000.0)).Take(60).ToList();
        var filas = new StackPanel();
        foreach (var r in lista) filas.Children.Add(Fila(r, "+" + M(r.Ganancia)));
        if (lista.Count == 0) filas.Children.Add(new TextBlock { Text = Bazar.SinConexion ? "El Bazar no responde y no hay precios guardados." : "Ninguna reventa deja beneficio ahora mismo.", Style = (Style)FindResource("TextoTenue") });
        p.Children.Add(Tarjeta($"LAS QUE MÁS DEJAN ({todas.Count(r => _verFlojos || !r.Floja):N0} con al menos un 3 %)", filas));

        if (Estado.Cuenta is not null)
        {
            try
            {
                var hechas = Reventas.Hechas(await Bazar.Historial());
                var t = new StackPanel();
                long total = hechas.Sum(h => h.Beneficio);
                t.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 6), Text = hechas.Count == 0
                    ? "No compraste y vendiste el mismo objeto en los últimos 90 días."
                    : $"{Textos.N(hechas.Count, "objeto", "objetos")} comprados y vendidos · en total {(total >= 0 ? "ganaste" : "perdiste")} {M(Math.Abs(total))} (ya sin el 15 %, con el precio medio de cada uno)" });
                foreach (var h in hechas.Take(5).Concat(hechas.Where(h => h.Beneficio < 0).TakeLast(3)).Distinct())
                    t.Children.Add(FilaObjeto(h.Id, $"{cat.Buscar(h.Id)?.Nombre ?? $"Objeto {h.Id}"} ×{h.Unidades:N0}", $"pagaste {M(h.Gastado)} · cobraste {M(h.Cobrado)}", (h.Beneficio >= 0 ? "+" : "−") + M(Math.Abs(h.Beneficio))));
                p.Children.Add(Tarjeta("TUS REVENTAS (90 DÍAS)", t));
            }
            catch (InvalidOperationException) { /* sin permiso tradingpost: lo dice Cuenta */ }
            catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
            {
                // Sin conexión: el resto de la sección sigue valiendo (con los precios guardados)
                p.Children.Add(Tarjeta("TUS REVENTAS (90 DÍAS)", new TextBlock { Text = $"⚠ Tu historial del Bazar no se puede leer ahora: {Textos.Error(ex)}.", Style = (Style)FindResource("TextoTenue") }));
            }
        }
    }

    // ---------------- órdenes e historial ----------------

    private async Task OroBazar(StackPanel p)
    {
        List<Orden> ordenes; List<Transaccion> historial;
        try { ordenes = await Bazar.Ordenes(); historial = await Bazar.Historial(); }
        catch (InvalidOperationException ex) { p.Children.Add(Aviso("⚠ " + Textos.Error(ex) + ".")); Api.Registro.Escribir("Tus órdenes: " + ex.Message); return; }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            p.Children.Add(Aviso($"⚠ Tus órdenes e historial no se pueden leer ahora: {Textos.Error(ex)}."));
            Api.Registro.Escribir("Tus órdenes (sin conexión): " + ex.Message);
            return;
        }
        if (Bazar.EnPausa && Bazar.OrdenesDe is DateTime de) p.Children.Add(Aviso($"⚠ Sin conexión: son tus órdenes de las {de:HH:mm}."));
        await Bazar.Precios(ordenes.Select(o => o.Id).Concat(historial.Select(h => h.Id)));
        var cat = Estado.Catalogo!;

        var o = new StackPanel();
        foreach (var x in ordenes.OrderByDescending(Bazar.Superada))
        {
            var pr = Bazar.Precio(x.Id);
            string estado = Bazar.Superada(x) ? (x.Compra ? $"⚠ te superaron: la mejor oferta es {M(pr!.Compra)}" + (Reventas.Evaluar(pr) is { } rv
                    ? $" · si es para revender, subir a {M(rv.Pagar)} aún deja +{M(rv.Beneficio)} c/u"
                    : " · si es para revender, subirla ya no deja beneficio") : $"⚠ hay quien vende a {M(pr!.Venta)}") : "✔ sigues siendo la mejor";
            o.Children.Add(FilaObjeto(x.Id, $"{(x.Compra ? "Compras" : "Vendes")} {cat.Buscar(x.Id)?.Nombre ?? $"Objeto {x.Id}"} ×{x.Cantidad}", $"{estado} · desde el {x.Creada:dd/MM}", M((long)x.Precio * x.Cantidad)));
        }
        if (ordenes.Count == 0) o.Children.Add(new TextBlock { Text = "No tienes órdenes de compra ni de venta activas.", Style = (Style)FindResource("TextoTenue") });
        p.Children.Add(Tarjeta($"TUS ÓRDENES ({ordenes.Count})", o));

        // Sin historial: un mensaje en vez de tres cifras a «0 c» y dos listas vacías
        if (historial.Count == 0)
        {
            p.Children.Add(Tarjeta("TU HISTORIAL (90 DÍAS)", new TextBlock { Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap,
                Text = "No has comprado ni vendido nada en el Bazar en los últimos 90 días. Para empezar: Oro → Qué vender (lo que te sobra) o Revender." }));
            return;
        }
        var vendido = historial.Where(h => !h.Compra).Sum(h => (long)h.Precio * h.Cantidad);
        var comprado = historial.Where(h => h.Compra).Sum(h => (long)h.Precio * h.Cantidad);
        var res = new RejillaAdaptable { Columnas = 3 };
        res.Children.Add(Cifra("VENDISTE (90 DÍAS)", M((long)(vendido * 0.85)), $"ya sin el 15 % · {Textos.N(historial.Count(h => !h.Compra), "venta", "ventas")}", "#8BE04E"));
        res.Children.Add(Cifra("COMPRASTE (90 DÍAS)", M(comprado), $"{Textos.N(historial.Count(h => h.Compra), "compra", "compras")}", "#E0674B"));
        res.Children.Add(Cifra("BALANCE", (vendido * 0.85 - comprado >= 0 ? "+" : "−") + M((long)Math.Abs(vendido * 0.85 - comprado)), "ventas − compras", "#E0B04B"));
        p.Children.Add(res);

        var dos = new RejillaAdaptable { Columnas = 2 };
        foreach (var compra in new[] { false, true })
        {
            var t = new StackPanel();
            foreach (var g in historial.Where(h => h.Compra == compra).GroupBy(h => h.Id).OrderByDescending(g => g.Sum(h => (long)h.Precio * h.Cantidad)).Take(10))
                t.Children.Add(FilaObjeto(g.Key, $"{cat.Buscar(g.Key)?.Nombre ?? $"Objeto {g.Key}"} ×{g.Sum(h => h.Cantidad):N0}", $"última: {g.Max(h => h.Fecha):dd/MM}", M(g.Sum(h => (long)h.Precio * h.Cantidad))));
            if (t.Children.Count == 0) t.Children.Add(new TextBlock { Text = "Nada en los últimos 90 días.", Style = (Style)FindResource("TextoTenue") });
            dos.Children.Add(Tarjeta(compra ? "LO QUE MÁS COMPRAS" : "LO QUE MÁS VENDES", t));
        }
        p.Children.Add(dos);
    }

    // ---------------- precios vigilados ----------------

    private async Task OroSeguimiento(StackPanel p)
    {
        p.Children.Add(Aviso("Añade objetos desde su ficha (Enciclopedia → «👁 Vigilar precio»). El panel del juego te avisa cuando lleguen al precio que pongas."));
        var precios = await Bazar.Precios(A.Vigilados.Select(v => v.Id));
        // 0.9.11: sin conexión son precios guardados (de hasta una semana): no se apuntan como de hoy
        if (!Bazar.SinConexion) { foreach (var x in precios.Values.Where(x => DateTime.Now - x.Fecha <= Bazar.Validez)) Historial.AnotarPrecio(x); Historial.Guardar(); }
        var cat = Estado.Catalogo!;
        var lista = new StackPanel();
        foreach (var v in A.Vigilados.ToList())
        {
            var pr = precios.GetValueOrDefault(v.Id);
            var serie = Historial.D.Precios.GetValueOrDefault(v.Id);
            string tendencia = "";
            if (serie is { Count: > 1 })
            {
                // 0.9.11: por fechas (antes, los 7 últimos días apuntados, aunque fueran de hace un mes)
                var haceSemana = DateTime.Now.AddDays(-7).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                var semana = serie.Where(x => string.CompareOrdinal(x.Key, haceSemana) > 0).Select(x => x.Value[1]).Where(x => x > 0).ToList();
                // Sin nadie vendiendo en toda la semana no hay media (antes: error y la lista de vigilados entera desaparecía)
                if (semana.Count > 0) tendencia = $" · media de la semana {M((long)semana.Average())}";
                // «Desde ayer» solo con el precio de ayer (antes, el último día apuntado, aunque fuera de hace semanas); en long: no se desborda
                long ayer = serie.TryGetValue(DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), out var dAyer) ? dAyer[1] : 0;
                if (pr is not null && pr.Venta > 0 && ayer > 0 && Math.Abs(pr.Venta - ayer) > ayer * 0.15)
                    tendencia += pr.Venta > ayer ? $" · 📈 sube {(pr.Venta - ayer) * 100 / ayer} % desde ayer" : $" · 📉 baja {(ayer - pr.Venta) * 100 / ayer} % desde ayer";
            }
            var f = FilaObjeto(v.Id, cat.Buscar(v.Id)?.Nombre ?? $"Objeto {v.Id}",
                pr is null ? "sin precio" : $"compra {M(pr.Compra)} · venta {M(pr.Venta)} · margen de reventa {M(pr.Margen)}" + (pr.HorquillaAncha ? " (casi nadie paga lo que se pide)" : "") + tendencia, "");
            var bajo = CajaPrecio(v.Bajo, "Avisar si se vende por menos de… (en plata)");
            var sobre = CajaPrecio(v.Sobre, "Avisar si te pagan más de… (en plata)");
            // Algo que no es un número no apaga el aviso sin decir nada (antes «abc» se leía como 0): se deja como estaba y se avisa
            bajo.LostFocus += (_, _) => { if (PlataValida(bajo, v.Bajo) is int x) { v.Bajo = x; A.Guardar(); } };
            sobre.LostFocus += (_, _) => { if (PlataValida(sobre, v.Sobre) is int x) { v.Sobre = x; A.Guardar(); } };
            var quitar = new Button { Content = "✕", Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(6, 0, 0, 0), ToolTip = "Dejar de vigilar" };
            quitar.Click += (_, _) =>
            {
                if ((v.Bajo > 0 || v.Sobre > 0) && MessageBox.Show(Window.GetWindow(quitar)!, $"¿Dejar de vigilar {cat.Buscar(v.Id)?.Nombre ?? "este objeto"}? Se pierden también sus avisos de precio.",
                        "Alfa Wars", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                A.Vigilados.Remove(v); A.Guardar(); _ = PintarOro();
            };
            foreach (var el in new FrameworkElement[] { quitar, sobre, bajo }) { DockPanel.SetDock(el, Dock.Right); f.Children.Insert(0, el); }
            lista.Children.Add(f);
        }
        if (A.Vigilados.Count == 0) lista.Children.Add(new TextBlock { Text = "Aún no vigilas ningún precio.", Style = (Style)FindResource("TextoTenue") });
        else lista.Children.Add(new TextBlock { Text = "Las dos cajas: 📉 avísame si baja de… · 📈 avísame si me pagan más de… (en plata; 0 = sin aviso).", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 6, 0, 0) });
        p.Children.Add(Tarjeta($"PRECIOS QUE VIGILAS ({A.Vigilados.Count})", lista));
    }

    private static TextBox CajaPrecio(int cobre, string ayuda) => new()
    {
        Text = cobre > 0 ? (cobre / 100.0).ToString("0.##") : "", Width = 70, Margin = new Thickness(6, 0, 0, 0), ToolTip = ayuda, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Right,
    };
    /// <summary>La plata escrita en una caja (vacía = 0); si no es un número, vuelve a poner lo de antes y lo dice abajo.</summary>
    private int? PlataValida(TextBox caja, long antes)
    {
        var t = caja.Text.Trim();
        if (t.Length == 0) return 0;
        if (double.TryParse(t.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var x) && x >= 0)
            return (int)Math.Round(x * 100);
        caja.Text = antes > 0 ? (antes / 100.0).ToString("0.##", Textos.Es) : "";
        PieEstado.Text = "⚠ Escribe un número de plata (por ejemplo 1,5). Se deja lo que había.";
        return null;
    }

    private static int LeerPlata(string t) => double.TryParse(t.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var x) ? (int)Math.Round(x * 100) : 0;

    private void Vigilar_Click(object s, RoutedEventArgs e)
    {
        if (_seleccion is null) return;
        if (A.Vigilados.RemoveAll(v => v.Id == _seleccion.Id) == 0) A.Vigilados.Add(new Progreso.Vigilado { Id = _seleccion.Id });
        A.Guardar();
        BotonVigilar.Content = A.Vigilados.Any(v => v.Id == _seleccion.Id) ? "👁  Vigilando" : "👁  Vigilar precio";
        PieEstado.Text = A.Vigilados.Any(v => v.Id == _seleccion.Id) ? "Precio vigilado: pon el aviso en Oro → Precios que vigilas" : "Ya no vigilas ese precio";
    }

    // ---------------- gemas y monedas ----------------

    private async Task OroGemas(StackPanel p)
    {
        // Sin clave también sirve: el cambio de gemas es público (lo de tu oro y tu cartera, no)
        var c = Estado.Cuenta;
        // 0.9.11: el precio de una gema se mira siempre cambiando 100 o (como el aviso y el historial). Antes se miraba con todo tu oro:
        // el cambio empeora cuanto más cambias, y con mucho oro salía otro precio que el del aviso; con poco, ninguno
        var g = await Bazar.OroAGemas(1_000_000);
        var conTuOro = c is { Oro: > 0 } ? await Bazar.OroAGemas(c.Oro) : null;
        var cifras = new RejillaAdaptable { Columnas = 4 };
        if (g is { } x1)
        {
            Historial.AnotarGemas(x1.cobrePorGema);
            cifras.Children.Add(Cifra("COMPRAR 1 GEMA", M(x1.cobrePorGema), "con oro, ahora mismo (cambiando 100 o)", "#62A4DA"));
        }
        if (conTuOro is { } t && c is not null) cifras.Children.Add(Cifra("CON TU ORO", $"{t.gemas:N0} gemas", $"cambiando tus {M(c.Oro)}", "#62A4DA"));
        foreach (var n in new[] { 400, 2000 })
            if (await Bazar.GemasAOro(n) is { } x) cifras.Children.Add(Cifra($"{n:N0} GEMAS → ORO", M(x.cobre), $"te pagan {M(x.cobrePorGema)} por gema", "#E0B04B"));
        // Sin conexión no hay cambio de gemas: se dice, en vez de dejar un hueco vacío
        if (cifras.Children.Count == 0) p.Children.Add(Aviso("⚠ No se pudo leer el cambio de gemas ahora mismo. Vuelve a intentarlo en un rato."));
        else p.Children.Add(cifras);

        var aviso = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var caja = CajaPrecio(A.AvisoGemas, "Avisarme si 1 gema cuesta menos de… (en plata)");
        caja.LostFocus += (_, _) => { A.AvisoGemas = LeerPlata(caja.Text); A.Guardar(); };
        DockPanel.SetDock(caja, Dock.Right);
        aviso.Children.Add(caja);
        aviso.Children.Add(new TextBlock { Text = "Avisarme en el juego cuando 1 gema cueste menos de (plata):", VerticalAlignment = VerticalAlignment.Center });
        p.Children.Add(Tarjeta("AVISO DE GEMAS", aviso));

        var serie = new StackPanel();
        foreach (var (fecha, cobre) in Historial.D.Gemas.Reverse().Take(10)) serie.Children.Add(FilaDoble(Datos.Fechas.Dia(fecha).ToString("ddd dd/MM"), M(cobre)));
        if (serie.Children.Count < 2) serie.Children.Add(new TextBlock { Text = "Cada día que abras esta vista se guarda el precio de la gema.", Style = (Style)FindResource("TextoTenue") });
        p.Children.Add(Tarjeta("PRECIO DE LA GEMA DÍA A DÍA", serie));
        if (c is null) { p.Children.Add(AvisoClave("Conecta tu clave de API para ver cuánto oro valen las monedas de tu cartera.")); return; }
        await OroMonedas(p);
    }

    /// <summary>«≈ 1 p 61 c por cada Nota»; si vale menos de 10 c, por cada 1.000 (el karma vale 1,4 c: «1 c» engañaba).</summary>
    private static string PorUnidad(double cobre, string moneda) =>
        cobre >= 10 ? $"{M((long)Math.Round(cobre))} por cada {moneda}" : $"{M((long)Math.Round(cobre * 1000))} por cada 1.000 {moneda}";

    /// <summary>Tu cartera en oro: con qué objeto convertir cada moneda, cuánto da por unidad y cuánto admite el Bazar sin hundir el precio.</summary>
    private int _diasOro = 30;   // 1.7: el rango de la gráfica de tu valor

    private async Task OroMonedas(StackPanel p)
    {
        var valores = await Analisis.ValorMonedas();
        var pedidas = A.Objetivos.Select(Estado.Ruta).OfType<NodoRuta>().SelectMany(r => GeneradorRuta.CosteVendedores(r).Keys).ToHashSet();
        var con = valores.Where(m => m.Mejor is not null).ToList();
        // Lo que de verdad puedes convertir: con lo que tienes y sin vender más de 1 de cada 10 que se piden
        long Convertible(ValorMoneda m) => Analisis.Convertible(m);
        var libres = con.Where(m => !pedidas.Contains(m.Moneda)).ToList();
        var cifras = new RejillaAdaptable { Columnas = 3 };
        cifras.Children.Add(Cifra("TU CARTERA EN ORO", "≈ " + M(con.Sum(Convertible)), $"{con.Count} de {Textos.N(valores.Count, "moneda", "monedas")} se pueden convertir", "#E0B04B"));
        cifras.Children.Add(Cifra("SIN TOCAR TUS OBJETIVOS", "≈ " + M(libres.Sum(Convertible)), "solo las monedas que no pide ninguno", "#8BE04E"));
        cifras.Children.Add(Cifra("SIN VALOR EN ORO", $"{Textos.N(valores.Count - con.Count, "moneda", "monedas")}", "lo que venden queda ligado o son cajas al azar", "#9AA0A6"));
        p.Children.Add(cifras);

        var filas = new StackPanel();
        foreach (var m in con.OrderByDescending(Convertible))
        {
            var b = m.Mejor!;
            long compras = b.Compras(m.Tienes);
            string coste = $"{b.Moneda:N0} {m.Nombre}" + (b.Oro > 0 ? $" + {M(b.Oro)}" : "") + (b.Cantidad > 1 ? $" (da {b.Cantidad})" : "");
            string detalle = compras == 0
                ? $"te faltan {b.Moneda - m.Tienes:N0} para la primera compra de «{b.Nombre}» ({coste})"
                : $"compra «{b.Nombre}» por {coste} y véndelo a la mejor oferta: ≈ {PorUnidad(b.CobrePorUnidad, m.Nombre)} · hasta {compras:N0} compras (se piden {b.Demanda:N0})";
            var otras = m.Opciones.Where(x => x != b).Take(2).ToList();
            if (otras.Count > 0) detalle += " · también: " + string.Join(", ", otras.Select(x => $"«{x.Nombre}» ({PorUnidad(x.CobrePorUnidad, m.Nombre)})"));
            if (pedidas.Contains(m.Moneda)) detalle += " · ⚠ la pide una de tus metas";
            filas.Children.Add(FilaObjeto(b.Id, $"{m.Nombre} · tienes {m.Tienes:N0}", detalle, compras == 0 ? "" : "≈ " + M(Convertible(m))));
        }
        if (con.Count == 0) filas.Children.Add(new TextBlock { Text = "Ninguna moneda de tu cartera se puede convertir en oro ahora mismo.", Style = (Style)FindResource("TextoTenue") });
        var sin = valores.Where(m => m.Mejor is null).Select(m => m.Nombre).ToList();
        if (sin.Count > 0) filas.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 8, 0, 0),
            Text = "Sin valor en oro (lo que venden queda ligado a la cuenta, son cajas con contenido al azar o no tiene mercado): " + string.Join(", ", sin) + "." });
        filas.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 6, 0, 0),
            Text = "Tiendas sacadas de la wiki (vienen con la app). Algunas solo abren en festivales o piden haber hecho algo antes: mira el vendedor en el juego antes de gastar." });
        p.Children.Add(Tarjeta("TUS MONEDAS EN ORO", filas));
    }

    // ---------------- piezas ----------------

    /// <summary>
    /// Fila de objeto. El detalle puede tener varias líneas (\n); <paramref name="aviso"/> va aparte y en ámbar
    /// (hoja que aprender, poco movimiento, precio que casi nadie paga…): antes todo iba en una sola línea larguísima.
    /// </summary>
    private DockPanel FilaObjeto(int id, string titulo, string detalle, string derecha, string? aviso = null)
    {
        var o = Estado.Catalogo?.Buscar(id);
        var f = new DockPanel { Margin = new Thickness(0, 0, 0, 7), Background = Brushes.Transparent };
        var der = new TextBlock { Text = derecha, Foreground = (Brush)FindResource("Oro"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(der, Dock.Right);
        f.Children.Add(der);
        var img = new Image { Source = Imagen(o?.Icono ?? ""), Width = 28, Height = 28, Margin = new Thickness(0, 0, 10, 0), Cursor = Cursors.Hand, ToolTip = "Abrir su ficha" };
        DockPanel.SetDock(img, Dock.Left);
        f.Children.Add(Clic.Boton(img, () => AbrirFicha(id), $"{Datos.Privacidad.Texto(titulo)}: abrir su ficha"));
        var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titulo = Datos.Privacidad.Texto(titulo); detalle = Datos.Privacidad.Texto(detalle);   // modo para retransmitir
        textos.Children.Add(new TextBlock { Text = titulo, Foreground = o is null ? (Brush)FindResource("Texto") : (Brush)new ColorRareza().Convert(o.Rareza, null!, null!, null!), TextTrimming = TextTrimming.CharacterEllipsis });
        // El detalle salta de línea: antes se cortaba con «…» y se perdían avisos (hoja de receta, mercado, horquilla)
        foreach (var linea in detalle.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            textos.Children.Add(new TextBlock { Text = linea, FontSize = 11, Foreground = (Brush)FindResource("Tenue"), TextWrapping = TextWrapping.Wrap });
        if (!string.IsNullOrEmpty(aviso))
            textos.Children.Add(new TextBlock { Text = aviso, FontSize = 11, Foreground = Textos.Pincel("#E0B04B"), TextWrapping = TextWrapping.Wrap });
        f.Children.Add(textos);
        return f;
    }

    private DockPanel FilaDoble(string izquierda, string derecha, string? ayuda = null)
    {
        izquierda = Datos.Privacidad.Texto(izquierda);
        var f = new DockPanel { Margin = new Thickness(0, 0, 0, 5), ToolTip = ayuda };
        var d = new TextBlock { Text = derecha, Foreground = (Brush)FindResource("Oro"), VerticalAlignment = VerticalAlignment.Top };
        DockPanel.SetDock(d, Dock.Right);
        f.Children.Add(d);
        // Salta de línea en vez de cortarse con «…» (con la ventana estrecha o el texto grande se perdía el final)
        f.Children.Add(new TextBlock { Text = izquierda, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 8, 0) });
        return f;
    }
}
