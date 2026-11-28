using System.IO;
using AlfaWars.Eventos;

namespace AlfaWars.Pruebas;

public class PruebasEventos
{
    private static List<Grupo> Grupos() => Calendario.Leer(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contenido", "eventos.json")));
    private static readonly DateTime Dia = new(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Los_datos_incluidos_traen_todos_los_grupos()
    {
        var g = Grupos();
        Assert.True(g.Count >= 40);
        Assert.DoesNotContain(g, x => x.Nombre.Length == 0);     // la fila de la regla de tiempo no cuenta
        Assert.Contains(g, x => x.Id == "core-wb");
    }

    [Theory]
    [InlineData(0, 0, "Admiral Taidha Covington")]
    [InlineData(0, 15, "Svanir Shaman Chief")]
    [InlineData(0, 30, "Megadestroyer")]
    [InlineData(1, 0, "The Shatterer")]
    [InlineData(2, 0, "Golem Mark II")]
    public void Los_jefes_del_mundo_salen_a_su_hora(int hora, int minuto, string jefe)
    {
        var dia = Calendario.Dia(Dia, Grupos().Where(g => g.Id == "core-wb"));
        Assert.Contains(dia, o => o.InicioUtc == Dia.AddHours(hora).AddMinutes(minuto) && o.Fase.Nombre == jefe);
    }

    [Fact]
    public void Tequatl_sale_a_sus_seis_horas()
    {
        var horas = Calendario.Dia(Dia, Grupos().Where(g => g.Id == "core-hwb")).Where(o => o.Fase.Nombre.StartsWith("Tequatl"))
            .Select(o => o.InicioUtc.ToString("HH:mm")).ToList();
        Assert.Equal(new[] { "00:00", "03:00", "07:00", "11:30", "16:00", "19:00" }, horas);
    }

    [Fact]
    public void Hay_un_jefe_del_mundo_cada_15_minutos_todo_el_dia()
    {
        var dia = Calendario.Dia(Dia, Grupos().Where(g => g.Id == "core-wb"));
        Assert.Equal(96, dia.Count);
        Assert.All(dia.Zip(dia.Skip(1)), p => Assert.Equal(15, (p.Second.InicioUtc - p.First.InicioUtc).TotalMinutes));
    }

    [Fact]
    public void Ningun_dia_se_pasa_de_24_horas()
    {
        foreach (var o in Calendario.Dia(Dia, Grupos()))
            Assert.True(o.InicioUtc < Dia.AddDays(1), $"{o.Grupo.Nombre} empieza al día siguiente");
    }

    [Fact]
    public void Los_proximos_cruzan_la_medianoche()
    {
        var ahora = Dia.AddHours(23).AddMinutes(50);
        var p = Calendario.Proximos(ahora, 1, Grupos().Where(g => g.Id == "core-wb"));
        Assert.Contains(p, o => o.InicioUtc == Dia.AddDays(1) && o.Fase.Nombre == "Admiral Taidha Covington");
    }

    [Fact]
    public void Un_evento_en_curso_sale_en_los_proximos()
    {
        var ahora = Dia.AddMinutes(5);   // Taidha empezó a las 00:00 y dura 15 min
        var p = Calendario.Proximos(ahora, 0.5, Grupos().Where(g => g.Id == "core-wb"));
        Assert.True(p[0].EnCurso(ahora));
        Assert.Equal("Admiral Taidha Covington", p[0].Fase.Nombre);
    }

    [Theory]
    [InlineData("[&BKgBAAA=]", 424)]
    [InlineData("[&BN0HAAA=]", 2013)]
    [InlineData("[&BE4DAAA=]", 846)]
    public void Se_lee_el_id_del_codigo_de_chat(string chat, int id) => Assert.Equal(id, Calendario.IdDeChat(chat));

    [Theory]
    [InlineData("texto")]
    [InlineData("[&AgEAAA==]")]
    [InlineData(null)]
    public void Un_codigo_que_no_es_de_mapa_no_da_id(string? chat) => Assert.Null(Calendario.IdDeChat(chat));

    [Fact]
    public void Cada_jefe_del_mundo_tiene_su_clave_de_la_API()
    {
        var jefes = Grupos().Single(g => g.Id == "core-wb").Fases.Values;
        Assert.All(jefes, f => Assert.NotNull(Calendario.ClaveJefe(f)));
        Assert.Equal("inquest_golem_mark_ii", Calendario.ClaveJefe(jefes.Single(f => f.Nombre.Contains("Golem"))));
    }

    [Fact]
    public void Las_categorias_se_traducen()
    {
        Assert.Equal("Tyria central", Calendario.Categoria("Core Tyria"));
        Assert.Equal("Path of Fire", Calendario.Categoria("Path of Fire"));
    }
}
