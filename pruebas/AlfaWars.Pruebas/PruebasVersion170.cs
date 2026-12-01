using AlfaWars.Comercio;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 1.7: el seguimiento (ritmo de tus objetivos, historial de un año, fotos de tu cuenta, días y farmeos).</summary>
public class PruebasVersion170
{
    private static readonly DateTime Hoy = new(2026, 12, 1, 12, 0, 0);

    [Fact]
    public void El_avance_de_la_semana_no_compara_hoy_con_hoy()
    {
        // Antes: con un día de hace 10 y el de hoy, comparaba hoy con hoy y decía «sin avance esta semana»
        var h = new SortedDictionary<string, double> { ["2026-11-21"] = 0.40, ["2026-12-01"] = 0.50 };
        var (cambio, dias, _) = Seguimiento.Ritmo(h, Hoy, 0.50);
        Assert.Equal(0.10, cambio, 3);
        Assert.Equal(10, dias);
        Assert.Equal((0, 0), (Seguimiento.Ritmo(new SortedDictionary<string, double> { ["2026-12-01"] = 0.5 }, Hoy, 0.5).cambio, Seguimiento.Ritmo(new SortedDictionary<string, double> { ["2026-12-01"] = 0.5 }, Hoy, 0.5).dias));
    }

    [Fact]
    public void A_este_ritmo_dice_cuando_terminas()
    {
        // 1 % al día durante 10 días: del 50 % al 100 % faltan 50 días
        var h = new SortedDictionary<string, double> { ["2026-11-21"] = 0.40 };
        Assert.Equal(50, Seguimiento.Ritmo(h, Hoy, 0.50).diasParaTerminar);
        Assert.Null(Seguimiento.Ritmo(h, Hoy, 0.30).diasParaTerminar);   // si retrocede, no se inventa una fecha
        Assert.Equal("7 semanas", Seguimiento.Plazo(50));
        Assert.Equal("5 días", Seguimiento.Plazo(5));
    }

    [Fact]
    public void El_historial_guarda_un_año_cada_dia_reciente_y_semanal_antes()
    {
        var h = new SortedDictionary<string, double>();
        for (int i = 0; i < 400; i++) h[Hoy.AddDays(-i).ToString("yyyy-MM-dd")] = i;
        Seguimiento.Adelgazar(h, Hoy);
        Assert.Contains(Hoy.ToString("yyyy-MM-dd"), h.Keys);
        Assert.Contains(Hoy.AddDays(-59).ToString("yyyy-MM-dd"), h.Keys);                // los últimos 60, todos
        Assert.DoesNotContain(Hoy.AddDays(-380).ToString("yyyy-MM-dd"), h.Keys);         // más de un año: fuera
        var viejos = h.Keys.Where(k => DateTime.Parse(k) < Hoy.Date.AddDays(-60)).ToList();
        Assert.InRange(viejos.Count, 40, 47);                                             // ~1 por semana
        Assert.Equal(viejos.Count, viejos.Select(k => System.Globalization.ISOWeek.GetWeekOfYear(DateTime.Parse(k)) * 10000 + System.Globalization.ISOWeek.GetYear(DateTime.Parse(k))).Distinct().Count());
    }

    [Fact]
    public void Las_fotos_de_tu_cuenta_comparan_con_hace_n_dias()
    {
        Instantanea F(int p) => new(p, 0, 0, 0, 0, 0, 0, 0, 0);
        var dias = new SortedDictionary<string, Instantanea> { ["2026-11-20"] = F(100), ["2026-11-24"] = F(150), ["2026-11-30"] = F(200) };
        Assert.Equal(150, Instantaneas.Hace(dias, Hoy, 7)!.Value.foto.Puntos);    // la más reciente de hace 7 días o más
        Assert.Equal(100, Instantaneas.Hace(dias, Hoy, 90)!.Value.foto.Puntos);   // si no hay tan antigua, la primera
        Assert.Null(Instantaneas.Hace(new SortedDictionary<string, Instantanea>(), Hoy, 7));
    }

    [Fact]
    public void El_mejor_y_el_peor_dia_solo_entre_dias_contados_igual()
    {
        var dias = new List<KeyValuePair<string, long>> { new("2026-11-28", 1000), new("2026-11-29", 1500), new("2026-11-30", 900), new("2026-12-01", 5000) };
        var metodos = new Dictionary<string, int> { ["2026-11-28"] = 3, ["2026-11-29"] = 3, ["2026-11-30"] = 3, ["2026-12-01"] = 2 };
        var c = Historial.CambiosDiarios(dias, metodos, 3);
        Assert.Equal(new[] { 500L, -600L }, c.Select(x => x.cambio));   // el salto al día contado de otra forma no cuenta
        var hueco = new List<KeyValuePair<string, long>> { new("2026-11-20", 1000), new("2026-11-25", 9000), new("2026-11-26", 9500) };
        Assert.Equal(new[] { 500L }, Historial.CambiosDiarios(hueco, new Dictionary<string, int> { ["2026-11-20"] = 3, ["2026-11-25"] = 3, ["2026-11-26"] = 3 }, 3).Select(x => x.cambio));   // 5 días sin abrir no son «un día»
    }

    [Fact]
    public void Las_fechas_no_dependen_del_idioma_de_Windows()
    {
        var antes = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("th-TH");   // calendario budista: 2569
            Assert.Equal("2026-12-01", Fechas.Clave(Hoy));
            Assert.Equal(new DateTime(2026, 12, 1), Fechas.Dia("2026-12-01"));
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = antes; }
    }

    [Fact]
    public void Los_farmeos_se_juntan_por_nombre_con_su_media_real()
    {
        var s = new[]
        {
            new SesionFarmeo { Nombre = "Drizzlewood", Segundos = 3600, Total = 300_000 },
            new SesionFarmeo { Nombre = "drizzlewood ", Segundos = 7200, Total = 300_000 },
            new SesionFarmeo { Nombre = "Fractales", Segundos = 3600, Total = 500_000 },
        };
        var g = Sesiones.PorNombre(s);
        Assert.Equal("Fractales", g[0].nombre);
        var d = g.Single(x => x.nombre == "Drizzlewood");
        Assert.Equal(2, d.sesiones);
        Assert.Equal(200_000, d.media);      // 600.000 en 3 h (no la media de 300.000 y 150.000)
        Assert.Equal(300_000, d.mejor);
    }
}
