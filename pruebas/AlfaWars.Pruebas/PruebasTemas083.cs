using System.IO;
using System.Windows.Media;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.3: temas de color y acento a mano.</summary>
public class PruebasTemas083
{
    public static IEnumerable<object[]> Nombres() => Temas.Todos.Select(t => new object[] { t.Nombre });

    [Theory, MemberData(nameof(Nombres))]
    public void El_texto_de_cada_tema_se_lee_bien(string nombre)
    {
        var t = Temas.Elegido(nombre);
        // WCAG: 7 para el texto normal (AAA), 4,5 para el secundario (AA)
        Assert.True(Temas.Contraste(Temas.ColorDe(t.Texto), Temas.ColorDe(t.Fondo)) >= 7, $"{nombre}: texto");
        Assert.True(Temas.Contraste(Temas.ColorDe(t.Texto), Temas.ColorDe(t.Tarjeta)) >= 7, $"{nombre}: texto en tarjeta");
        Assert.True(Temas.Contraste(Temas.ColorDe(t.Tenue), Temas.ColorDe(t.Fondo)) >= 4.5, $"{nombre}: texto secundario");
        Assert.True(Temas.Contraste(Temas.ColorDe(t.Tenue), Temas.ColorDe(t.Tarjeta)) >= 4.5, $"{nombre}: secundario en tarjeta");
        Assert.True(Temas.Contraste(Temas.ColorDe(t.Acento), Temas.ColorDe(t.Fondo)) >= 3, $"{nombre}: acento");
    }

    [Fact]
    public void Los_acentos_para_elegir_se_ven_en_todos_los_temas()
    {
        // En el tema claro, los acentos claros (amarillo, turquesa…) se oscurecen solos lo justo (0.8.6)
        foreach (var t in Temas.Todos)
            foreach (var a in Temas.Acentos)
            {
                var acento = ((SolidColorBrush)Temas.Valores(t, a)["Acento"]).Color;
                Assert.True(Temas.Contraste(acento, Temas.ColorDe(t.Fondo)) >= 3, $"{a} en {t.Nombre}");
            }
    }

    [Fact]
    public void Los_nombres_no_se_repiten() => Assert.Equal(Temas.Todos.Length, Temas.Todos.Select(t => t.Nombre).Distinct().Count());

    [Theory]
    [InlineData("#8BE04E", true)]
    [InlineData("#abcdef", true)]
    [InlineData("8BE04E", false)]
    [InlineData("#8BE04", false)]
    [InlineData("#8BE04G", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Valida_el_color_escrito_a_mano(string? hex, bool valido) => Assert.Equal(valido, Temas.HexValido(hex));

    [Fact]
    public void Un_tema_desconocido_vuelve_al_de_siempre()
    {
        Assert.Equal("Jauría", Temas.Elegido("No existe").Nombre);
        Assert.Equal("Jauría", Temas.Elegido(null).Nombre);
        Assert.Equal("Océano", Temas.Elegido("Océano").Nombre);
    }

    [Fact]
    public void Da_todos_los_colores_que_usa_la_app()
    {
        var v = Temas.Valores(Temas.Todos[0], null);
        foreach (var k in new[] { "CFondo", "Fondo", "Fondo2", "Tarjeta", "TarjetaHover", "Borde", "Acento", "AcentoSuave", "SobreAcento", "Texto", "Tenue" })
            Assert.True(v.ContainsKey(k), k);
        Assert.Equal(Temas.ColorDe("#8BE04E"), ((SolidColorBrush)v["Acento"]).Color);
    }

    [Fact]
    public void El_acento_a_mano_manda_y_uno_mal_escrito_se_ignora()
    {
        Assert.Equal(Temas.ColorDe("#FB6FAE"), ((SolidColorBrush)Temas.Valores(Temas.Todos[1], "#FB6FAE")["Acento"]).Color);
        Assert.Equal(Temas.ColorDe(Temas.Todos[1].Acento), ((SolidColorBrush)Temas.Valores(Temas.Todos[1], "rosa")["Acento"]).Color);
    }

    [Fact]
    public void Mezcla_va_de_un_color_al_otro()
    {
        Assert.Equal(Colors.Black, Temas.Mezcla(Colors.Black, Colors.White, 0));
        Assert.Equal(Colors.White, Temas.Mezcla(Colors.Black, Colors.White, 1));
        Assert.Equal(Color.FromRgb(128, 128, 128), Temas.Mezcla(Colors.Black, Colors.White, 0.5));
    }

    [Theory]
    [InlineData("#FFE600")]
    [InlineData("#8BE04E")]
    [InlineData("#2040A0")]
    [InlineData("#600010")]
    public void El_texto_encima_del_acento_siempre_se_lee(string acento)
    {
        var a = Temas.ColorDe(acento);
        Assert.True(Temas.Contraste(a, Temas.SobreAcento(a)) >= 4.5, acento);
    }

    [Fact]
    public void Los_estilos_comunes_siguen_al_tema()
    {
        // Los estilos de Tema.xaml deben pedir sus colores con DynamicResource: con StaticResource se quedaban con el verde
        // original aunque se eligiera otro tema (pestaña activa, casillas, tarjetas).
        // Desde la 0.8.4 también las ventanas, para que el tema cambie al momento sin reiniciar.
        foreach (var archivo in new[] { "Tema.xaml", "VentanaAlfa.xaml", "Panel.xaml" })
        {
            var xaml = File.ReadAllText(Path.Combine(Raiz(), "src", "AlfaWars", "Interfaz", archivo));
            foreach (var k in new[] { "Fondo", "Fondo2", "Tarjeta", "TarjetaHover", "Borde", "Acento", "AcentoSuave", "SobreAcento", "Texto", "Tenue", "CFondo" })
                Assert.False(xaml.Contains("{StaticResource " + k + "}"), $"{archivo}: {k}");
        }
    }

    private static string Raiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "construir.ps1"))) d = d.Parent;
        return d?.FullName ?? throw new DirectoryNotFoundException("No encuentro la raíz del repositorio");
    }
}
