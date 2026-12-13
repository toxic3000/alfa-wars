using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AlfaWars.Exploracion;

namespace AlfaWars.Interfaz;

public sealed record MapaVM(MapaInfo Mapa, string Nombre, string Detalle, double Avance, string Porcentaje)
{
    public override string ToString() => $"{Nombre}, {Detalle}" + (Porcentaje.Length > 0 ? $", {Porcentaje}" : "");
}
public sealed record PuntoVM(Punto Punto, bool Hecho, string Icono, Brush Color, string Nombre, string Tipo, string Chat)
{
    public override string ToString() => $"{Nombre}, {Tipo}" + (Hecho ? ", hecho" : "");
}

/// <summary>Pestaña Guías: el explorador de mapas.</summary>
public partial class VentanaAlfa
{
    private List<MapaInfo> _mapas = new();
    private MapaInfo? _mapaFicha;
    private List<Punto> _puntosFicha = new();
    private bool _llenandoRegiones;

    private static readonly Dictionary<TipoPunto, string> ColorTipo = new()
    {
        // 3.3: los mismos que dentro del juego y en el mapa
        [TipoPunto.PuntoRuta] = VisualRuta.Color(TipoPunto.PuntoRuta), [TipoPunto.Interes] = VisualRuta.Color(TipoPunto.Interes), [TipoPunto.Vista] = VisualRuta.Color(TipoPunto.Vista),
        [TipoPunto.Corazon] = VisualRuta.Color(TipoPunto.Corazon), [TipoPunto.Desafio] = VisualRuta.Color(TipoPunto.Desafio), [TipoPunto.Maestria] = VisualRuta.Color(TipoPunto.Maestria),
    };

    private int? _mapaPedido;

    /// <summary>Abre Guías con ese mapa elegido (desde la paleta Ctrl+K).</summary>
    internal void AbrirMapa(int id)
    {
        VerMisiones(false);
        _mapaPedido = id;
        if (TabGuias.IsChecked == true) _ = PintarMapas(); else TabGuias.IsChecked = true;
    }

    private async Task PintarMapas()
    {
        _ = LeerHechos();   // 3.3
        ChkExplorarSolo.IsChecked = A.ExplorarAlEntrar;
        ChkOfrecer.IsChecked = !A.ExplorarAlEntrar && A.OfrecerExploracion;
        ExpNada.IsChecked = !A.ExplorarAlEntrar && !A.OfrecerExploracion;
        if (_mapas.Count == 0)
        {
            MapasResumen.Text = "Cargando mapas…";
            try { _mapas = await Mapas.Lista(); }
            catch (Exception ex) { MapasResumen.Text = "No se pudo leer la lista de mapas: " + Textos.Error(ex); Api.Registro.Escribir("Mapas: " + ex.Message); return; }
            _llenandoRegiones = true;
            FiltroRegion.ItemsSource = new[] { "Todas las regiones" }.Concat(_mapas.Select(m => m.Region).Where(r => r.Length > 0).Distinct()).ToList();
            FiltroRegion.SelectedIndex = 0;
            _llenandoRegiones = false;
        }
        FiltrarMapas();
        // Desde la paleta Ctrl+K: ese mapa, quitando los filtros si lo escondían
        if (_mapaPedido is int pedido)
        {
            _mapaPedido = null;
            var lista = (List<MapaVM>)ListaMapas.ItemsSource;
            if (lista.All(v => v.Mapa.Id != pedido))
            {
                BuscarMapa.Text = ""; MapaMiNivel.IsChecked = false;
                _llenandoRegiones = true; FiltroRegion.SelectedIndex = 0; _llenandoRegiones = false;
                FiltrarMapas(); lista = (List<MapaVM>)ListaMapas.ItemsSource;
            }
            if (lista.FirstOrDefault(v => v.Mapa.Id == pedido) is { } elegido) { ListaMapas.SelectedItem = elegido; ListaMapas.ScrollIntoView(elegido); }
            return;
        }
        // Al abrir la pestaña: el mapa en el que estás, o el que exploras
        var actual = Estado.Jugador?.MapaId is uint j && j > 0 ? _mapas.FirstOrDefault(m => Mapas.Es(j, m.Id)) : null;   // 0.9.13: otra versión del mapa también
        actual ??= Explorador.Mapa;
        if (_mapaFicha is null && actual is not null)
            ListaMapas.SelectedItem = ((List<MapaVM>)ListaMapas.ItemsSource).FirstOrDefault(v => v.Mapa.Id == actual.Id);
    }

    private void FiltrarMapas()
    {
        var t = BuscarMapa.Text.Trim();
        var cmp = CultureInfo.InvariantCulture.CompareInfo;
        string? region = FiltroRegion.SelectedIndex > 0 ? (string)FiltroRegion.SelectedItem : null;
        int nivel = Estado.Cuenta?.Personajes.FirstOrDefault(p => p.Nombre == Explorador.Personaje)?.Nivel ?? 80;
        var enJuego = Estado.Jugador?.MapaId;
        var lista = _mapas.Where(m => !m.Nombre.Contains("(públic") && (t.Length == 0 || cmp.IndexOf(m.Nombre, t, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
                                      && (region is null || m.Region == region)
                                      && (MapaMiNivel.IsChecked != true || (m.NivelMin <= nivel && m.NivelMax >= Math.Min(nivel, 80) - 15)))
            .Select(m =>
            {
                var puntos = Mapas.PuntosEnCache(m.Id);
                var (h, total) = puntos is null ? (0, 0) : Explorador.Cuenta(m.Id, puntos);
                double av = total == 0 ? 0 : h / (double)total;
                bool completo = Explorador.Completo(m.Id);   // 3.6: también sin haber abierto el mapa aquí
                if (completo && total == 0) { av = 1; total = -1; }
                string niveles = m.NivelMin == m.NivelMax ? $"nivel {m.NivelMax}" : $"niveles {m.NivelMin}–{m.NivelMax}";
                return new MapaVM(m, (enJuego is uint ej && Mapas.Es(ej, m.Id) ? "📍 " : "") + (Explorador.Mapa?.Id == m.Id ? "▶ " : "") + m.Nombre,
                    $"{m.Region} · {niveles}" + (total > 0 ? $" · {h}/{total}" : completo ? " · completo" : ""), av, total == 0 ? "" : av >= 1 ? "✔" : $"{Math.Floor(av * 100):0} %");   // 199 de 200 es 99 %, no «100 %» sin ✔
            }).ToList();
        var antes = _mapaFicha?.Id;
        ListaMapas.ItemsSource = lista;
        if (!_verMisiones) MapasResumen.Text = $"{Textos.N(lista.Count, "mapa", "mapas")}" + (Explorador.Personaje == "(sin personaje)" ? " · el progreso se guarda por personaje: abre el juego" : $" · progreso de {Datos.Privacidad.Personaje(Explorador.Personaje)}");
        if (antes is int a) ListaMapas.SelectedItem = lista.FirstOrDefault(v => v.Mapa.Id == a);
    }

    private void BuscarMapa_Cambio(object s, TextChangedEventArgs e)
    {
        PistaMapa.Visibility = BuscarMapa.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        if (_verMisiones) FiltrarMisiones(); else if (_mapas.Count > 0) FiltrarMapas();
    }
    private void FiltroMapa_Click(object s, RoutedEventArgs e) => FiltrarMapas();
    private void FiltroRegion_Cambio(object s, SelectionChangedEventArgs e) { if (!_llenandoRegiones && _mapas.Count > 0) FiltrarMapas(); }

    private async void ListaMapas_Cambio(object s, SelectionChangedEventArgs e)
    {
        if (ListaMapas.SelectedItem is not MapaVM v || _verMisiones) return;
        _mapaFicha = v.Mapa;
        MapaVacio.Visibility = Visibility.Collapsed;
        MapaFicha.Visibility = Visibility.Visible;
        MapaNombre.Text = v.Mapa.Nombre;
        MapaRegion.Text = v.Mapa.Region.ToUpperInvariant();
        MapaInfoTexto.Text = "Cargando los puntos del mapa…";
        _puntosFicha = await Mapas.Puntos(v.Mapa);
        if (_mapaFicha?.Id != v.Mapa.Id) return;
        PintarFichaMapa();
        FiltrarMapas();   // ya se conoce el progreso de este mapa
    }

    private void PintarFichaMapa()
    {
        if (_verMisiones) { PintarFichaMision(); return; }
        if (_mapaFicha is not { } m) return;
        MapaNombre.Text = m.Nombre; MapaRegion.Text = m.Region.ToUpperInvariant();
        // 3.3: hecho es también lo que la API dice que tienes (puntos de héroe y de dominio)
        var hechos = _puntosFicha.Where(p => Explorador.EstaHecho(m.Id, p)).Select(p => p.Clave).ToHashSet();
        var enRuta = _puntosFicha.Where(p => Explorador.EnRuta(_modoFicha, p.Tipo)).ToList();
        int h = enRuta.Count(p => hechos.Contains(p.Clave)), total = enRuta.Count;
        var orden = Mapas.Ordenar(enRuta.Where(p => !hechos.Contains(p.Clave)).ToList(), null);
        double metros = Mapas.Metros(orden);
        MapaInfoTexto.Text = _puntosFicha.Count == 0
            ? "Este mapa no tiene nada que explorar, o no se pudo leer ahora (¿sin conexión?): elígelo otra vez para reintentar."
            : total == 0 ? $"Aquí no hay {Explorador.NombreModo(_modoFicha).ToLowerInvariant()}" : TextoRuta(total - h, metros);
        MapaBarra.Value = total == 0 ? 0 : h / (double)total;
        // 3.6: un mapa que ya tienes al 100 % no se pide; si no cuadra con el juego, se puede decir
        var porQue = Explorador.PorQueCompleto(m.Id);
        if (porQue is not null && _puntosFicha.Count > 0)
            MapaInfoTexto.Text = $"✔ Lo tienes completo ({porQue}). Si en el juego aún te falta algo, pulsa «Aún me falta algo».";
        else if (Explorador.Sugerido(m.Id) && _puntosFicha.Count > 0)   // 3.8: los logros son de la cuenta: solo se pregunta
            MapaInfoTexto.Text += $". Según tus logros (de toda la cuenta), ya exploraste sus zonas: si {(Explorador.Personaje == "(sin personaje)" ? "este personaje" : Datos.Privacidad.Personaje(Explorador.Personaje))} lo tiene completo, pulsa «Ya lo tengo al 100 %».";
        BotonCompleto.Content = porQue is null ? "✔ Ya lo tengo al 100 %" : "Aún me falta algo";
        BotonCompleto.ToolTip = porQue is null ? "Si en el juego ya tienes este mapa completo, no te lo vuelvo a pedir con este personaje"
            : "Vuelve a contar los puntos de este mapa como pendientes";
        BotonGuiar.Content = Explorador.Mapa?.Id == m.Id && Explorador.Modo == _modoFicha ? "✔  Guiando en el juego" : "▶  Guiarme";
        PintarRutaFicha(m);

        // Chips por tipo: clic para incluirlo o quitarlo de la ruta
        MapaTipos.Children.Clear();
        foreach (var g in _puntosFicha.Where(p => p.Tipo != TipoPunto.Maestria).GroupBy(p => p.Tipo).OrderBy(g => g.Key))
        {
            bool incluido = Explorador.Incluido(g.Key);
            int hh = g.Count(p => hechos.Contains(p.Clave));
            var b = new Button
            {
                Content = $"{g.First().Icono}  {Punto.NombreTipo(g.Key, true)}  {hh}/{g.Count()}", Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 6),
                Foreground = Textos.Pincel(incluido ? ColorTipo[g.Key] : "#5A635A"), ToolTip = incluido ? "Clic para quitarlos de la ruta" : "Clic para incluirlos en la ruta",
            };
            var tipo = g.Key;
            b.Click += (_, _) =>
            {
                if (!A.TiposOcultos.Remove(tipo.ToString())) A.TiposOcultos.Add(tipo.ToString());
                A.Guardar();
                if (Explorador.Activo) Explorador.Recalcular(Explorador.Todos);
                PintarFichaMapa(); FiltrarMapas();
            };
            MapaTipos.Children.Add(b);
        }

        bool Va(Punto p) => Explorador.EnRuta(_modoFicha, p.Tipo);
        var visibles = orden.Concat(_puntosFicha.Where(p => Va(p) && hechos.Contains(p.Clave))).Concat(_puntosFicha.Where(p => !Va(p)));
        ListaPuntos.ItemsSource = visibles.Select(p => new PuntoVM(p, hechos.Contains(p.Clave) && !Explorador.EsDuda(m.Id, p), p.Icono,
            Textos.Pincel(Va(p) ? ColorTipo[p.Tipo] : "#5A635A"),
            p.Nombre, Punto.NombreTipo(p.Tipo) + (p.Nivel > 0 ? $" · nivel {p.Nivel}" : "") + (Va(p) ? "" : " · fuera de la ruta")
                + (Explorador.EsDuda(m.Id, p) ? " · ¿hecho? Lo di por hecho al pasar: márcalo si lo hiciste" : ""),
            p.Chat ?? "")).ToList();
    }

    private async void GuiarMapa_Click(object s, RoutedEventArgs e)
    {
        if (_verMisiones)
        {
            if (_misionFicha is { } q) PieEstado.Text = Explorador.IniciarMision(q) ? $"Te guío hasta «{q.Nombre}»: entra al juego y sigue las flechas" : "No se sabe dónde se hace esa misión";
            PintarFichaMision();
            return;
        }
        if (_mapaFicha is null) return;
        // 0.9.13: si no se pudieron leer sus puntos (sin conexión), se dice (antes decía «Guiando» sin hacer nada)
        var mapa = _mapaFicha;
        var r = await Explorador.Iniciar(mapa, _modoFicha);
        // 0.9.16: null = elegiste otro mientras se descargaba (no es «sin conexión»)
        if (r is not null) PieEstado.Text = r == true ? $"Te guío por «{mapa.Nombre}»: entra al juego y sigue las flechas"
            : $"No se pudieron leer los puntos de «{mapa.Nombre}» (¿sin conexión?). Prueba otra vez en un rato.";
        PintarFichaMapa(); FiltrarMapas();
    }

    /// <summary>3.6: «Ya lo tengo al 100 %» / «Aún me falta algo», para el personaje de ahora.</summary>
    private void MapaCompletoFicha_Click(object s, RoutedEventArgs e)
    {
        if (_mapaFicha is not { } m) return;
        bool completo = Explorador.PorQueCompleto(m.Id) is null;
        Explorador.MarcarCompleto(m.Id, completo);
        PieEstado.Text = completo ? $"✔ {m.Nombre}: lo das por completo; no te lo vuelvo a pedir con este personaje" : $"{m.Nombre}: vuelvo a contar lo que te falta";
        PintarFichaMapa(); FiltrarMapas();
    }

    private void ReiniciarMapa_Click(object s, RoutedEventArgs e)
    {
        if (_mapaFicha is null) return;
        var para = Explorador.Personaje == "(sin personaje)" ? "" : $" para {Datos.Privacidad.Personaje(Explorador.Personaje)}";
        if (MessageBox.Show(this, $"¿Borrar los puntos que marcaste en {_mapaFicha.Nombre}{para}? No se puede deshacer.", "Alfa Wars",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        Explorador.Reiniciar(_mapaFicha.Id);
        PintarFichaMapa(); FiltrarMapas();
    }

    private void CopiarRutas_Click(object s, RoutedEventArgs e)
    {
        if (_mapaFicha is null) return;
        var wps = _puntosFicha.Where(p => p.Tipo == TipoPunto.PuntoRuta && p.Chat is not null).ToList();
        if (wps.Count == 0) { PieEstado.Text = $"{_mapaFicha.Nombre} no tiene puntos de ruta con código de chat"; return; }
        // El chat del juego admite unos 199 caracteres: se copian en tandas que quepan, y cada clic copia la siguiente
        // (antes se copiaban todos juntos y al pegarlos se perdía el final)
        var tandas = Tandas(wps.Select(p => p.Chat!), 199);
        if (_tandaMapa != _mapaFicha.Id || _tanda >= tandas.Count) { _tandaMapa = _mapaFicha.Id; _tanda = 0; }
        var texto = tandas[_tanda];
        int n = texto.Split(' ').Length;
        PieEstado.Text = !Textos.Copiar(texto) ? "No se pudo copiar: otro programa está usando el portapapeles. Prueba otra vez."
            : tandas.Count == 1 ? $"Copiado{(n == 1 ? "" : "s")} {Textos.N(n, "punto de ruta", "puntos de ruta")} de {_mapaFicha.Nombre}"
            : $"Copiada la tanda {_tanda + 1} de {tandas.Count} ({Textos.N(n, "punto de ruta", "puntos de ruta")}): pégala en el chat y vuelve a pulsar para la siguiente";
        _tanda++;
    }

    private int _tandaMapa, _tanda;

    /// <summary>Junta códigos separados por espacios sin pasar de <paramref name="maximo"/> caracteres por tanda.</summary>
    internal static List<string> Tandas(IEnumerable<string> codigos, int maximo)
    {
        var r = new List<string>(); var actual = new System.Text.StringBuilder();
        foreach (var c in codigos)
        {
            if (actual.Length > 0 && actual.Length + 1 + c.Length > maximo) { r.Add(actual.ToString()); actual.Clear(); }
            if (actual.Length > 0) actual.Append(' ');
            actual.Append(c);
        }
        if (actual.Length > 0) r.Add(actual.ToString());
        return r;
    }

    private void PuntoHecho_Click(object s, RoutedEventArgs e)
    {
        if (_mapaFicha is null || s is not CheckBox { Tag: PuntoVM v } c) return;
        Explorador.MarcarEn(_mapaFicha.Id, v.Punto, c.IsChecked == true);
        PintarFichaMapa(); FiltrarMapas();
    }

    private void Punto_DobleClic(object s, MouseButtonEventArgs e)
    {
        if (ListaPuntos.SelectedItem is PuntoVM { Chat.Length: > 0 } v)
        {
            Textos.Copiar(v.Chat);
            PieEstado.Text = $"Copiado {v.Nombre}: {v.Chat} (pégalo en el chat del juego)";
        }
    }

    private void AjExplorar_Click(object s, RoutedEventArgs e)
    {
        A.OfrecerExploracion = ChkOfrecer.IsChecked == true;
        A.ExplorarAlEntrar = ChkExplorarSolo.IsChecked == true;
        A.Guardar();
    }
}
