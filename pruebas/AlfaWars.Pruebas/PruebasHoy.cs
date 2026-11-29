using AlfaWars.Datos;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.4.0: lo que te falta hoy y la élite en el panel.</summary>
public class PruebasHoy
{
    [Theory]
    [InlineData("Admiral taidha covington")]      // como lo guarda Alfa Wars
    [InlineData("admiral_taidha_covington")]      // como lo da la API
    [InlineData("ADMIRAL TAIDHA COVINGTON ")]
    public void Reconoce_lo_hecho_como_venga(string guardado) =>
        Assert.True(Diarios.Hecho(new[] { guardado }, "admiral_taidha_covington"));

    [Fact]
    public void Lo_no_hecho_no_cuenta()
    {
        Assert.False(Diarios.Hecho(new[] { "Claw of jormag" }, "admiral_taidha_covington"));
        Assert.False(Diarios.Hecho(Array.Empty<string>(), "drakkar"));
    }

    [Fact]
    public void Lo_hecho_que_no_esta_en_la_lista_no_se_pierde()
    {
        var hechos = new[] { "Drakkar", "Jefe nuevo de la expansion" };
        Assert.Equal(new[] { "Jefe nuevo de la expansion" }, Diarios.Desconocidos(hechos, Diarios.Jefes.Select(j => j.id)));
    }

    [Fact]
    public void Las_listas_estan_completas_y_sin_repetir()
    {
        Assert.Equal(15, Diarios.Jefes.Length);
        Assert.Equal(19, Diarios.Cofres.Length);
        Assert.Equal(33, Diarios.TotalRutas);
        Assert.Equal(30, Diarios.TotalEncuentros);
        var ids = Diarios.Jefes.Select(j => j.id).Concat(Diarios.Cofres.Select(c => c.id))
            .Concat(Diarios.Mazmorras.SelectMany(m => m.rutas.Select(r => r.id)))
            .Concat(Diarios.Incursiones.SelectMany(i => i.encuentros.Select(e => e.id))).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(Diarios.Jefes.Concat(Diarios.Cofres), x => Assert.False(string.IsNullOrWhiteSpace(x.nombre)));
    }

    [Theory]
    [InlineData(1, 27, "Guardián · Cazadragones")]
    [InlineData(8, 34, "Nigromante · Segador")]
    [InlineData(1, 16, "Guardián")]          // línea normal, no de élite
    [InlineData(0, 0, "")]
    public void El_panel_dice_la_elite(int profesion, int especializacion, string esperado) =>
        Assert.Equal(esperado, Textos.ProfesionYElite(profesion, especializacion));
}
