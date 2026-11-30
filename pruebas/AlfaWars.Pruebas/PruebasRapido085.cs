using System.Net;
using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.5: reintentos, datos que se comparten entre hilos y cálculos que se hacen una vez.</summary>
public class PruebasRapido085
{
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, true)]
    [InlineData(HttpStatusCode.ServiceUnavailable, true)]
    [InlineData(HttpStatusCode.BadGateway, true)]
    [InlineData(HttpStatusCode.GatewayTimeout, true)]
    [InlineData(HttpStatusCode.NotFound, false)]
    [InlineData(HttpStatusCode.Unauthorized, false)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    public void Solo_se_reintenta_lo_que_es_pasajero(HttpStatusCode codigo, bool reintentar) => Assert.Equal(reintentar, HttpApi.Reintentable(codigo));

    [Fact]
    public void La_espera_crece_y_respeta_lo_que_pide_la_api_hasta_5_segundos()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(500), HttpApi.Espera(1, null));
        Assert.Equal(TimeSpan.FromSeconds(1), HttpApi.Espera(2, null));
        Assert.Equal(TimeSpan.FromSeconds(2), HttpApi.Espera(1, TimeSpan.FromSeconds(2)));
        Assert.Equal(TimeSpan.FromSeconds(5), HttpApi.Espera(1, TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public void Los_vendedores_nuevos_no_cambian_el_diccionario_que_alguien_esta_leyendo()
    {
        var cat = new Catalogo();
        var antes = cat.Vendedores;
        cat.PonerVendedores(7, new List<Venta> { new("Mercader", Array.Empty<Precio>()) });
        Assert.Empty(antes);                        // quien estaba leyendo sigue con el suyo, intacto
        Assert.True(cat.Vendedores.ContainsKey(7)); // y los nuevos ya ven el vendedor
        var cajas = cat.ContenidoEn;
        cat.PonerContenido(8, new List<int> { 1 });
        Assert.Empty(cajas);
        Assert.Equal(new[] { 1 }, cat.ContenidoEn[8]);
    }

    [Fact]
    public void El_mejor_nivel_de_disciplina_es_el_maximo_entre_personajes()
    {
        var c = new DatosCuenta
        {
            Personajes = new()
            {
                new("A", "Guardian", "Human", 80, 1, new() { new("Weaponsmith", 400, true), new("Chef", 150, true) }),
                new("B", "Thief", "Asura", 80, 1, new() { new("Weaponsmith", 500, true) }),
            },
        };
        Assert.Equal(500, c.MejorNivel("Weaponsmith"));
        Assert.Equal(150, c.MejorNivel("Chef"));
        Assert.Equal(0, c.MejorNivel("Jeweler"));
        // Con otros personajes (otra lectura) se vuelve a calcular
        var d = c with { Personajes = new() { new("C", "Thief", "Asura", 80, 1, new() { new("Jeweler", 300, true) }) } };
        Assert.Equal(300, d.MejorNivel("Jeweler"));
        Assert.Equal(0, d.MejorNivel("Weaponsmith"));
    }

    [Fact]
    public void Sin_ventana_avisar_luego_avisa_al_momento()
    {
        int n = 0;
        void Contar() => n++;
        Estado.Cambio += Contar;
        try { Estado.AvisarLuego(); Assert.Equal(1, n); }
        finally { Estado.Cambio -= Contar; }
    }

    [Fact]
    public void Tras_el_reinicio_no_se_dan_por_hechos_los_jefes_de_ayer()
    {
        var ayer = DateTime.UtcNow.Date.AddHours(-2);
        var c = new DatosCuenta { Fecha = ayer, JefesHoy = new[] { "Tequatl" }, CofresMapaHoy = new[] { "x" } };
        var hoy = CuentaGuardada.Caducar(c, DateTime.UtcNow);
        Assert.Empty(hoy.JefesHoy);
        Assert.Empty(hoy.CofresMapaHoy);
        var reciente = c with { Fecha = DateTime.UtcNow };
        Assert.Same(reciente, CuentaGuardada.Caducar(reciente, DateTime.UtcNow));   // sin reinicio en medio, no se toca
    }
}
