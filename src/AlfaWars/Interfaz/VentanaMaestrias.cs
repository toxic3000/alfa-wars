using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Interfaz;

/// <summary>
/// 2.1: tus maestrías (Cuenta): por expansión, cuántos niveles llevas, los puntos sin gastar y para qué te llegan, y lo que te falta.
/// Cada región se abre para ver sus pistas. También: ir a una tarjeta de Cuenta desde el plan o Ctrl+K («cuenta:TÍTULO»).
/// </summary>
public partial class VentanaAlfa
{
    /// <summary>Las regiones que abriste para ver sus pistas (se recuerdan mientras la app esté abierta).</summary>
    private readonly HashSet<string> _regionesAbiertas = new();
    private string? _tarjetaCuentaPedida;

    internal static string NombreRegion(string r) => Textos.Regiones.GetValueOrDefault(r, r);

    private static string Puntos(int n) => n == 1 ? "1 punto" : $"{n:N0} puntos";

    private Border TarjetaMaestrias(DatosCuenta c)
    {
        var s = new StackPanel();
        if (!c.PermisosClave.Contains("progression"))
        {
            s.Children.Add(Linea("Tu clave no tiene el permiso «progression». Con él verás aquí tus maestrías: lo que llevas, tus puntos sin gastar y para qué te llegan (🔑)."));
            return Tarjeta("MAESTRÍAS", s);
        }
        int sinGastar = c.Maestrias.Sum(m => Math.Max(0, m.Ganados - m.Gastados));
        s.Children.Add(new TextBlock { Text = c.Maestrias.Count == 0 ? "No se pudieron leer tus puntos de maestría ahora mismo."
                : sinGastar > 0 ? $"Tienes {Puntos(sinGastar)} de maestría sin gastar." : "Has gastado todos tus puntos de maestría.",
            FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        var regiones = new StackPanel();
        s.Children.Add(regiones);
        // Mientras llegan los niveles (o si no llegan): los puntos de cada región, como antes
        void Puntos_()
        {
            regiones.Children.Clear();
            foreach (var m in c.Maestrias)
                regiones.Children.Add(FilaDoble(NombreRegion(m.Region) + (m.Ganados > m.Gastados ? $" · {m.Ganados - m.Gastados} sin gastar" : ""), $"{m.Gastados} / {m.Ganados} gastados"));
        }
        if (Maestrias.Ultimo(c.Cuenta) is { } ya) PintarRegiones(regiones, ya); else Puntos_();
        _ = ClienteGw2.ResumenMaestrias(c).ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            try
            {
                if (t.IsCompletedSuccessfully && t.Result is { Count: > 0 } r) PintarRegiones(regiones, r);
                else if (Maestrias.Ultimo(c.Cuenta) is null)
                    regiones.Children.Add(new TextBlock { Text = "No se pudieron leer tus niveles de maestría ahora mismo: solo salen los puntos.", Style = (Style)FindResource("TextoTenue"), TextWrapping = TextWrapping.Wrap });
            }
            catch (Exception ex) { Registro.Escribir("Maestrías (tarjeta): " + ex.Message); }
        }));
        return Tarjeta("MAESTRÍAS", s);
    }

    private void PintarRegiones(StackPanel regiones, List<RegionMaestrias> resumen)
    {
        regiones.Children.Clear();
        // 2.3: los logros que dan un punto de maestría y aún no tienes (de la enciclopedia y lo que llevas de cada logro)
        var porLogros = Estado.Catalogo is { } cat && Estado.Cuenta is { } cu
            ? Maestrias.LogrosDePuntos(cat, cu.LogrosHechos, cu.AvanceLogros) : new Dictionary<string, Maestrias.PuntosPorLogros>();
        foreach (var r in resumen)
        {
            var bloque = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            var abierta = _regionesAbiertas.Contains(r.Region);
            var cab = new DockPanel();
            var der = new TextBlock { Text = (r.Pistas.Count > 0 ? (r.Terminada ? "todo terminado" : $"{r.NivelesHechos}/{r.NivelesTotal} niveles") : "") + (r.SinGastar > 0 ? $" · {r.SinGastar} sin gastar" : ""),
                Foreground = (Brush)FindResource(r.SinGastar > 0 ? "Acento" : "Tenue"), Margin = new Thickness(8, 0, 0, 0) };
            DockPanel.SetDock(der, Dock.Right);
            cab.Children.Add(der);
            cab.Children.Add(new TextBlock { Text = (r.Pistas.Count > 0 ? (abierta ? "▾ " : "▸ ") : "") + NombreRegion(r.Region), FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            if (r.Pistas.Count > 0)
            {
                var region = r.Region;
                bloque.Children.Add(Clic.Boton(cab, () => { if (!_regionesAbiertas.Remove(region)) _regionesAbiertas.Add(region); PintarRegiones(regiones, resumen); },
                    $"{NombreRegion(r.Region)}: {(abierta ? "ocultar" : "ver")} sus pistas de maestría"));
                bloque.Children.Add(new ProgressBar { Maximum = Math.Max(1, r.NivelesTotal), Value = r.NivelesHechos, Height = 4, Margin = new Thickness(0, 3, 0, 3) });
            }
            else bloque.Children.Add(cab);

            // Lo que más importa: para qué te llegan los puntos, o qué te falta
            if (r.TeLlegaPara is { Count: > 0 } llega)
            {
                var n = llega[0];
                bloque.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = (Brush)FindResource("Acento"),
                    Text = $"Te llega para «{n.Pista.Nombre}: {n.Nivel.Nombre}» ({Puntos(n.Nivel.Puntos)}" + (n.Nivel.Exp > 0 ? $", {n.Nivel.Exp:N0} de experiencia" : "") + ")"
                        + (llega.Count > 1 ? (llega.Count == 2 ? ", o para otro nivel." : $", o para otros {llega.Count - 1} niveles.") : ".") });
            }
            else if (r.Pistas.Count > 0 && !r.Terminada)
            {
                var barato = r.Siguientes.OrderBy(x => x.Nivel.Puntos).First();
                bloque.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"),
                    Text = $"Lo más barato: «{barato.Pista.Nombre}: {barato.Nivel.Nombre}» ({Puntos(barato.Nivel.Puntos)}). Para terminar la región te faltan {Puntos(r.PuntosPorConseguir)} por conseguir." });
            }

            // 2.3: dónde conseguir más puntos (solo si aún te faltan para terminar la región)
            var logros = porLogros.GetValueOrDefault(r.Region);
            bool faltanPuntos = r.Pistas.Count > 0 && r.PuntosPorConseguir > 0;
            if (faltanPuntos && logros is { Quedan: > 0 })
            {
                var linea = new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("TextoTenue"),
                    Text = $"Para conseguir más: {(logros.Quedan == 1 ? "queda 1 logro que da" : $"quedan {logros.Quedan} logros que dan")} punto aquí"
                        + (logros.Cercanos.Count > 0 ? $"; el más cercano, «{logros.Cercanos[0].Logro.Nombre}» ({logros.Cercanos[0].Hechos}/{logros.Cercanos[0].Total})." : ".") };
                if (logros.Cercanos.Count > 0)
                {
                    var lid = logros.Cercanos[0].Logro.Id;
                    linea.Cursor = System.Windows.Input.Cursors.Hand;
                    bloque.Children.Add(Clic.Boton(linea, () => IrAComando("logro:" + lid), $"Abrir el logro «{logros.Cercanos[0].Logro.Nombre}»"));
                }
                else bloque.Children.Add(linea);
            }

            if (abierta && faltanPuntos && logros is { Cercanos.Count: > 1 })
            {
                bloque.Children.Add(new TextBlock { Text = "LOGROS QUE DAN PUNTO, LOS QUE TIENES MÁS CERCA", Style = (Style)FindResource("TextoTenue"), FontSize = 11,
                    FontWeight = FontWeights.SemiBold, Margin = new Thickness(14, 6, 0, 2) });
                foreach (var l in logros.Cercanos)
                {
                    var fila = FilaDoble("🏆 " + l.Logro.Nombre, $"{l.Hechos}/{l.Total}");
                    fila.Margin = new Thickness(14, 2, 0, 0);
                    fila.Cursor = System.Windows.Input.Cursors.Hand;
                    var lid = l.Logro.Id;
                    bloque.Children.Add(Clic.Boton(fila, () => IrAComando("logro:" + lid), $"Abrir el logro «{l.Logro.Nombre}» ({l.Hechos} de {l.Total})"));
                }
                bloque.Children.Add(new TextBlock { Text = "PISTAS", Style = (Style)FindResource("TextoTenue"), FontSize = 11,
                    FontWeight = FontWeights.SemiBold, Margin = new Thickness(14, 8, 0, 0) });
            }

            if (abierta)
                foreach (var (pista, hechos) in r.Pistas)
                {
                    var sig = hechos < pista.Niveles.Count ? pista.Niveles[hechos] : null;
                    var fila = FilaDoble(pista.Nombre, Maestrias.Avance(hechos, pista.Niveles.Count));
                    fila.Margin = new Thickness(14, 4, 0, 0);
                    bloque.Children.Add(fila);
                    if (sig is not null)
                        bloque.Children.Add(new TextBlock { Text = $"Siguiente: {sig.Nombre} · {Puntos(sig.Puntos)}" + (sig.Exp > 0 ? $" · {sig.Exp:N0} de experiencia" : ""),
                            Style = (Style)FindResource("TextoTenue"), FontSize = 11, Margin = new Thickness(14, 0, 0, 0), TextWrapping = TextWrapping.Wrap });
                }
            regiones.Children.Add(bloque);
        }
        regiones.Children.Add(new TextBlock { Style = (Style)FindResource("TextoTenue"), FontSize = 11, TextWrapping = TextWrapping.Wrap,
            Text = "La experiencia de la pista que entrenas no la da la API: «te llega» quiere decir que tienes los puntos. En el juego, panel de héroe (H) → Maestrías. "
                + "Casi todos los puntos salen de logros (los de cada expansión, también los de explorar sus mapas); unos pocos, de la historia." });
    }

    /// <summary>2.3: abre (en la tarjeta) la expansión con el logro que da punto que tienes más cerca, de las que aún te faltan.</summary>
    private void AbrirRegionConLogros()
    {
        if (Estado.Catalogo is not { } cat || Estado.Cuenta is not { } c || Maestrias.Ultimo(c.Cuenta) is not { } resumen) return;
        if (Maestrias.CasiParaElPlan(Maestrias.LogrosDePuntos(cat, c.LogrosHechos, c.AvanceLogros), resumen, 0) is { } x) _regionesAbiertas.Add(x.region);
        if (TabCuenta.IsChecked == true) PintarCuenta();
    }

    /// <summary>2.1: lleva a una tarjeta de Cuenta por el principio de su título (y la despliega si la plegaste).</summary>
    private void IrATarjetaCuenta()
    {
        if (_tarjetaCuentaPedida is not { } valor) return;
        Dispatcher.BeginInvoke(() =>
        {
            if (_tarjetaCuentaPedida != valor) return;
            _tarjetaCuentaPedida = null;
            if (Todos<TextBlock>(CuentaContenido).FirstOrDefault(t => t.IsVisible && t.Text.StartsWith(valor, StringComparison.OrdinalIgnoreCase)) is not { } titulo) return;
            if (A.TarjetasPlegadas.Remove(ClaveTarjeta(titulo.Text))) { A.Guardar(); _tarjetaCuentaPedida = valor; PintarCuenta(); return; }   // PintarCuenta vuelve a buscarla
            titulo.BringIntoView(new Rect(0, 0, 1, 260));
        }, DispatcherPriority.Loaded);
    }
}
