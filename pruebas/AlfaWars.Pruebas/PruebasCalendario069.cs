using System.IO;
using AlfaWars.Eventos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.6.9: el horario de un día se calcula una vez y da lo mismo que antes.</summary>
public class PruebasCalendario069
{
    private static readonly DateTime Hoy = new(2026, 11, 29, 16, 20, 0, DateTimeKind.Utc);

    [Fact]
    public void El_horario_de_un_dia_se_reutiliza()
    {
        // Otras pruebas en paralelo pueden sacar el día de la caché entre las dos llamadas: basta con que se reutilice alguna vez
        bool reutilizado = false;
        for (int i = 0; i < 20 && !reutilizado; i++) reutilizado = ReferenceEquals(Calendario.Dia(Hoy), Calendario.Dia(Hoy.AddHours(3)));
        Assert.True(reutilizado);
        Assert.NotEmpty(Calendario.Dia(Hoy));
    }

    [Fact]
    public void Filtrar_por_grupos_da_solo_esos_y_en_orden()
    {
        var jefes = Calendario.Grupos.Where(g => g.Id is "core-wb").ToList();
        var dia = Calendario.Dia(Hoy, jefes);
        Assert.NotEmpty(dia);
        Assert.All(dia, o => Assert.Equal("core-wb", o.Grupo.Id));
        Assert.Equal(dia.OrderBy(o => o.InicioUtc).Select(o => o.InicioUtc), dia.Select(o => o.InicioUtc));
    }

    [Fact]
    public void Proximos_solo_da_lo_que_sigue_o_empieza_en_la_ventana()
    {
        var l = Calendario.Proximos(Hoy, 3);
        Assert.NotEmpty(l);
        Assert.All(l, o => Assert.True(o.FinUtc > Hoy && o.InicioUtc < Hoy.AddHours(3)));
        Assert.Equal(l.OrderBy(o => o.InicioUtc).Select(o => o.InicioUtc), l.Select(o => o.InicioUtc));
    }

    [Fact]
    public void Una_ventana_de_48_horas_llega_hasta_pasado_manana()
    {
        // Antes solo se miraban ayer, hoy y mañana: lo de pasado mañana dentro de las 48 h se perdía
        var l = Calendario.Proximos(Hoy, 48);
        Assert.Contains(l, o => o.InicioUtc.Date == Hoy.Date.AddDays(2));
    }

    [Fact]
    public void Grupos_sueltos_que_no_son_del_calendario_tambien_funcionan()
    {
        var propios = Calendario.Leer(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contenido", "eventos.json")));
        var dia = Calendario.Dia(Hoy, propios.Take(2));
        Assert.All(dia, o => Assert.Contains(o.Grupo, propios.Take(2)));
    }
}
