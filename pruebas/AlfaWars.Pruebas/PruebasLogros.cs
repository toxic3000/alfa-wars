using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.3.9: puntos de logro como los cuenta el juego y «casi completados» que se pueden completar.</summary>
public class PruebasLogros
{
    // Tres niveles: 1 → 5 puntos, 5 → 10, 10 → 10 (25 en total)
    private static Logro L(int id, string[]? flags = null) =>
        new(id, $"Logro {id}", "", Array.Empty<int>(), Array.Empty<Pedido>(), 10, Flags: flags, Niveles: new[] { 1, 5, 10 }, PuntosNivel: new[] { 5, 10, 10 });

    [Fact]
    public void Cuenta_los_niveles_alcanzados()
    {
        Assert.Equal(0, PuntosLogro.DeLogro(L(1), false, 0));
        Assert.Equal(15, PuntosLogro.DeLogro(L(1), false, 7));
        Assert.Equal(25, PuntosLogro.DeLogro(L(1), true, 0));
    }

    [Fact]
    public void Las_repeticiones_suman_hasta_el_tope()
    {
        // 3 repeticiones (75) + 15 de la vuelta actual = 90, con tope de 50
        Assert.Equal(50, PuntosLogro.DeLogro(L(1), false, 7, repetido: 3, tope: 50));
        Assert.Equal(90, PuntosLogro.DeLogro(L(1), false, 7, repetido: 3, tope: int.MaxValue));
    }

    [Fact]
    public void Sin_saber_el_tope_no_se_inventan_puntos()
    {
        Assert.Equal(15, PuntosLogro.DeLogro(L(1), false, 7, repetido: 3, tope: -1));
    }

    [Fact]
    public void El_total_suma_repetibles_diarios_y_mensuales()
    {
        var cat = new Catalogo { Fecha = DateTime.Now, Logros = new() { L(1), L(2), L(3) } };
        cat.Indexar();
        var c = new DatosCuenta
        {
            LogrosHechos = new() { 1 },
            AvanceLogros = new() { [2] = (5, 10), [3] = (1, 10) },
            Repeticiones = new() { [3] = 4 },
            TopesRepetibles = new() { [3] = 60 },
            PuntosDiarios = 350,
            PuntosMensuales = 20,
        };
        // 25 + 15 + min(4×25 + 5, 60) + 350 + 20
        Assert.Equal(25 + 15 + 60 + 370, PuntosLogro.Total(cat, c));
    }

    [Fact]
    public void Los_historicos_y_los_que_el_juego_ignora_no_salen_en_casi()
    {
        var historico = new GrupoLogro(PuntosLogro.GrupoHistorico, "Logros históricos", 1, new[] { 73 });
        var normal = new GrupoLogro("otro", "Logros generales", 2, new[] { 10 });
        var cat = new Catalogo
        {
            Fecha = DateTime.Now,
            Logros = new() { L(1), L(2), L(3, new[] { "IgnoreNearlyComplete" }) },
            Categorias = new() { new CategoriaLogro(73, "Logros retirados", "", "", 1, new[] { 1 }), new CategoriaLogro(10, "Asesino", "", "", 1, new[] { 2, 3 }) },
            Grupos = new() { historico, normal },
        };
        cat.Indexar();
        Assert.True(PuntosLogro.Historico(cat, cat.LogroPorId[1]));
        Assert.False(PuntosLogro.ParaCasi(cat, cat.LogroPorId[1]));
        Assert.True(PuntosLogro.ParaCasi(cat, cat.LogroPorId[2]));
        Assert.False(PuntosLogro.ParaCasi(cat, cat.LogroPorId[3]));
    }

    [Fact]
    public void Los_ocultos_no_salen_en_casi()   // 0.9.12: el juego no los enseña hasta hacerlos
    {
        var cat = new Catalogo
        {
            Fecha = DateTime.Now,
            Logros = new() { L(5), L(6, new[] { "Hidden" }) },
            Categorias = new() { new CategoriaLogro(10, "Asesino", "", "", 1, new[] { 5, 6 }) },
            Grupos = new() { new GrupoLogro("otro", "Logros generales", 2, new[] { 10 }) },
        };
        cat.Indexar();
        Assert.True(PuntosLogro.ParaCasi(cat, cat.LogroPorId[5]));
        Assert.False(PuntosLogro.ParaCasi(cat, cat.LogroPorId[6]));
    }
}
