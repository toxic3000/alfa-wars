using System.IO;
using System.IO.Compression;
using System.Text.Json;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.7.9: archivos dañados sin .bak se recuperan de la copia diaria y nunca se pierden.</summary>
public class PruebasDanados079
{
    private static Dictionary<string, int>? Leer(string t) => JsonSerializer.Deserialize<Dictionary<string, int>>(t);

    private static string Carpeta() => Directory.CreateTempSubdirectory("aw-danados-").FullName;

    [Fact]
    public void Sin_bak_se_recupera_la_copia_diaria_mas_reciente()
    {
        var d = Carpeta();
        try
        {
            var copias = Directory.CreateDirectory(Path.Combine(d, "copias")).FullName;
            foreach (var (nombre, valor, fecha) in new[] { ("auto-1.zip", 1, DateTime.Now.AddDays(-2)), ("auto-2.zip", 2, DateTime.Now.AddDays(-1)) })
            {
                var z = Path.Combine(copias, nombre);
                using (var zip = ZipFile.Open(z, ZipArchiveMode.Create))
                using (var w = new StreamWriter(zip.CreateEntry("progreso.json").Open())) w.Write($"{{\"v\":{valor}}}");
                File.SetLastWriteTime(z, fecha);
            }
            var ruta = Path.Combine(d, "progreso.json");
            File.WriteAllText(ruta, "{ \"v\": [1, 2");   // cortado
            var r = ArchivoSeguro.Leer(ruta, Leer);
            Assert.Equal(2, r!["v"]);                                        // la más nueva
            Assert.Equal("{\"v\":2}", File.ReadAllText(ruta));               // y queda puesta en su sitio
            Assert.Single(Directory.GetFiles(d, "progreso.json.dañado-*")); // el dañado se guardó aparte
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact]
    public void Sin_ninguna_copia_el_danado_se_guarda_aparte_una_sola_vez()
    {
        var d = Carpeta();
        try
        {
            var ruta = Path.Combine(d, "historial-oro.json");
            File.WriteAllText(ruta, "no-json");
            Assert.Null(ArchivoSeguro.Leer(ruta, Leer));
            Assert.Null(ArchivoSeguro.Leer(ruta, Leer));   // segundo arranque con el mismo archivo dañado
            var apartados = Directory.GetFiles(d, "historial-oro.json.dañado-*");
            Assert.Single(apartados);
            Assert.Equal("no-json", File.ReadAllText(apartados[0]));
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact]
    public void Un_archivo_bueno_que_no_sirve_no_se_toma_por_danado()
    {
        var d = Carpeta();
        try
        {
            var ruta = Path.Combine(d, "cuenta.json");
            File.WriteAllText(ruta, "{\"v\":1}");
            Assert.Null(ArchivoSeguro.Leer<Dictionary<string, int>>(ruta, _ => null));   // p. ej. de otra clave
            Assert.Empty(Directory.GetFiles(d, "*.dañado-*"));
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact]
    public void Con_bom_se_sigue_leyendo() 
    {
        var d = Carpeta();
        try
        {
            var ruta = Path.Combine(d, "monedas.json");
            File.WriteAllText(ruta, "{\"v\":7}", new System.Text.UTF8Encoding(true));
            Assert.Equal(7, ArchivoSeguro.Leer(ruta, Leer)!["v"]);
        }
        finally { Directory.Delete(d, true); }
    }
}
