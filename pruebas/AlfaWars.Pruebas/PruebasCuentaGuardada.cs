using System.IO;
using AlfaWars.Api;
using AlfaWars.Guias;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.3.4: tus datos de la última vez, al instante y sin conexión, sin dar por hecho lo que ya caducó.</summary>
public class PruebasCuentaGuardada
{
    private static DatosCuenta Ejemplo(DateTime fecha) => new()
    {
        Cuenta = "Prueba.1234",
        Fecha = fecha,
        Objetos = new() { [19721] = 250, [24277] = 3 },
        Ubicaciones = new() { [19721] = new() { ("Banco", 200), ("Toxica", 50) } },
        Cartera = new() { (1, 8_317_500), (2, 1200) },
        AvanceLogros = new() { [100] = (3, 10) },
        PasosHechos = new() { [100] = new() { 0, 2 } },
        LogrosHechos = new() { 1, 2, 3 },
        Personajes = new() { new Personaje("Toxica", "Ranger", "Sylvari", 80, 1500, new() { new Disciplina("Huntsman", 500, true) }) },
        JefesHoy = new[] { "tequatl_the_sunless" },
        CofresMapaHoy = new[] { "dragons_stand_heros_choice_chest" },
        MazmorrasHoy = new[] { "ac" },
        ArtesaniaHoy = new[] { "mithrillium" },
        BovedaDiaria = new Boveda(1, 3, false, new()),
        BovedaSemanal = new Boveda(2, 8, false, new()),
        IncursionesSemana = new[] { "vale_guardian" },
    };

    private static readonly DateTime Jueves = new(2026, 11, 26, 15, 0, 0, DateTimeKind.Utc);   // jueves

    [Fact]
    public void Se_guarda_y_se_recupera_todo()
    {
        var c = Ejemplo(Jueves.AddHours(-1));
        var r = CuentaGuardada.Deserializar(CuentaGuardada.Serializar(c, "clave-A"), "clave-A", Jueves)!;
        Assert.Equal("Prueba.1234", r.Cuenta);
        Assert.Equal(250, r.Cantidad(19721));
        Assert.Equal(new[] { ("Banco", 200), ("Toxica", 50) }, r.Ubicaciones[19721]);
        Assert.Equal(8_317_500, r.Oro);
        Assert.Equal((3, 10), r.AvanceLogros[100]);
        Assert.Equal(new HashSet<int> { 0, 2 }, r.PasosHechos[100]);
        Assert.Equal("Huntsman", r.Personajes[0].Disciplinas[0].Nombre);
        Assert.Equal(new[] { "tequatl_the_sunless" }, r.JefesHoy);     // mismo día: lo de hoy sigue valiendo
        Assert.True(r.Guardada);
    }

    [Fact]
    public void Con_otra_clave_no_se_usan()
    {
        var texto = CuentaGuardada.Serializar(Ejemplo(Jueves), "clave-A");
        Assert.Null(CuentaGuardada.Deserializar(texto, "clave-B", Jueves));
    }

    [Fact]
    public void La_clave_no_se_guarda_en_el_archivo()
    {
        var texto = CuentaGuardada.Serializar(Ejemplo(Jueves), "MI-CLAVE-SECRETA-1234");
        Assert.DoesNotContain("MI-CLAVE-SECRETA", texto);
        Assert.Equal(16, CuentaGuardada.Huella("x").Length);
    }

    [Fact]
    public void Una_version_distinta_se_ignora()
    {
        var texto = System.Text.RegularExpressions.Regex.Replace(CuentaGuardada.Serializar(Ejemplo(Jueves), "k"), "\"Version\":\\d+", "\"Version\":99");
        Assert.Null(CuentaGuardada.Deserializar(texto, "k", Jueves));
    }

    [Fact]
    public void Tras_el_reinicio_diario_lo_de_hoy_caduca()
    {
        var ayer = Ejemplo(Jueves.Date.AddMinutes(-10));               // 23:50 UTC del día anterior
        var r = CuentaGuardada.Caducar(ayer, Jueves);
        Assert.Empty(r.JefesHoy);
        Assert.Empty(r.CofresMapaHoy);
        Assert.Empty(r.MazmorrasHoy);
        Assert.Empty(r.ArtesaniaHoy);
        Assert.Null(r.BovedaDiaria);
        Assert.NotNull(r.BovedaSemanal);                                // la semana todavía no se reinició
        Assert.Equal(250, r.Cantidad(19721));                           // el inventario no caduca
    }

    [Fact]
    public void Tras_el_reinicio_semanal_caduca_lo_de_la_semana()
    {
        var lunes = new DateTime(2026, 11, 23, 7, 29, 0, DateTimeKind.Utc);      // un minuto antes del reinicio semanal
        var r = CuentaGuardada.Caducar(Ejemplo(lunes), new DateTime(2026, 11, 23, 7, 31, 0, DateTimeKind.Utc));
        Assert.Null(r.BovedaSemanal);
        Assert.Empty(r.IncursionesSemana);
    }

    [Fact]
    public void Antes_del_reinicio_semanal_lo_de_la_semana_sigue()
    {
        var r = CuentaGuardada.Caducar(Ejemplo(new DateTime(2026, 11, 23, 8, 0, 0, DateTimeKind.Utc)), Jueves);
        Assert.NotNull(r.BovedaSemanal);
        Assert.NotEmpty(r.IncursionesSemana);
    }

    [Theory]
    [InlineData("2026-11-26T15:00:00Z", "2026-11-26T00:00:00Z", "2026-11-23T07:30:00Z")]   // jueves
    [InlineData("2026-11-23T07:00:00Z", "2026-11-23T00:00:00Z", "2026-11-16T07:30:00Z")]   // lunes antes de las 07:30
    [InlineData("2026-11-23T08:00:00Z", "2026-11-23T00:00:00Z", "2026-11-23T07:30:00Z")]   // lunes después
    [InlineData("2026-11-22T23:59:00Z", "2026-11-22T00:00:00Z", "2026-11-16T07:30:00Z")]   // domingo
    public void Ultimos_reinicios(string ahora, string diario, string semanal)
    {
        var (d, s) = CuentaGuardada.UltimosReinicios(DateTime.Parse(ahora).ToUniversalTime());
        Assert.Equal(DateTime.Parse(diario).ToUniversalTime(), d);
        Assert.Equal(DateTime.Parse(semanal).ToUniversalTime(), s);
    }

    [Fact]
    public void Funciona_con_la_fecha_en_hora_local()
    {
        var local = Jueves.ToLocalTime();      // la app guarda DateTime.Now
        var r = CuentaGuardada.Caducar(Ejemplo(local), Jueves.AddHours(1));
        Assert.NotEmpty(r.JefesHoy);
    }

    [Fact]
    public void Una_lectura_con_errores_no_se_guarda()
    {
        var ruta = Path.Combine(Rutas.Datos, "cuenta.json");
        if (File.Exists(ruta)) File.Delete(ruta);
        CuentaGuardada.Guardar(Ejemplo(DateTime.Now) with { Errores = new() { "account/bank: 503" } }, "k", forzar: true);
        Assert.False(File.Exists(ruta));
    }

    [Fact]
    public void Una_lectura_entera_se_guarda_y_se_vuelve_a_cargar()
    {
        CuentaGuardada.Guardar(Ejemplo(DateTime.Now), "clave-prueba", forzar: true);
        var r = CuentaGuardada.Cargar("clave-prueba")!;
        Assert.True(r.Guardada);
        Assert.Equal(3, r.Cantidad(24277));
        CuentaGuardada.Borrar();
        Assert.Null(CuentaGuardada.Cargar("clave-prueba"));
    }

    [Fact]
    public void Los_datos_guardados_no_se_vuelven_a_guardar()
    {
        CuentaGuardada.Borrar();
        CuentaGuardada.Guardar(Ejemplo(DateTime.Now) with { Guardada = true }, "k", forzar: true);
        Assert.Null(CuentaGuardada.Cargar("k"));
    }

    [Fact]
    public void Texto_de_cuando_son_los_datos()
    {
        var ahora = new DateTime(2026, 11, 28, 16, 0, 0);
        Assert.Equal("act. 15:58", Ejemplo(ahora.AddMinutes(-2)).Cuando(ahora));
        Assert.Equal("datos guardados de las 09:10", (Ejemplo(new DateTime(2026, 11, 28, 9, 10, 0)) with { Guardada = true }).Cuando(ahora));
        Assert.Equal("datos guardados de ayer 22:05", (Ejemplo(new DateTime(2026, 11, 27, 22, 5, 0)) with { Guardada = true }).Cuando(ahora));
        Assert.Equal("datos guardados del 20/11 08:00", (Ejemplo(new DateTime(2026, 11, 20, 8, 0, 0)) with { Guardada = true }).Cuando(ahora));
    }
}
