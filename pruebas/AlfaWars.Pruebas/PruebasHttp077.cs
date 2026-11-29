using System.IO;
using System.Net.Http;
using AlfaWars.Api;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.7.7: una conexión compartida y comprimida con la API.</summary>
public class PruebasHttp077
{
    [Fact]
    public void Los_clientes_apuntan_a_la_api_oficial_con_su_tiempo_de_espera()
    {
        using var h = HttpApi.Crear(30);
        Assert.Equal(new Uri("https://api.guildwars2.com/v2/"), h.BaseAddress);
        Assert.Equal(TimeSpan.FromSeconds(30), h.Timeout);
    }

    [Fact]
    public void Tirar_un_cliente_no_cierra_la_conexion_compartida()
    {
        var a = HttpApi.Crear(10);
        a.Dispose();
        using var b = HttpApi.Crear(10);
        // Si el manejador compartido se hubiera cerrado, crear la petición fallaría con ObjectDisposedException
        var ex = Record.Exception(() => b.Send(new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1:9/no-existe")));
        Assert.IsNotType<ObjectDisposedException>(ex);
    }

    [Fact]
    public void Ningun_cliente_de_la_api_se_crea_sin_compresion()
    {
        // Todos los clientes de api.guildwars2.com pasan por HttpApi (que pide gzip/brotli)
        var raiz = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "AlfaWars"));
        var sueltos = Directory.GetFiles(raiz, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(f => File.ReadAllText(f).Contains("BaseAddress = new Uri(\"https://api.guildwars2.com"))
            .Select(Path.GetFileName).ToList();
        Assert.Empty(sueltos);
    }
}
