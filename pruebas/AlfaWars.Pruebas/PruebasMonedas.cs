using System.IO;
using System.Reflection;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.4.7: los nombres de las monedas están desde el arranque y sin conexión.</summary>
public class PruebasMonedas
{
    [Fact]
    public void Los_nombres_de_las_monedas_se_leen_del_pc()
    {
        var ruta = Path.Combine(Rutas.Datos, "monedas-es.json");
        var antes = File.Exists(ruta) ? File.ReadAllText(ruta) : null;
        var campo = typeof(ClienteGw2).GetField("_monedas", BindingFlags.NonPublic | BindingFlags.Static)!;
        var previo = campo.GetValue(null);
        try
        {
            File.WriteAllText(ruta, JsonSerializer.Serialize(new List<Moneda> { new(7, "Reliquia fractal", "", 10), new(63, "Aclamación astral", "", 5) }));
            campo.SetValue(null, null);    // como al arrancar: sin haber leído la API
            var m = ClienteGw2.MonedasCache;
            Assert.NotNull(m);
            Assert.Equal("Reliquia fractal", m![7].Nombre);
            Assert.Equal("Aclamación astral", m[63].Nombre);
        }
        finally
        {
            campo.SetValue(null, previo);
            if (antes is null) File.Delete(ruta); else File.WriteAllText(ruta, antes);
        }
    }
}
