using System.IO;
using System.IO.Compression;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Guias;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.14: lo que salió al revisar el guardado de tus datos y las rutas.</summary>
public class PruebasDatos0914
{
    private static string Carpeta()
    {
        var d = Path.Combine(Path.GetTempPath(), "alfa0914-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(d);
        return d;
    }

    [Fact]
    public void Un_archivo_de_solo_lectura_no_impide_guardar()
    {
        var d = Carpeta();
        try
        {
            var f = Path.Combine(d, "x.json");
            File.WriteAllText(f, "{}");
            File.SetAttributes(f, FileAttributes.ReadOnly);
            ArchivoSeguro.Escribir(f, "{\"a\":1}");
            Assert.Equal("{\"a\":1}", File.ReadAllText(f));
            Assert.False(File.Exists(f + ".tmp"));
        }
        finally { foreach (var x in Directory.GetFiles(d)) File.SetAttributes(x, FileAttributes.Normal); Directory.Delete(d, true); }
    }

    [Fact]
    public void Solo_se_recupera_de_las_copias_automaticas()
    {
        var d = Carpeta();
        try
        {
            var copias = Path.Combine(d, "copias");
            Directory.CreateDirectory(copias);
            void Zip(string nombre, string texto)
            {
                using var z = ZipFile.Open(Path.Combine(copias, nombre), ZipArchiveMode.Create);
                using var w = new StreamWriter(z.CreateEntry("progreso.json").Open());
                w.Write(texto);
            }
            Zip("auto-2026-11-28.zip", "viejo");
            Zip("auto-2026-11-29.zip", "bueno");
            Zip("antes-de-restaurar-20261130-120000.zip", "lo que cambiaste");
            var lista = ArchivoSeguro.CopiasDiarias(d, "progreso.json").Select(x => System.Text.Encoding.UTF8.GetString(x.bytes)).ToList();
            Assert.Equal(new[] { "bueno", "viejo" }, lista);
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact]
    public void Leer_campo_a_campo_conserva_lo_desconocido_y_dice_lo_perdido()
    {
        var p = Progreso.Deserializar("{\"PerfilActivo\": 5, \"AjusteDelFuturo\": [1,2]}")!;
        Assert.Contains("PerfilActivo", p.CamposPerdidos);
        Assert.True(p.Otros!.ContainsKey("AjusteDelFuturo"));
    }

    [Fact]
    public void Lo_engarzado_no_es_un_ingrediente_libre()
    {
        var c = new DatosCuenta
        {
            Objetos = new() { [24] = 3 },
            Ubicaciones = new() { [24] = new() { ("Banco", 1), ("Banco" + DatosCuenta.Engarzado, 2) } },
        };
        Assert.Equal(1, c.Usables()[24]);
        Assert.Equal(3, c.Cantidad(24));
    }

    [Fact]
    public void Lo_de_una_vez_al_dia_esta_en_la_lista() => Assert.Contains(46742, GeneradorRuta.UnaVezAlDia);   // trozo de mitrilio
}
