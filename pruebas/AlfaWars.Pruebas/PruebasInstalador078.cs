using System.IO;
using AlfaWars.Instalacion;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.7.8: el instalador no toca lo que no es suyo y avisa de lo que importa.</summary>
public class PruebasInstalador078
{
    [Theory]
    [InlineData("0.7.9", "0.7.8", true)]
    [InlineData("0.7.8", "0.7.8", false)]
    [InlineData("0.6.5", "0.7.8", false)]
    [InlineData("?", "0.7.8", false)]
    public void Avisa_si_lo_que_tienes_es_mas_nuevo(string instalada, string esta, bool esperado) =>
        Assert.Equal(esperado, Motor.EsMasNueva(instalada, esta));

    [Fact]
    public void Una_carpeta_con_cosas_que_no_es_de_alfa_wars_no_se_toca()
    {
        var d = Directory.CreateTempSubdirectory("aw-prueba-").FullName;
        try
        {
            Assert.False(Motor.CarpetaAjena(d));                           // vacía: se puede usar
            File.WriteAllText(Path.Combine(d, "mis-fotos.txt"), "x");
            Assert.True(Motor.CarpetaAjena(d));                            // con cosas ajenas: no
            File.WriteAllText(Path.Combine(d, "AlfaWars.exe"), "");
            Assert.True(Motor.CarpetaAjena(d));                            // un .exe suelto junto a tus cosas: tampoco (0.9.0)
            File.Delete(Path.Combine(d, "mis-fotos.txt"));
            Directory.CreateDirectory(Path.Combine(d, "contenido"));
            Assert.False(Motor.CarpetaAjena(d));                           // una instalación anterior (solo lo de Alfa Wars): sí
            Assert.False(Motor.CarpetaAjena(Path.Combine(d, "no-existe")));
        }
        finally { Directory.Delete(d, true); }
    }

    [Theory]
    [InlineData(100L, 160_000_000L, true)]
    [InlineData(1_000L, 160_000_000L, false)]
    public void Comprueba_el_espacio_antes_de_instalar(long libresMb, long tamano, bool falta) =>
        Assert.Equal(falta, Motor.FaltaEspacio(libresMb, tamano));

    [Fact]
    public void Si_no_se_sabe_el_espacio_no_se_bloquea() => Assert.False(Motor.FaltaEspacio(null, 160_000_000));
}
