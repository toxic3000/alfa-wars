using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Exploracion;
using Calendario = AlfaWars.Eventos.Calendario;

namespace AlfaWars.Interfaz;

/// <summary>
/// 1.1: «en este mapa»: lo que te queda en el mapa donde estás (la próxima meta, tus desafíos de héroe con este personaje, lo que
/// marcaste explorando y las percepciones de dominio). En el vestíbulo de los fractales, los fractales del día.
/// Cambia sola al entrar en otro mapa. Nunca dice el nombre del personaje.
/// </summary>
public partial class Panel
{
    private string _firmaMapa = "";
    private (string personaje, DateTime fecha, HashSet<int>? hechos)? _desafios;
    private bool _pidiendoDesafios;

    private void PintarMapa(DateTime ahora)
    {
        var j = _jugador;
        if (!_ajustes.PanelVerMapa || _ajustes.PanelCompacto || j is null) { Ocultar(); return; }
        string titulo;
        var lineas = new List<(string texto, bool tenue)>();
        if (j.MapaId == Fractales.MapaVestibulo && Fractales.Hoy(ahora) is { } hoy)
        {
            titulo = "FRACTALES DE HOY";
            foreach (var f in hoy.t4) lineas.Add(($"◆ {f.Nombre} · escala {f.Escala} · agonía {f.Agonia}", false));
            lineas.Add(("Recomendados: " + string.Join(" · ", hoy.recomendados.Select(f => $"{f.Escala} {f.Nombre.Replace("Fractal ", "")}")), true));
        }
        else
        {
            var mapa = Mapas.Buscar(j.MapaId);
            var nombre = Calendario.MapaPorId(j.MapaId) ?? mapa?.Nombre;
            if (nombre is null) { Ocultar(); return; }
            titulo = "EN ESTE MAPA · " + nombre.ToUpperInvariant();
            // La próxima meta (o la que está en marcha) de este mapa
            if (Calendario.Proximos(ahora, 3).Where(o => !Calendario.EsRelleno(o.Fase) && Calendario.Lugar(o.Fase.Chat)?.mapa == nombre).OrderBy(o => o.InicioUtc).FirstOrDefault() is { } meta)
            {
                var cuando = meta.EnCurso(ahora) ? "ahora" : $"en {Math.Max(1, (int)Math.Round((meta.InicioUtc - ahora).TotalMinutes))} min ({meta.InicioUtc.ToLocalTime():HH:mm})";
                lineas.Add(($"⏰ {Calendario.Nombre(meta.Fase, _ajustes.NombresEnIngles)} · {cuando}" + (Calendario.Hecho(meta) ? " · ✔ ya hoy" : ""), false));
            }
            if (mapa is not null && Mapas.PuntosEnCache(mapa.Id) is { } puntos)
            {
                var desafios = puntos.Where(p => p.Tipo == TipoPunto.Desafio).ToList();
                // Solo con los números estables de la API (los puntos guardados por versiones antiguas usaban otro número y saldría «0 / N»)
                if (desafios.Count > 0 && desafios.All(x => x.Id >= 1_000_000))
                {
                    PedirDesafios(j.Personaje);
                    if (_desafios is { hechos: { } h } d && d.personaje == j.Personaje)
                    {
                        int hechos = desafios.Count(x => h.Contains(x.Id));
                        lineas.Add((hechos >= desafios.Count ? $"✔ Desafíos de héroe: {hechos} / {desafios.Count} con este personaje"
                            : $"Desafíos de héroe: {hechos} / {desafios.Count} con este personaje (te faltan {desafios.Count - hechos})", hechos >= desafios.Count));
                    }
                }
                var (marcados, total) = Explorador.Cuenta(mapa.Id, puntos);
                if (total > 0 && (marcados > 0 || Explorador.Activo)) lineas.Add(($"Exploración: {marcados} / {total} marcados", true));
                int maestria = puntos.Count(p => p.Tipo == TipoPunto.Maestria);
                if (maestria > 0) lineas.Add(($"{Textos.N(maestria, "percepción de dominio", "percepciones de dominio")} en este mapa", true));
            }
        }
        if (lineas.Count == 0) { Ocultar(); return; }
        var firma = titulo + "\n" + string.Join("\n", lineas.Select(l => l.texto));
        CajaMapa.Visibility = Visibility.Visible;
        if (firma == _firmaMapa) return;   // solo se rehace si cambia algo (se mira cada 5 s)
        _firmaMapa = firma;
        TituloMapa.Text = titulo;
        ListaMapa.Children.Clear();
        foreach (var (texto, tenue) in lineas)
            ListaMapa.Children.Add(new TextBlock { Text = texto, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 1), Foreground = (Brush)FindResource(tenue ? "Tenue" : "Texto") });

        void Ocultar() { if (CajaMapa.Visibility != Visibility.Collapsed) CajaMapa.Visibility = Visibility.Collapsed; _firmaMapa = ""; }
    }

    /// <summary>Los desafíos de héroe del personaje: se piden a la API como mucho cada 5 minutos (y al cambiar de personaje).</summary>
    private async void PedirDesafios(string personaje)
    {
        // Sin los permisos «characters» y «progression» la API da 403 (y se olvidarían los permisos de la clave): ni se pide
        if (_pidiendoDesafios || AlfaWars.Estado.Cuenta is not { } c || !c.PermisosClave.Contains("characters") || !c.PermisosClave.Contains("progression")) return;
        if (_desafios is { } d && d.personaje == personaje && DateTime.UtcNow - d.fecha < TimeSpan.FromMinutes(5)) return;
        _pidiendoDesafios = true;
        try { _desafios = (personaje, DateTime.UtcNow, await Api.ClienteGw2.DesafiosHechos(personaje)); }
        finally { _pidiendoDesafios = false; }
    }
}
