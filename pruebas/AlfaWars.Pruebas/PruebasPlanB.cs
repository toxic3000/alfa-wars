using AlfaWars.Api;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.5.6: sin librerías de terceros y con plan B.</summary>
public class PruebasPlanB
{
    [Fact]
    public void Cifra_y_descifra_con_windows_sin_libreria()
    {
        var texto = System.Text.Encoding.UTF8.GetBytes("ABCD-1234-clave-de-prueba");
        var cifrado = Dpapi.Cifrar(texto);
        Assert.NotEqual(texto, cifrado);
        Assert.Equal(texto, Dpapi.Descifrar(cifrado));
    }

    [Fact]
    public void Un_cifrado_roto_no_se_descifra()
    {
        var cifrado = Dpapi.Cifrar(new byte[] { 1, 2, 3 });
        cifrado[^1] ^= 0xFF;
        Assert.ThrowsAny<Exception>(() => Dpapi.Descifrar(cifrado));
    }

    [Fact]
    public void Cada_icono_tiene_su_archivo_en_el_pc()
    {
        var a = Iconos.Ruta("https://render.guildwars2.com/file/AAAA/1.png");
        var b = Iconos.Ruta("https://render.guildwars2.com/file/BBBB/2.png");
        Assert.NotEqual(a, b);
        Assert.EndsWith(".png", a);
        Assert.Equal(a, Iconos.Ruta("https://render.guildwars2.com/file/AAAA/1.png"));
    }

    [Fact]
    public void La_app_no_usa_paquetes_de_terceros()
    {
        var csproj = System.IO.File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "AlfaWars", "AlfaWars.csproj"));
        Assert.DoesNotContain("PackageReference", csproj);
    }
}
