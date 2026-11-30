using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Exploracion;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.9: exploración, buscador, Hoy y Cuenta.</summary>
public class PruebasExplorar089
{
    private static Buscador Crear()
    {
        var c = new Catalogo
        {
            Objetos =
            {
                new Objeto(1, "Espadón de Zojja", "Weapon", "Exotic", 80, "", false),
                new Objeto(2, "Moneda mística", "Trophy", "Rare", 0, "", false),
            },
        };
        c.Indexar();
        return new Buscador(c, new Dictionary<int, string> { [1] = "Zojja's Claymore", [2] = "Mystic Coin" });
    }

    [Fact]
    public void El_apostrofo_no_parte_la_palabra()
    {
        Assert.Equal("zojjas claymore", Buscador.Normalizar("Zojja's Claymore"));
        Assert.Contains(Crear().Buscar("zojjas claymore").resultados, h => h.Objeto.Id == 1);
    }

    [Fact]
    public void Las_palabras_de_enlace_no_son_obligatorias() =>
        Assert.Contains(Crear().Buscar("moneda de mistica").resultados, h => h.Objeto.Id == 2);

    [Fact]
    public void Un_parrafo_pegado_no_cuelga_el_buscador()
    {
        var largo = string.Join(' ', Enumerable.Repeat("palabra", 500));
        Assert.Empty(Crear().Buscar(largo).resultados);
    }

    [Fact]
    public void Con_dos_puntos_se_va_primero_al_mas_cercano()
    {
        var lejos = new Punto(TipoPunto.PuntoRuta, 1, "Lejos", 1000, 1000);
        var cerca = new Punto(TipoPunto.PuntoRuta, 2, "Cerca", 10, 10);
        Assert.Equal(new[] { 2, 1 }, Mapas.Ordenar(new[] { lejos, cerca }, (0f, 0f)).Select(p => p.Id));
    }

    [Fact]
    public void La_ruta_no_acaba_con_un_salto_de_vuelta_innecesario()
    {
        // En línea: 0, 10, 20, 30 desde -5 → el orden bueno es de izquierda a derecha sin volver
        var ps = new[] { 30f, 0f, 20f, 10f }.Select((x, i) => new Punto(TipoPunto.Interes, i, $"p{i}", x, 0)).ToList();
        var orden = Mapas.Ordenar(ps, (-5f, 0f)).Select(p => p.X).ToList();
        Assert.Equal(new[] { 0f, 10f, 20f, 30f }, orden);
    }

    [Fact]
    public void Los_codigos_se_copian_en_tandas_que_caben_en_el_chat()
    {
        var codigos = Enumerable.Range(0, 30).Select(i => "[&BDgAAAA=]");
        var tandas = VentanaAlfa.Tandas(codigos, 199);
        Assert.All(tandas, t => Assert.True(t.Length <= 199));
        Assert.Equal(30, tandas.Sum(t => t.Split(' ').Length));
    }

    [Fact]
    public void El_cofre_se_reconoce_tal_como_lo_guarda_la_cuenta()
    {
        var g = Calendario.Grupos.FirstOrDefault(x => x.Nombre.Contains("Dragon's Stand") || x.Nombre.Contains("Dragon"));
        if (g is null) return;
        var clave = Calendario.ClaveCofre(g.Nombre);
        var bonito = char.ToUpper(clave[0]) + clave[1..].Replace('_', ' ') + " heros choice chest";
        Assert.True(Calendario.CofreHecho(g, new[] { bonito }));
    }

    [Theory]
    [InlineData("Maguuma", "Heart of Thorns")]
    [InlineData("Desert", "Path of Fire")]
    [InlineData("Jade", "End of Dragons")]
    [InlineData("Tyria", "Tyria central")]
    public void Las_regiones_de_maestria_de_la_api_se_traducen(string api, string nombre) => Assert.Equal(nombre, Textos.Regiones[api]);
}
