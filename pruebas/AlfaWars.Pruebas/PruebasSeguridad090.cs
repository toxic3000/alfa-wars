using System.IO;
using AlfaWars.Instalacion;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.0: el instalador y las copias no tocan lo que no es suyo.</summary>
public class PruebasSeguridad090
{
    [Fact]
    public void Al_quitar_alfa_wars_se_quedan_tus_otros_archivos()
    {
        var d = Directory.CreateTempSubdirectory("aw-090-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(d, "AlfaWars.exe"), "");
            Directory.CreateDirectory(Path.Combine(d, "contenido"));
            File.WriteAllText(Path.Combine(d, "contenido", "x.json"), "{}");
            File.WriteAllText(Path.Combine(d, "mis-capturas.png"), "x");
            Motor.BorrarLoNuestro(d);
            Assert.True(File.Exists(Path.Combine(d, "mis-capturas.png")));
            Assert.False(File.Exists(Path.Combine(d, "AlfaWars.exe")));
            Assert.False(Directory.Exists(Path.Combine(d, "contenido")));
        }
        finally { if (Directory.Exists(d)) Directory.Delete(d, true); }
    }

    [Fact]
    public void Una_carpeta_solo_de_alfa_wars_se_borra_entera()
    {
        var d = Directory.CreateTempSubdirectory("aw-090-").FullName;
        File.WriteAllText(Path.Combine(d, "AlfaWars.exe"), "");
        Motor.BorrarLoNuestro(d);
        Assert.False(Directory.Exists(d));
    }

    [Theory]
    [InlineData("progreso.json", "progreso.json", 1000, true)]
    [InlineData("guias/mi-guia.json", "mi-guia.json", 1000, true)]
    [InlineData("guias/../cuenta.json", "cuenta.json", 1000, false)]
    [InlineData("guias/sub/x.json", "x.json", 1000, false)]
    [InlineData("clave.bin", "clave.bin", 10, false)]
    [InlineData("progreso.json", "progreso.json", 60_000_000, false)]
    public void Una_copia_solo_restaura_lo_suyo(string ruta, string nombre, long largo, bool sí) =>
        Assert.Equal(sí, AlfaWars.Datos.Copias.SeRestaura(ruta, nombre, largo));
}
