using AlfaWars.Datos;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 1.9: lo que encontró la revisión de las versiones 1.1 a 1.8.</summary>
public class PruebasVersion190
{
    [Fact]
    public void Dos_cuentas_el_mismo_dia_no_se_pisan_la_foto()
    {
        Instantanea F(int p, string c) => new(p, 0, 0, 0, 0, 0, 0, 0, 0) { Cuenta = c };
        Instantaneas.Usar(new SortedDictionary<string, Instantanea>(StringComparer.Ordinal)
        {
            ["2026-11-30|A.1234"] = F(100, "A.1234"), ["2026-12-01|A.1234"] = F(150, "A.1234"),
            ["2026-12-01|B.5678"] = F(900, "B.5678"),
            ["2026-11-29"] = F(90, "A.1234"),   // guardada por la 1.7-1.8, solo con la fecha
        });
        var a = Instantaneas.DeLaCuenta("A.1234");
        Assert.Equal(new[] { "2026-11-29", "2026-11-30", "2026-12-01" }, a.Keys);
        Assert.Equal(150, a["2026-12-01"].Puntos);
        Assert.Equal(900, Assert.Single(Instantaneas.DeLaCuenta("B.5678")).Value.Puntos);
    }

    [Fact]
    public void Una_fecha_ilegible_no_rompe_el_historial()
    {
        Assert.False(Fechas.TryDia("2569-13-45", out _));
        Assert.False(Fechas.TryDia("2569-11-30", out _));   // guardada con el calendario budista (Windows en tailandés): no es de un historial
        Assert.True(Fechas.TryDia("2026-12-01|A.1234", out var d));
        Assert.Equal(new DateTime(2026, 12, 1), d);
        var h = new SortedDictionary<string, double> { ["basura"] = 0.1, ["2026-11-30"] = 0.4, ["2026-12-01"] = 0.5 };
        Seguimiento.Adelgazar(h, new DateTime(2026, 12, 1));   // antes: FormatException y se cortaba la lectura de la cuenta
        Assert.Equal(new[] { "2026-11-30", "2026-12-01" }, h.Keys);
    }

    [Fact]
    public void Una_tarjeta_con_un_numero_que_cambia_es_la_misma()
    {
        Assert.Equal(VentanaAlfa.ClaveTarjeta("PRÓXIMAS 3 H"), VentanaAlfa.ClaveTarjeta("PRÓXIMAS 6 H"));
        Assert.NotEqual(VentanaAlfa.ClaveTarjeta("BÓVEDA DEL BRUJO · DIARIA"), VentanaAlfa.ClaveTarjeta("BÓVEDA DEL BRUJO · SEMANAL"));
    }
}

/// <summary>Pruebas de la 2.0: «¿Qué juegas?» pliega lo que no juegas y despliega lo que sí, sin tocar lo que plegaste tú.</summary>
public class PruebasVersion200
{
    [Fact]
    public void Lo_que_no_juegas_sale_plegado()
    {
        var plegadas = new HashSet<string> { "RUTINA DIARIA", "MUNDO CONTRA MUNDO" };
        AlfaWars.Datos.QueJuegas.Aplicar(plegadas, new[] { "abierto", "jcj", "grupo" }, new[] { "mcm", "abierto" });
        Assert.DoesNotContain("MUNDO CONTRA MUNDO", plegadas);   // juegas McM: se despliega
        Assert.Contains("INCURSIONES", plegadas);                // no juegas en grupo: plegadas
        Assert.Contains("FRACTALES DE HOY", plegadas);
        Assert.Contains("JcJ", plegadas);
        Assert.DoesNotContain("JEFES DEL MUNDO", plegadas);
        Assert.Contains("RUTINA DIARIA", plegadas);              // la que plegaste tú, se queda
        Assert.All(AlfaWars.Datos.QueJuegas.Modos.SelectMany(m => m.Tarjetas), t => Assert.Equal(t, AlfaWars.Interfaz.VentanaAlfa.ClaveTarjeta(t)));
    }

    [Fact]
    public void Solo_cambia_los_modos_que_cambias()
    {
        // Juegas en grupo pero plegaste Mazmorras a mano: marcar JcJ no te la despliega
        var plegadas = new HashSet<string> { "MAZMORRAS", "JcJ" };
        AlfaWars.Datos.QueJuegas.Aplicar(plegadas, new[] { "grupo" }, new[] { "grupo", "jcj" });
        Assert.Contains("MAZMORRAS", plegadas);
        Assert.DoesNotContain("JcJ", plegadas);
        // Quien viene de la 1.9 sin contestar: lo que juega sale de lo que tiene plegado (abrir y cerrar no despliega nada)
        var deAntes = new HashSet<string> { "INCURSIONES", "FRACTALES DE HOY", "MAZMORRAS" };
        var deducido = AlfaWars.Datos.QueJuegas.Deducir(deAntes);
        Assert.DoesNotContain("grupo", deducido);
        AlfaWars.Datos.QueJuegas.Aplicar(deAntes, deducido, deducido);
        Assert.Equal(3, deAntes.Count);
    }
}
