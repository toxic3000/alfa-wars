using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.3.5: un buscador que entiende lo que escribes.</summary>
public class PruebasBuscador
{
    private static Buscador Crear()
    {
        var c = new Catalogo
        {
            Objetos =
            {
                new Objeto(19721, "Pegote de ectoplasma", "CraftingMaterial", "Exotic", 0, "", false),
                new Objeto(19719, "Pegote inmenso de ectoplasma", "CraftingMaterial", "Exotic", 0, "", false),
                new Objeto(19976, "Moneda mística", "Trophy", "Rare", 0, "", false),
                new Objeto(30699, "Amanecer", "Weapon", "Exotic", 80, "", false),
                new Objeto(30700, "Amanecer, volumen 1", "Trophy", "Basic", 0, "", false),
                new Objeto(46738, "Espadón del alba", "Weapon", "Rare", 80, "", false),
                new Objeto(23029, "Hoz de recolección de cobre", "Gathering", "Basic", 1, "", false),
                new Objeto(24277, "Montón de polvo cristalino", "CraftingMaterial", "Rare", 0, "", false),
                new Objeto(1, "Poción fría", "Consumable", "Fine", 0, "", false),
            },
        };
        c.Indexar();
        var en = new Dictionary<int, string> { [19721] = "Glob of Ectoplasm", [19719] = "Massive Glob of Ectoplasm", [19976] = "Mystic Coin", [30699] = "Dawn", [24277] = "Pile of Crystalline Dust", [1] = "Cold Potion" };
        return new Buscador(c, en);
    }

    private static int[] Ids(string texto, Func<Objeto, bool>? filtro = null) => Crear().Buscar(texto, filtro).resultados.Select(h => h.Objeto.Id).ToArray();

    [Theory]
    [InlineData("Amanecer, volumen 1", "amanecer volumen 1")]
    [InlineData("Poción FRÍA", "pocion fria")]
    [InlineData("  ¡Hola!  ", "hola")]
    public void Normaliza_sin_tildes_ni_signos(string texto, string esperado) => Assert.Equal(esperado, Buscador.Normalizar(texto));

    [Fact]
    public void Sin_tildes_ni_mayusculas() => Assert.Equal(new[] { 1 }, Ids("POCION"));

    [Fact]
    public void Palabras_en_cualquier_orden() => Assert.Equal(new[] { 19721 }, Ids("ectoplasma pegote").Take(1));

    [Fact]
    public void Por_el_nombre_en_ingles()
    {
        var (r, _) = Crear().Buscar("glob of ectoplasm");
        Assert.Equal(19721, r[0].Objeto.Id);
        Assert.Equal("Glob of Ectoplasm", r[0].Ingles);
        Assert.Contains(r, h => h.Objeto.Id == 19719);
    }

    [Fact]
    public void Lo_exacto_va_primero() => Assert.Equal(30699, Ids("amanecer")[0]);

    [Fact]
    public void En_espanol_antes_que_en_ingles_si_empatan()
    {
        var r = Crear().Buscar("moneda").resultados;
        Assert.Null(r[0].Ingles);
    }

    [Theory]
    [InlineData("[&AgH1WQAA]", 23029)]
    [InlineData("19721", 19721)]
    public void Por_codigo_de_chat_o_por_numero(string texto, int id) => Assert.Equal(id, Ids(texto)[0]);

    [Theory]
    [InlineData("[&AgH1WQAA]", 23029)]
    [InlineData("[&AgEJTgAA]", 19977)]
    public void Lee_el_codigo_de_chat_de_un_objeto(string chat, int id) => Assert.Equal(id, Buscador.IdDeChat(chat));

    [Theory]
    [InlineData("[&BKgBAAA=]")]      // punto de ruta, no objeto
    [InlineData("[&nobase64!]")]
    [InlineData("hola")]
    public void Un_codigo_que_no_es_de_objeto_no_da_id(string texto) => Assert.Null(Buscador.IdDeChat(texto));

    [Fact]
    public void Corrige_erratas()
    {
        var (r, corregida) = Crear().Buscar("amaneser");
        Assert.Equal("amanecer", corregida);
        Assert.Equal(30699, r[0].Objeto.Id);
    }

    [Fact]
    public void Corrige_tambien_en_ingles()
    {
        var (r, corregida) = Crear().Buscar("ectoplasn");
        Assert.NotNull(corregida);
        Assert.Contains(r, h => h.Objeto.Id == 19721);
    }

    [Fact]
    public void No_inventa_si_no_hay_nada_parecido()
    {
        var (r, corregida) = Crear().Buscar("xqzwv");
        Assert.Empty(r);
        Assert.Null(corregida);
    }

    [Fact]
    public void Las_palabras_a_medio_escribir_no_se_corrigen()
    {
        var (r, corregida) = Crear().Buscar("ectopl");
        Assert.Null(corregida);
        Assert.Equal(2, r.Count);
    }

    [Fact]
    public void Respeta_los_filtros() => Assert.Equal(new[] { 30699 }, Ids("amanecer", o => o.Tipo == "Weapon"));

    [Fact]
    public void Funciona_sin_nombres_en_ingles()
    {
        var c = new Catalogo { Objetos = { new Objeto(5, "Moneda mística", "Trophy", "Rare", 0, "", false) } };
        c.Indexar();
        var b = new Buscador(c);
        Assert.False(b.ConIngles);
        Assert.Single(b.Buscar("mistica").resultados);
        Assert.Empty(b.Buscar("mystic coin").resultados);
    }

    [Theory]
    [InlineData("amanecer", "amaneser", 1)]
    [InlineData("filosofal", "filozofal", 1)]
    [InlineData("abc", "abc", 0)]
    [InlineData("perro", "gatos", 4)]      // 5 cambios: pasa del máximo (3), devuelve máximo + 1
    public void Distancia_de_edicion(string a, string b, int d) => Assert.Equal(d, Buscador.Distancia(a, b, 3));
}
