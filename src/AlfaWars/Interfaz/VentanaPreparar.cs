using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Interfaz;

/// <summary>
/// 3.4: la enciclopedia viene dentro de Alfa Wars, así que esto solo se ve si faltara.
/// 3.1: los datos, antes que nada. Mientras falta la enciclopedia (o se está descargando o actualizando), la ventana enseña
/// «Preparando Alfa Wars» con su avance y no deja usar nada más: antes podías lanzar comandos a mitad de la descarga y la app
/// se quedaba a medias. Se descarga sola al empezar (no hace falta pulsar nada) y se actualiza sola cuando toca.
/// </summary>
public partial class VentanaAlfa
{
    private bool _preparandoDatos;
    private readonly Dictionary<string, TextBlock> _pasosPrep = new();

    private static readonly (string clave, string texto)[] PasosPreparar =
    {
        ("enc", "La enciclopedia: objetos, recetas, logros y colecciones"),
        ("pub", "Maestrías, legendarias de la armería y nombres en inglés"),
    };

    /// <summary>Arranca la preparación si hace falta (al abrir la ventana y si falta la enciclopedia).</summary>
    private async Task PrepararDatos(bool forzar = false)
    {
        if (_preparandoDatos) return;
        _preparandoDatos = true;
        MostrarPreparando(true, "Preparando Alfa Wars");
        try
        {
            Paso("enc", "…");
            // La enciclopedia guardada la carga el panel al arrancar: se espera a esa carga (revisión 3.1: antes, 20 s a ciegas)
            if (Estado.CargaCatalogo is { } carga) { try { await carga; if (carga is Task<Catalogo?> { Result: { } ya }) Estado.Catalogo ??= ya; } catch { } }
            if (Estado.Catalogo is null && Catalogo.Descargando && !forzar) { try { await Catalogo.Descargar(new Progress<(string, double)>(_ => { })); } catch { } }
            if (Estado.Catalogo is null || forzar)
            {
                var prog = new Progress<(string fase, double avance)>(_ => { });   // el avance lo pinta AvancePreparando (antes, dos a la vez)
                void Reintento(int n) => Dispatcher.BeginInvoke(() => PrepFase.Text = $"Sin conexión o la API no responde: reintentando ({n} de 5)…");
                Catalogo.Reintento += Reintento;
                try { Estado.Catalogo = await Task.Run(() => Catalogo.Descargar(prog)); }   // si ya había una descarga en marcha, es la misma
                finally { Catalogo.Reintento -= Reintento; }
                Lista.ItemsSource = null;
                Estado.Avisar();
            }
            Paso("enc", "✓");
            Paso("pub", "…");
            PrepFase.Text = "Lo demás…";
            PrepBarra.Value = 0.9;
            var cat = Estado.Catalogo;
            // Lo público que usan las tarjetas, sin esperarlo (3.4): cada cosa lo reintenta luego
            _ = Task.WhenAll(
                Personajes.Fichas.PistasMaestria().ContinueWith(_ => { }),
                Personajes.Fichas.PiezasLegendarias().ContinueWith(_ => { }));
            Paso("pub", "✓");
            PrepBarra.Value = 1;
            MostrarPreparando(false);
            // Los nombres en inglés (para buscar en inglés), en segundo plano: tardan y no hacen falta para empezar
            if (cat is not null) _ = Task.Run(() => NombresIngles.ActualizarSiHaceFalta(cat.Fecha));
            // El asistente del primer uso, ya con los datos
            Asistente.Visibility = !A.AsistenteVisto && Estado.Cuenta is null ? Visibility.Visible : Visibility.Collapsed;
            if (Asistente.Visibility == Visibility.Visible) MostrarAsistente();
            Refrescar();
        }
        catch (Exception ex)
        {
            Registro.Escribir("Preparar: " + ex);
            PrepFase.Text = "No se pudo descargar: " + Textos.Error(ex) + ". Comprueba tu conexión y pulsa «Intentar otra vez».";
            PrepReintentar.Visibility = PrepEntrar.Visibility = Visibility.Visible;
            _errorDescarga = Textos.Error(ex);
            PieEstado.Text = "⚠ No se pudo descargar la enciclopedia: " + Textos.Error(ex);
            // Con una enciclopedia que ya tenías, se puede seguir usando: no se bloquea por una actualización fallida (y se dice abajo)
            if (Estado.Catalogo is not null) { MostrarPreparando(false); PintarCatalogo(); }
        }
        finally { _preparandoDatos = false; }
    }

    private async void PrepReintentar_Click(object s, RoutedEventArgs e)
    {
        PrepReintentar.Visibility = PrepEntrar.Visibility = Visibility.Collapsed;
        await PrepararDatos();
    }

    /// <summary>3.3: sin la enciclopedia también se puede jugar con las flechas: un fallo de la API ya no deja fuera.</summary>
    private void PrepEntrar_Click(object s, RoutedEventArgs e)
    {
        MostrarPreparando(false);
        Asistente.Visibility = !A.AsistenteVisto && Estado.Cuenta is null ? Visibility.Visible : Visibility.Collapsed;
        if (Asistente.Visibility == Visibility.Visible) MostrarAsistente();
        Refrescar(); PintarCatalogo();
    }

    /// <summary>Enseña u oculta la pantalla de preparación y bloquea (o desbloquea) todo lo demás.</summary>
    private void MostrarPreparando(bool si, string? titulo = null)
    {
        Preparando.Visibility = si ? Visibility.Visible : Visibility.Collapsed;
        Contenido.IsEnabled = Pestanas.IsEnabled = BuscarArriba.IsEnabled = BotonPaleta.IsEnabled = !si;
        if (!si) { CatBarra.Visibility = AsisBarra.Visibility = Visibility.Collapsed; }   // revisión 3.1: la barra de Inicio no se queda puesta
        if (si)
        {
            PrepReintentar.Visibility = PrepEntrar.Visibility = Visibility.Collapsed;
            if (_errorDescarga is null) PrepSub.Text = "Antes de nada, Alfa Wars descarga lo que necesita para funcionar. Solo la primera vez tarda unos minutos; después se actualiza solo.";
            if (Asistente.Visibility == Visibility.Visible) Asistente.Visibility = Visibility.Collapsed;
            if (Paleta.Visibility == Visibility.Visible) CerrarPaleta();
            if (_pasosPrep.Count == 0)
                foreach (var (clave, texto) in PasosPreparar)
                {
                    var t = new TextBlock { Text = "○  " + texto, Margin = new Thickness(0, 3, 0, 3), Foreground = (Brush)FindResource("Tenue") };
                    _pasosPrep[clave] = t;
                    PrepPasos.Children.Add(t);
                }
        }
    }

    private void Paso(string clave, string estado)
    {
        if (!_pasosPrep.TryGetValue(clave, out var t)) return;
        var texto = PasosPreparar.First(p => p.clave == clave).texto;
        t.Text = (estado == "✓" ? "✔  " : estado == "…" ? "⟳  " : "○  ") + texto;
        t.Foreground = (Brush)FindResource(estado == "✓" ? "Acento" : estado == "…" ? "Texto" : "Tenue");
    }

    /// <summary>Una actualización de la enciclopedia en segundo plano (la semanal): también bloquea mientras dura, con su avance.</summary>
    private void AvancePreparando(string fase, double avance)
    {
        if (!_preparandoDatos && Preparando.Visibility != Visibility.Visible)
        {
            MostrarPreparando(true);
            PrepSub.Text = "Alfa Wars está actualizando sus datos (objetos, precios de vendedores, recetas…). Enseguida puedes seguir.";
            Paso("enc", "…");
        }
        PrepFase.Text = $"{fase}… {avance:P0}";
        PrepBarra.Value = avance;
    }

    private void FinPreparando()
    {
        if (_preparandoDatos) return;   // la preparación completa lo cierra ella
        if (Preparando.Visibility == Visibility.Visible && Estado.Catalogo is not null) { Paso("enc", "✓"); MostrarPreparando(false); Refrescar(); }
    }
}
