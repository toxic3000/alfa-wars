using System.IO;
using AlfaWars.Api;
using AlfaWars.Comercio;
using AlfaWars.Guias;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.16: lo que salió al revisar los cambios de la 0.9.11 a la 0.9.15.</summary>
public class PruebasRevision0916
{
    [Fact]
    public void Anterior_en_una_guia_no_para_la_siguiente()
    {
        var ahora = DateTime.Now;
        var cuenta = new DatosCuenta { LogrosHechos = new() { 5 } };
        var m = new MotorGuia(() => ahora);
        m.Iniciar(new Guia { Id = "a", Titulo = "A", Pasos = new() { new Paso { Texto = "x", Tipo = "manual" } } });
        m.Anterior();   // en el primer paso: no vuelve a ninguna parte
        m.Iniciar(new Guia { Id = "b", Titulo = "B", Pasos = new() { new Paso { Texto = "logro", Tipo = "logro", Logro = 5 }, new Paso { Texto = "y", Tipo = "manual" } } });
        ahora = ahora.AddSeconds(5);
        Assert.True(m.Actualizar(null, cuenta));   // antes se quedaba parada en el logro ya hecho
    }

    [Fact]
    public void Ponerlo_a_la_venta_se_compara_con_las_mismas_unidades()
    {
        var p = new PrecioBazar(7, 100, 110, 120, 9000, DateTime.Now);   // piden 120
        var motivo = Analisis.MotivoVenta(p, 0, 1000);
        Assert.StartsWith("véndelo ya", motivo);   // antes: «ponlo a la venta: ~82.800 c más»
    }

    [Fact]
    public void Una_guia_tuya_con_nombre_de_archivo_de_datos_se_carga()
    {
        var d = Path.Combine(Path.GetTempPath(), "alfa0916-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(d);
        try
        {
            File.WriteAllText(Path.Combine(d, "eventos.json"), "{\"id\":\"mia\",\"titulo\":\"Mía\",\"pasos\":[{\"texto\":\"a\",\"tipo\":\"manual\"}]}");
            Assert.Contains(CargadorGuias.CargarTodas(d), g => g.Id == "mia");
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact]
    public void Lo_engarzado_no_cuenta_para_una_guia()
    {
        var c = new DatosCuenta { Objetos = new() { [24] = 2 }, Ubicaciones = new() { [24] = new() { ("Banco" + DatosCuenta.Engarzado, 2) } } };
        Assert.Equal(0, c.CantidadUsable(24));
        Assert.False(MotorGuia.Cumplido(new Paso { Texto = "x", Tipo = "objeto", Objeto = 24, Cantidad = 1 }, null, c));
    }
}
