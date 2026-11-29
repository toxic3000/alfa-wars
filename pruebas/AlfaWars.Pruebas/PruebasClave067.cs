using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.6.7: pegar la API key sin líos y errores que se entienden.</summary>
public class PruebasClave067
{
    private const string Buena = "0A1B2C3D-0000-1111-2222-0123456789ABCDEF0123-4567-89ab-cdef-0123456789ab";

    [Fact]
    public void Se_quitan_espacios_saltos_y_comillas_al_pegar() =>
        Assert.Equal(Buena, VentanaClave.Limpiar($" \"{Buena[..36]}\n{Buena[36..]}\" "));

    [Fact]
    public void Una_clave_con_buena_forma_no_tiene_problema() => Assert.Null(VentanaClave.ProblemaDeFormato(Buena));

    [Fact]
    public void Una_subclave_tambien_vale() => Assert.Null(VentanaClave.ProblemaDeFormato("eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJ4In0.abc_DEF-123"));

    [Fact]
    public void Clave_incompleta_dice_cuantos_caracteres_tiene() =>
        Assert.Contains("tiene 36 caracteres", VentanaClave.ProblemaDeFormato(Buena[..36])!);

    [Fact]
    public void Clave_pegada_dos_veces_dice_que_sobran() =>
        Assert.Contains("Sobran", VentanaClave.ProblemaDeFormato(Buena + Buena)!);

    [Fact]
    public void El_nombre_de_la_cuenta_no_es_la_clave() =>
        Assert.Contains("nombre de tu cuenta", VentanaClave.ProblemaDeFormato("Alguien.1234")!);

    [Fact]
    public void Clave_de_72_con_letras_raras_no_tiene_la_forma() =>
        Assert.Contains("no tiene la forma", VentanaClave.ProblemaDeFormato(Buena.Replace('A', 'Z'))!);

    [Theory]
    [InlineData("API de GW2 (401): Invalid access token", "no reconoce esa clave")]
    [InlineData("API de GW2 (400): invalid key", "no reconoce esa clave")]
    [InlineData("API de GW2 (429): too many requests", "esperar")]
    [InlineData("API de GW2 (503): API not active", "no responde")]
    public void Los_errores_de_la_API_se_explican(string mensaje, string esperado) =>
        Assert.Contains(esperado, VentanaClave.Explicar(new InvalidOperationException(mensaje)));

    [Fact]
    public void Sin_conexion_no_se_ensena_el_mensaje_de_Windows()
    {
        var t = VentanaClave.Explicar(new System.Net.Http.HttpRequestException("No se puede establecer una conexión ya que el equipo de destino denegó expresamente dicha conexión."));
        Assert.Contains("Sin conexión", t);
        Assert.DoesNotContain("denegó", t);
    }
}
