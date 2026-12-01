using System.IO;
using AlfaWars.Comercio;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 1.1: fractales del día y sesión de farmeo.</summary>
public class PruebasVersion110
{
    private static void Datos() => Fractales.Cargar(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contenido", "fractales.json")));

    [Fact]
    public void El_conjunto_del_dia_es_el_de_la_wiki()
    {
        // El 1 de diciembre de 2026 la wiki resalta el conjunto 6: Caos, Sin Clasificar y Campo de Batalla Urbano
        Datos();
        var hoy = Fractales.Hoy(new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc))!.Value;
        Assert.Equal(new[] { "Chaos", "Uncategorized", "Urban Battleground" }, hoy.t4.Select(f => f.Ingles));
        Assert.Equal(new[] { 88, 79, 85 }, hoy.t4.Select(f => f.Escala));      // cada uno a su escala de T4
        Assert.Equal(new[] { 15, 48, 60 }, hoy.recomendados.Select(f => f.Escala));
        Assert.Equal(129, hoy.t4[0].Agonia);                                     // escala 88
    }

    [Fact]
    public void El_dia_cuenta_igual_en_anos_bisiestos()
    {
        // La wiki cuenta el 29 de febrero siempre: el 1 de marzo es el mismo conjunto en 2024 (bisiesto) y en 2025
        Assert.Equal(Fractales.Dia(new DateTime(2024, 3, 1)), Fractales.Dia(new DateTime(2025, 3, 1)));
        Assert.Equal(0, Fractales.Dia(new DateTime(2026, 1, 1)));
        Assert.Equal(1, Fractales.Dia(new DateTime(2026, 1, 2)));
    }

    [Fact]
    public void La_agonia_recomendada_sube_con_la_escala()
    {
        Datos();
        Assert.Equal(0, Fractales.AgoniaRecomendada(19));
        Assert.Equal(8, Fractales.AgoniaRecomendada(20));
        Assert.Equal(150, Fractales.AgoniaRecomendada(100));
    }

    [Fact]
    public void Las_inestabilidades_salen_en_espanol()
    {
        Datos();
        var hoy = Fractales.Hoy(new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc))!.Value;
        Assert.Contains("Venganza", hoy.t4[0].Inestabilidades);
        Assert.DoesNotContain("Vengeance", hoy.t4[0].Inestabilidades);
    }

    [Fact]
    public void La_sesion_cuenta_lo_que_entra_y_lo_que_sale()
    {
        var antes = new Dictionary<int, int> { [1] = 10, [2] = 5, [3] = 7 };
        var ahora = new Dictionary<int, int> { [1] = 25, [2] = 5, [4] = 3 };
        var d = Sesiones.Diferencia(antes, ahora);
        Assert.Equal(15, d[1]);
        Assert.False(d.ContainsKey(2));   // igual: no sale
        Assert.Equal(-7, d[3]);           // gastado
        Assert.Equal(3, d[4]);            // nuevo
    }

    [Fact]
    public void La_sesion_valora_ya_sin_el_15_y_no_cuenta_lo_ligado()
    {
        var p = new PrecioBazar(1, 1000, 1100, 5000, 5000, DateTime.Now);
        var ganado = Sesiones.Valorar(1, 10, p, false);
        Assert.Equal(850 * 10, ganado.ValorYa);
        Assert.Equal(-850 * 2, Sesiones.Valorar(1, -2, p, false).ValorYa);
        Assert.True(Sesiones.Valorar(1, 10, p, true).SinPrecio);
        Assert.Equal(0, Sesiones.Valorar(1, 10, null, false).ValorYa);
        var b = new Balance(TimeSpan.FromHours(2), 10_000, 8_500, 9_000, new() { ganado }, new());
        Assert.Equal(18_500, b.Total);
        Assert.Equal(9_250, b.PorHora);
        Assert.Null(new Balance(TimeSpan.FromMinutes(1), 1, 0, 0, new(), new()).PorHora);   // con tan poco, sin «por hora»
    }

    [Fact]
    public void Solo_vale_una_lectura_nueva_completa_y_de_la_misma_cuenta()
    {
        var buena = new Api.DatosCuenta { Cuenta = "A.1234" };
        Assert.True(Sesiones.Fiable(buena));
        Assert.False(Sesiones.Fiable(new Api.DatosCuenta { Cuenta = "A.1234", Guardada = true }));          // la del PC, quizá de ayer
        Assert.False(Sesiones.Fiable(new Api.DatosCuenta { Cuenta = "A.1234", Errores = new() { "account/bank: 503" } }));   // a medias
        Assert.True(Sesiones.Fiable(new Api.DatosCuenta { Cuenta = "A.1234", Errores = new() { "account/bank: 503" }, Completada = true }));
        Assert.False(Sesiones.Fiable(new Api.DatosCuenta { Cuenta = "B.9999" }, new SesionFarmeo { Cuenta = "A.1234" }));   // otra cuenta
    }

    [Fact]
    public void Solo_cuenta_el_tiempo_con_el_juego_abierto()
    {
        var t0 = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var s = new SesionFarmeo { UltimoTic = t0 };
        Sesiones.Tic(s, t0.AddMinutes(1), true);
        Assert.Equal(60, s.Segundos);
        Sesiones.Tic(s, t0.AddMinutes(2), false);          // sin el juego abierto: no cuenta
        Assert.Equal(60, s.Segundos);
        Sesiones.Tic(s, t0.AddHours(9), true);              // la noche con todo cerrado: como mucho 6 minutos
        Assert.Equal(60 + 360, s.Segundos);
    }
}
