using System.Diagnostics;
using System.Windows;
using AlfaWars.Datos;

namespace AlfaWars.Interfaz;

/// <summary>3.2: el aviso de versión nueva arriba de la ventana: «Actualizar ahora» la descarga de GitHub y la instala encima.</summary>
public partial class VentanaAlfa
{
    private NuevaVersion? _nueva;
    private bool _actualizando;

    /// <summary>Mira si hay versión nueva (si lo tienes activado y hace más de 6 h de la última vez) y la avisa arriba.</summary>
    private async Task BuscarVersionNueva(bool siempre = false)
    {
        if (!siempre && !Actualizaciones.TocaBuscar(A.BuscarActualizaciones, A.UltimaBusquedaVersion, DateTime.Now)) return;
        A.UltimaBusquedaVersion = DateTime.Now; A.Guardar();
        var v = await Actualizaciones.Buscar();
        if (siempre) PieEstado.Text = v is null ? $"✔ Tienes la última versión ({Actualizaciones.Actual})" : $"Hay una versión nueva: {v.Version}";
        if (v is null || (!siempre && A.VersionDescartada == v.Version.ToString())) return;
        _nueva = v;
        VersionTitulo.Text = $"🐺 Hay una versión nueva de Alfa Wars: {v.Version} (tienes la {Actualizaciones.Actual})";
        VersionDetalle.Text = $"Se descarga de GitHub ({v.Tamano / 1_048_576} MB) y se instala encima: tus datos, tu clave y tus opciones se quedan. Alfa Wars se cierra y se vuelve a abrir sola.";
        VersionBarra.Visibility = Visibility.Collapsed;
        VersionActualizar.IsEnabled = true;
        BarraVersion.Visibility = Visibility.Visible;
    }

    private async void VersionActualizar_Click(object s, RoutedEventArgs e)
    {
        if (_nueva is not { } v || _actualizando) return;
        _actualizando = true; VersionActualizar.IsEnabled = false;
        VersionBarra.Visibility = Visibility.Visible; VersionBarra.Value = 0;
        try
        {
            VersionDetalle.Text = "Descargando el instalador…";
            var exe = await Actualizaciones.Descargar(v, new Progress<double>(p => { VersionBarra.Value = p; VersionDetalle.Text = $"Descargando el instalador… {p:P0}"; }));
            VersionDetalle.Text = "Instalando: Alfa Wars se cierra y se vuelve a abrir en unos segundos…";
            Guias.Progreso.GuardarPendiente();
            // Si todo va bien, el instalador cierra esta Alfa Wars y no se llega a lo de abajo. Si sigue aquí y el instalador acabó
            // mal (carpeta que no es de Alfa Wars, poco espacio…), se dice en vez de quedarse en «Instalando…» para siempre.
            using var p = Actualizaciones.Instalar(exe);
            await p.WaitForExitAsync();
            if (p.ExitCode != 0) throw new InvalidOperationException($"el instalador no pudo terminar (código {p.ExitCode}); mira el registro en Ajustes → Diagnóstico");
        }
        catch (Exception ex)
        {
            Api.Registro.Escribir("Actualizar: " + ex);
            VersionDetalle.Text = "No se pudo actualizar: " + Textos.Error(ex) + ". Puedes descargarla tú desde «Novedades».";
            VersionBarra.Visibility = Visibility.Collapsed;
            VersionActualizar.IsEnabled = true;
        }
        finally { _actualizando = false; }
    }

    private void VersionNovedades_Click(object s, RoutedEventArgs e)
    {
        var url = _nueva is { } v ? $"https://github.com/{Actualizaciones.Repositorio}/releases/tag/{v.Etiqueta}" : Actualizaciones.Pagina;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }

    /// <summary>Ajustes → Salud de Alfa Wars: cada comprobación con ✔ o ⚠ (lo que no va bien, en ámbar y con qué hacer).</summary>
    private void PintarSalud()
    {
        SaludLista.Children.Clear();
        ChkBuscarVersiones.IsChecked = A.BuscarActualizaciones;
        PintarVolver();
        List<PuntoSalud> puntos;
        try { puntos = Salud.Revisar(Api.AlmacenClave.Cargar() is not null); }
        catch (Exception ex) { puntos = new() { new(false, "No se pudo revisar: " + Textos.Error(ex)) }; }
        puntos.AddRange(Salud.LoTuyo(A, Diagnostico.MemoriaMb(), Estado.Catalogo is not null, Diagnostico.UltimaLiberacion?.despues));   // 3.5
        foreach (var p in puntos)
        {
            var t = new System.Windows.Controls.TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
            t.Inlines.Add(new System.Windows.Documents.Run((p.Bien ? "✔  " : "⚠  ") + p.Titulo) { Foreground = p.Bien ? (System.Windows.Media.Brush)FindResource("Texto") : Textos.Pincel("#E0B04B") });
            if (p.Detalle.Length > 0) t.Inlines.Add(new System.Windows.Documents.Run("\n     " + p.Detalle) { Foreground = (System.Windows.Media.Brush)FindResource("Tenue"), FontSize = 12 });
            SaludLista.Children.Add(t);
        }
        PintarSalud38();
    }

    /// <summary>3.5: «Volver a la versión anterior», si al actualizar se guardó.</summary>
    private void PintarVolver()
    {
        var a = Instalacion.Motor.Anterior();
        AjVolverFila.Visibility = a is null ? Visibility.Collapsed : Visibility.Visible;
        if (a is { } v) AjVolver.Content = $"↶  Volver a la versión {Instalacion.Asistente.VersionCorta(v.version)}";
    }

    private void VolverVersion_Click(object s, RoutedEventArgs e)
    {
        if (Instalacion.Motor.Anterior() is not { } a) { PintarVolver(); return; }
        if (MessageBox.Show(this, $"¿Volver a Alfa Wars {Instalacion.Asistente.VersionCorta(a.version)}? Se cierra esta, se instala la de antes y se abre sola. Tus ajustes, metas y datos se quedan como están.\n\nNo te volverá a ofrecer la {App.VersionCorta}; podrás actualizar cuando quieras desde aquí mismo («Buscar versión nueva»).",
            "Alfa Wars", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        A.VersionDescartada = Instalacion.Motor.Version; A.Guardar();
        Usos.Contar("volver a la anterior");
        try { Instalacion.Motor.VolverAAnterior(); PieEstado.Text = "Volviendo a la versión anterior…"; }
        catch (Exception ex) { PieEstado.Text = "No se pudo volver: " + Textos.Error(ex); }
    }

    private async void BuscarVersion_Click(object s, RoutedEventArgs e)
    {
        PieEstado.Text = "Mirando si hay versión nueva…";
        await BuscarVersionNueva(siempre: true);
    }

    private void ChkBuscarVersiones_Click(object s, RoutedEventArgs e) { A.BuscarActualizaciones = ChkBuscarVersiones.IsChecked == true; A.Guardar(); }

    private void VersionAhoraNo_Click(object s, RoutedEventArgs e)
    {
        if (_nueva is { } v) { A.VersionDescartada = v.Version.ToString(); A.Guardar(); }
        BarraVersion.Visibility = Visibility.Collapsed;
        PieEstado.Text = "No se volverá a avisar de esta versión. En Ajustes → Salud de Alfa Wars y versión puedes buscarla cuando quieras.";
    }
}
