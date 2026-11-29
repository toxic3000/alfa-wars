using System.IO;
using AlfaWars.Datos;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.7.0: novedades tras actualizar y lectura de la API según si juegas.</summary>
public class PruebasNovedades070
{
    private static readonly List<Novedad> Lista = new()
    {
        new("0.7.0", "c", new[] { "x" }), new("0.6.9", "b", new[] { "x" }), new("0.6.8", "a", new[] { "x" }), new("0.6.7", "z", new[] { "x" }), new("0.7.1", "futura", new[] { "x" }),
    };

    [Fact]
    public void Se_ensenan_las_versiones_que_no_viste_de_la_mas_nueva_a_la_mas_vieja() =>
        Assert.Equal(new[] { "0.7.0", "0.6.9" }, Novedades.Pendientes(Lista, "0.6.8", "0.7.0").Select(n => n.Version));

    [Fact]
    public void Como_mucho_tres_versiones() =>
        Assert.Equal(3, Novedades.Pendientes(Lista, "0.5.0", "0.7.0").Count);

    [Fact]
    public void Si_ya_las_viste_no_sale_nada() => Assert.Empty(Novedades.Pendientes(Lista, "0.7.0", "0.7.0"));

    [Fact]
    public void Viniendo_de_una_version_sin_novedades_solo_sale_la_actual() =>
        Assert.Equal("0.7.0", Assert.Single(Novedades.Pendientes(Lista, null, "0.7.0")).Version);

    [Fact]
    public void Nunca_salen_novedades_de_una_version_futura() =>
        Assert.DoesNotContain(Novedades.Pendientes(Lista, "0.6.0", "0.7.0"), n => n.Version == "0.7.1");

    [Fact]
    public void La_version_de_la_app_tiene_sus_novedades_escritas()
    {
        // Si se publica una versión sin su entrada en contenido/novedades.json, esta prueba falla
        var todas = Novedades.Leer(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contenido", "novedades.json")));
        var version = typeof(AlfaWars.App).Assembly.GetName().Version!.ToString(3);
        var n = Assert.Single(todas, x => x.Version == version);
        Assert.NotEmpty(n.Puntos);
    }

    [Theory]
    [InlineData(true, false, 55, true)]
    [InlineData(false, true, 55, true)]
    [InlineData(false, false, 55, false)]
    [InlineData(false, false, 120, false)]
    [InlineData(false, false, 300, true)]
    [InlineData(true, false, 20, false)]
    public void La_api_se_lee_cada_minuto_si_juegas_y_cada_5_si_no(bool jugando, bool ventana, int segundos, bool toca) =>
        Assert.Equal(toca, Panel.TocaLeer(jugando, ventana, TimeSpan.FromSeconds(segundos)));
}
