using System.IO;
using System.Text.RegularExpressions;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 3.1.1: el desinstalador.</summary>
public class PruebasVersion311
{
    /// <summary>
    /// En la 3.0 y la 3.1, «Desinstalar» leía la casilla «borrar datos» dentro de Task.Run, fuera del hilo de la ventana: WPF lanzaba
    /// «el propietario es otro subproceso» y no se desinstalaba nada. Ningún Task.Run puede leer un control de la ventana (los campos
    /// «_algo.IsChecked/Text/Value/SelectedItem»): hay que leerlo antes, en el hilo de la ventana.
    /// </summary>
    [Fact]
    public void Ningun_Task_Run_lee_un_control_de_la_ventana()
    {
        var mal = new Regex(@"Task\.Run\(\s*(async\s*)?\(\)\s*=>[^;]*?\b_\w+\.(IsChecked|Text|Value|SelectedItem|SelectedIndex)\b");
        var fallos = Directory.EnumerateFiles(Path.Combine(Raiz(), "src", "AlfaWars"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .SelectMany(f => File.ReadLines(f).Select((l, i) => (f, i, l)))
            .Where(x => mal.IsMatch(x.l))
            .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}")
            .ToList();
        Assert.Empty(fallos);
        // Y la regla pilla el fallo de verdad
        Assert.Matches(mal, "try { await Task.Run(() => Motor.Desinstalar(_borrarDatos.IsChecked == true)); }");
    }

    private static string Raiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "construir.ps1"))) d = d.Parent;
        return d?.FullName ?? throw new DirectoryNotFoundException("No encuentro la raíz del repositorio");
    }
}
