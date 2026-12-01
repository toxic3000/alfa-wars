using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Interfaz;

/// <summary>
/// 1.7: el seguimiento de tu cuenta: cuánto has avanzado en 7, 30 o 90 días (puntos de logro, oro, karma, laureles, aclamación astral,
/// logros, rango de McM, fractales y horas), con una gráfica, y la lista de lo que has conseguido con Alfa Wars.
/// </summary>
public partial class VentanaAlfa
{
    private int _diasProgreso = 7;
    private string _datoProgreso = "Puntos";

    private static readonly (string clave, string nombre, Func<Instantanea, double?> valor, bool oro)[] Medidas =
    {
        ("Puntos", "Puntos de logro", i => i.Puntos, false), ("Logros", "Logros hechos", i => i.Logros, false),
        ("Oro", "Oro", i => i.Oro, true), ("Karma", "Karma", i => i.Karma, false), ("Laureles", "Laureles", i => i.Laureles, false),
        ("Aclamacion", "Aclamación astral", i => i.Aclamacion, false), ("RangoMcM", "Rango de McM", i => i.RangoMcM, false),
        ("Fractales", "Nivel de fractales", i => i.Fractales, false), ("Maestria", "Puntos de maestría", i => i.Maestria, false),
        ("Legendarias", "Legendarias en la armería", i => i.Legendarias, false),
        ("Horas", "Horas jugadas", i => i.Horas, false),
    };

    private Border? _bordeProgreso;

    /// <summary>1.9: cambiar el rango o la cifra rehace solo esta tarjeta (antes, toda la pestaña Cuenta: se perdía el cálculo del Bazar y el sitio).</summary>
    private void RehacerProgreso()
    {
        if (_bordeProgreso?.Parent is not System.Windows.Controls.Panel padre) { PintarCuenta(); return; }
        int i = padre.Children.IndexOf(_bordeProgreso);
        var nueva = TarjetaProgreso();
        padre.Children.RemoveAt(i);
        padre.Children.Insert(i, nueva);
    }

    private Border TarjetaProgreso() => _bordeProgreso = ConstruirProgreso();

    private Border ConstruirProgreso()
    {
        var s = new StackPanel();
        var dias = Instantaneas.DeLaCuenta(Estado.Cuenta?.Cuenta ?? "");   // solo esta cuenta: si cambias de clave, no se mezclan
        if (dias.Count < 2)
        {
            s.Children.Add(Linea("Cada día que abras Alfa Wars se guarda una foto de tu cuenta (puntos de logro, oro, karma, laureles…). A partir de mañana verás aquí cuánto avanzas."));
            return Tarjeta("TU PROGRESO", s);
        }
        var hoy = DateTime.Now;
        var ultimo = dias.Last();
        // 7, 30 o 90 días
        var rango = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        foreach (var n in new[] { 7, 30, 90 })
        {
            var b = new RadioButton { Content = n == 7 ? "7 días" : n == 30 ? "30 días" : "90 días", GroupName = "DiasProgreso", Style = (Style)FindResource("Pestana"), IsChecked = _diasProgreso == n, Margin = new Thickness(0, 0, 6, 0) };
            b.Click += (_, _) => { _diasProgreso = n; RehacerProgreso(); };
            rango.Children.Add(b);
        }
        s.Children.Add(rango);
        if (Instantaneas.Hace(dias, hoy, _diasProgreso) is not { } antes) return Tarjeta("TU PROGRESO", s);
        int desde = (int)(hoy.Date - antes.dia).TotalDays;
        s.Children.Add(new TextBlock { Text = desde < _diasProgreso ? $"Desde el {antes.dia:dd/MM} (el primer día guardado, hace {Textos.N(desde, "día", "días")})" : $"En los últimos {desde} días",
            Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 0, 0, 6) });
        var cifras = new RejillaAdaptable { Columnas = 3 };
        foreach (var (clave, nombre, valor, oro) in Medidas)
        {
            // Sin el permiso «wallet» en alguno de los dos días, lo de la cartera no se compara
            if (valor(ultimo.Value) is not double v1 || valor(antes.foto) is not double v0) continue;
            double d = v1 - v0;
            string texto = oro ? (d >= 0 ? "+" : "−") + GeneradorRuta.Moneda((long)Math.Abs(d)) : (d >= 0 ? "+" : "−") + Math.Abs(d).ToString("N0");
            var f = FilaDoble(nombre + (clave == _datoProgreso ? "  ◂" : ""), d == 0 ? "=" : texto);
            f.Cursor = System.Windows.Input.Cursors.Hand;
            f.ToolTip = "Ver su gráfica";
            f.MouseLeftButtonUp += (_, _) => { _datoProgreso = clave; RehacerProgreso(); };
            f.Margin = new Thickness(0, 0, 12, 4);
            cifras.Children.Add(f);
        }
        s.Children.Add(cifras);
        // La gráfica de la medida elegida
        var medida = Medidas.First(m => m.clave == _datoProgreso);
        var desdeClave = antes.dia.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var g = new Grafica
        {
            Puntos = dias.Where(x => string.CompareOrdinal(x.Key, desdeClave) >= 0 && medida.valor(x.Value) is not null)
                .Select(x => (Fechas.Dia(x.Key), medida.valor(x.Value)!.Value)).ToList(),
            Formato = medida.oro ? v => GeneradorRuta.Moneda((long)v) : v => v.ToString("N0"),
            Margin = new Thickness(0, 6, 0, 0),
        };
        s.Children.Add(new TextBlock { Text = medida.nombre.ToUpperInvariant(), Style = (Style)FindResource("Etiqueta"), Margin = new Thickness(0, 8, 0, 0) });
        s.Children.Add(g);
        s.Children.Add(new TextBlock { Text = "Una foto al día de tu cuenta, guardada en tu PC. Pulsa una cifra para ver su gráfica.", Style = (Style)FindResource("TextoTenue"), Margin = new Thickness(0, 4, 0, 0) });
        return Tarjeta("TU PROGRESO", s);
    }

    /// <summary>Lo que conseguiste siguiéndolo con Alfa Wars, con cuánto tardaste (se queda aunque lo dejes de seguir).</summary>
    private Border? TarjetaLogrados()
    {
        if (A.Logrados.Count == 0) return null;
        var s = new StackPanel();
        foreach (var l in A.Logrados.OrderByDescending(l => l.Hasta).Take(15))
            s.Children.Add(FilaDoble($"🏆 {l.Nombre}" + (l.Desde is DateTime d ? $" · en {Textos.N(Math.Max(1, (int)Math.Ceiling((l.Hasta - d).TotalDays)), "día", "días")}" : ""),
                l.Hasta.ToString("dd/MM/yyyy")));
        if (A.Logrados.Count > 15) s.Children.Add(Linea($"…y {A.Logrados.Count - 15} más."));
        return Tarjeta($"CONSEGUIDOS ({A.Logrados.Count})", s);
    }
}
