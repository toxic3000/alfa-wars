using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Comercio;
using AlfaWars.Objetivos;

namespace AlfaWars.Interfaz;

/// <summary>1.1: Oro → Sesión de farmeo (empezar, ver cómo va, terminar e historial para comparar tus farmeos).</summary>
public partial class VentanaAlfa
{
    private string _nombreSesion = "";

    private async Task OroSesion(StackPanel p)
    {
        string M(long c) => GeneradorRuta.Moneda(c);
        string Signo(long c) => (c > 0 ? "+" : c < 0 ? "−" : "") + M(Math.Abs(c));
        var c = Estado.Cuenta!;
        var cat = Estado.Catalogo;
        p.Children.Add(Aviso("Empieza una sesión antes de farmear y Alfa Wars compara tu cuenta de ahora con la del principio: oro, objetos (ya sin el 15 % del Bazar) y monedas, y cuánto sacas por hora. " +
            "La API tarda unos minutos en reflejar lo que consigues: las cifras van por tramos, no al instante. El tiempo solo cuenta con el juego abierto, y la sesión se guarda en este equipo aunque cierres el juego o Alfa Wars. " +
            "Comprar o poner cosas a la venta durante la sesión cuenta como si las vendieras ya (con el 15 %)."));

        if (Sesiones.Activa is not { } s)
        {
            p.Children.Add(new TextBlock { Text = "¿Qué vas a farmear? (opcional: sirve para comparar tus sesiones después)", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 10, 0, 0) });
            var fila = new DockPanel { Margin = new Thickness(0, 4, 0, 8) };
            var empezar = new Button { Content = "▶  Empezar sesión", Style = (Style)FindResource("BotonPrincipal"), Margin = new Thickness(8, 0, 0, 0) };
            DockPanel.SetDock(empezar, Dock.Right);
            var nombre = new TextBox { Text = _nombreSesion, VerticalContentAlignment = VerticalAlignment.Center, ToolTip = "Qué vas a farmear (para compararlo después): «Tren de metas», «Fractales T4»…" };
            System.Windows.Automation.AutomationProperties.SetName(nombre, "Nombre de la sesión");
            nombre.TextChanged += (_, _) => _nombreSesion = nombre.Text;
            empezar.Click += async (_, _) =>
            {
                empezar.IsEnabled = false; empezar.Content = "Leyendo tu cuenta…";
                // 1.1: con una lectura nueva de la cuenta (no la guardada, que puede ser de ayer)
                var error = await Sesiones.Empezar(nombre.Text);
                if (error is null) { _nombreSesion = ""; PieEstado.Text = "▶ Sesión de farmeo empezada: el panel del juego te dice cómo va"; }
                else PieEstado.Text = "⚠ " + error;
                _ = PintarOro();
            };
            fila.Children.Add(empezar); fila.Children.Add(nombre);
            p.Children.Add(fila);
        }
        else
        {
            // Si esta lectura no es fiable (a medias, sin tus órdenes del Bazar…), la última buena
            var b = await Sesiones.Calcular(s, c, cat) ?? Sesiones.Ultimo;
            if (b is null)
            {
                p.Children.Add(new TextBlock { Text = $"⏱ «{Datos.Privacidad.Texto(s.Nombre)}» en marcha. Esperando una lectura completa de tu cuenta para calcular…", Margin = new Thickness(0, 8, 0, 8), TextWrapping = TextWrapping.Wrap });
                b = new Balance(s.Duracion, 0, 0, 0, new(), new());
            }
            var cifras = new RejillaAdaptable { Columnas = 4 };
            cifras.Children.Add(Cifra("SESIÓN", Estado.Duracion(b.Duracion), Datos.Privacidad.Texto(s.Nombre) + " · tiempo jugado", "#62A4DA"));
            cifras.Children.Add(Cifra("GANADO", Signo(b.Total), $"oro {Signo(b.Oro)} · objetos {Signo(b.ObjetosYa)}", b.Total >= 0 ? "#8BE04E" : "#E0674B", Origen.Cuenta, c.Fecha));
            cifras.Children.Add(Cifra("POR HORA", b.PorHora is long h ? Signo(h) : "—", b.PorHora is null ? "aún midiendo: sale a los 15 min" : "vendiendo ya lo que sacaste", "#E0B04B", Origen.Medido, c.Fecha));
            cifras.Children.Add(Cifra("SI LO PONES A LA VENTA", Signo(b.TotalListado), "a un precio que se paga, ya sin el 15 %", "#B57BFF", Origen.Estimado));
            p.Children.Add(cifras);

            var botones = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            var actualizar = new Button { Content = "⟳  Leer la cuenta ahora", Margin = new Thickness(0, 0, 8, 0) };
            var terminar = new Button { Content = "■  Terminar y guardar", Margin = new Thickness(0, 0, 8, 0) };
            var descartar = new Button { Content = "Descartar" };
            void Bloquear() { actualizar.IsEnabled = terminar.IsEnabled = descartar.IsEnabled = false; }   // uno a la vez
            actualizar.Click += async (_, _) => { Bloquear(); await Estado.Actualizar(); _ = PintarOro(); };
            terminar.Click += async (_, _) => { Bloquear(); await Sesiones.Terminar(Estado.Cuenta, Estado.Catalogo); PieEstado.Text = "■ Sesión guardada. Si no sigues jugando, en unos 5 min la corrijo con la última lectura de tu cuenta"; _ = PintarOro(); };
            descartar.Click += (_, _) =>
            {
                if (MessageBox.Show(this, "¿Descartar esta sesión sin guardarla en el historial?", "Alfa Wars", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                Bloquear(); Sesiones.Descartar(); _ = PintarOro();
            };
            botones.Children.Add(actualizar); botones.Children.Add(terminar); botones.Children.Add(descartar);
            p.Children.Add(botones);

            var dos = new RejillaAdaptable { Columnas = 2 };
            StackPanel Lista(IEnumerable<CambioObjeto> objetos, string vacio)
            {
                var l = new StackPanel();
                foreach (var o in objetos.Take(15))
                    l.Children.Add(FilaObjeto(o.Id, $"{cat?.Buscar(o.Id)?.Nombre ?? $"Objeto {o.Id}"} ×{Math.Abs(o.Cantidad):N0}",
                        o.SinPrecio ? "ligado o sin precio en el Bazar: no cuenta" : $"a la venta: {Signo(o.ValorListado)}", o.SinPrecio ? "—" : Signo(o.ValorYa)));
                if (l.Children.Count == 0) l.Children.Add(new TextBlock { Text = vacio, Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap });
                return l;
            }
            dos.Children.Add(Tarjeta($"LO QUE HA ENTRADO ({b.Objetos.Count(o => o.Cantidad > 0)})", Lista(b.Objetos.Where(o => o.Cantidad > 0), "Aún nada (o la API aún no lo refleja: tarda unos minutos).")));
            dos.Children.Add(Tarjeta($"LO QUE HA SALIDO ({b.Objetos.Count(o => o.Cantidad < 0)})", Lista(b.Objetos.Where(o => o.Cantidad < 0), "Nada: no has gastado, vendido ni reciclado nada.")));
            p.Children.Add(dos);

            if (b.Monedas.Count > 0)
            {
                var nombres = Api.ClienteGw2.MonedasCache;
                var m = new WrapPanel();
                foreach (var (id, n) in b.Monedas.Take(20))
                    m.Children.Add(new TextBlock { Text = $"{(n > 0 ? "+" : "−")}{Math.Abs(n):N0} {nombres?.GetValueOrDefault(id)?.Nombre ?? $"moneda {id}"}", Margin = new Thickness(0, 0, 16, 4), Foreground = (Brush)FindResource(n > 0 ? "Acento" : "Tenue") });
                // 4.1: lo que valdrían, aparte y como estimado (las monedas de mapa sumaban 0 al oro por hora)
                var titulo = "MONEDAS DE LA CARTERA";
                try
                {
                    var valores = (await Analisis.ValorMonedas()).ToDictionary(v => v.Moneda, v => v.CobrePorUnidad);
                    var (cobre, con, sin) = Sesiones.ValorDeMonedas(b.Monedas, valores);
                    if (con > 0)
                    {
                        s.Monedas = cobre;
                        titulo += $" · ≈ {Signo(cobre)} estimado" + (b.Duracion >= Balance.MinimoPorHora ? $" ({Signo((long)(cobre / b.Duracion.TotalHours))}/h)" : "");
                        m.Children.Add(new TextBlock { Text = "Estimado: lo que sacarías comprando con ellas en un vendedor algo que se vende en el Bazar. No está en «Ganado»." + (sin > 0 ? $" {Textos.N(sin, "moneda no tiene", "monedas no tienen")} nada que se venda." : ""), Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap, Width = 560 });
                    }
                }
                catch (Exception ex) { Api.Registro.Escribir("Sesión (monedas): " + ex.Message); }
                p.Children.Add(Tarjeta(titulo, m));
            }
            if (b.SinPrecio > 0)
                p.Children.Add(new TextBlock { Text = $"{Textos.N(b.SinPrecio, "objeto ligado o sin precio", "objetos ligados o sin precio")} no cuentan en el oro (sí en las listas).", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 4, 0, 0) });
        }

        // Historial: para comparar tus farmeos con tus propios números
        var hechas = Sesiones.Hechas;
        var t = new StackPanel();
        long? mejor = hechas.Select(x => x.PorHora).Where(x => x is not null).Max();
        foreach (var h in hechas.Take(20))
        {
            var f = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var borrar = new Button { Content = "✕", Padding = new Thickness(6, 0, 6, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), ToolTip = "Borrar del historial" };
            System.Windows.Automation.AutomationProperties.SetName(borrar, "Borrar la sesión " + h.Nombre);
            var sesion = h;
            borrar.Click += (_, _) =>
            {
                int i = Sesiones.Borrar(sesion); _ = PintarOro();
                OfrecerDeshacer($"Sesión «{Datos.Privacidad.Texto(sesion.Nombre)}» borrada", () => { Sesiones.Devolver(sesion, i); _ = PintarOro(); });   // 1.8
            };
            DockPanel.SetDock(borrar, Dock.Right);
            var der = new TextBlock { Text = h.PorHora is long ph ? $"{Signo(ph)} /h" : "—", Foreground = (Brush)FindResource(h.PorHora == mejor && mejor is not null ? "Acento" : "Oro"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0), FontWeight = h.PorHora == mejor ? FontWeights.SemiBold : FontWeights.Normal };
            DockPanel.SetDock(der, Dock.Right);
            var izq = new StackPanel();
            izq.Children.Add(new TextBlock { Text = Datos.Privacidad.Texto(h.Nombre) + (h.PorHora == mejor && mejor is not null && hechas.Count > 1 ? "  ★ la que más rinde" : ""), TextTrimming = TextTrimming.CharacterEllipsis });
            izq.Children.Add(new TextBlock { Text = $"{h.Inicio.ToLocalTime():dd/MM HH:mm} · {Estado.Duracion(h.Duracion)}" + (h.Total is long tt ? $" · total {Signo(tt)}" : " · sin datos de la cuenta") + (h.Monedas is long hm && hm > 0 ? $" · monedas ≈ {Signo(hm)} (estimado)" : "") + (h.Cerrando ? " · esperando la última lectura" : ""), FontSize = 11, Foreground = (Brush)FindResource("Tenue") });
            f.Children.Add(borrar); f.Children.Add(der); f.Children.Add(izq);
            t.Children.Add(f);
        }
        if (t.Children.Count == 0) t.Children.Add(new TextBlock { Text = "Cuando termines una sesión, sale aquí con su oro por hora para compararla con otras.", Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap });
        // 1.7: por farmeo (las sesiones con el mismo nombre juntas): qué te rinde más de media, no solo en una sesión con suerte
        var porFarmeo = Sesiones.PorNombre(hechas);
        if (porFarmeo.Count > 1 || porFarmeo.Any(x => x.sesiones > 1))
        {
            t.Children.Add(new TextBlock { Text = "POR FARMEO (MEDIA DE TODAS SUS SESIONES)", Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 10, 0, 6) });
            foreach (var (nombre, sesiones, media, mejorH, horas) in porFarmeo)
                t.Children.Add(FilaDoble($"{nombre} · {Textos.N(sesiones, "sesión", "sesiones")} · {horas:0.#} h en total" + (mejorH is long mh ? $" · la mejor {Signo(mh)}/h" : ""), media is long m ? $"{Signo(m)} /h" : "—"));
        }
        p.Children.Add(Tarjeta($"TUS SESIONES ({hechas.Count})", t));
    }
}
