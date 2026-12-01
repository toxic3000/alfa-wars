using AlfaWars.Api;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.13: lo que salió al revisar la enciclopedia.</summary>
public class PruebasBuscador0913
{
    private static Buscador Crear()
    {
        var c = new Catalogo
        {
            Objetos =
            {
                new Objeto(19976, "Moneda mística", "Trophy", "Rare", 0, "", false),
                new Objeto(500, "Bolsa de monedas místicas", "Container", "Fine", 0, "", false),
                new Objeto(5, "Poción", "Consumable", "Fine", 0, "", false),
                new Objeto(46738, "Espadón del alba", "Weapon", "Rare", 80, "", false),
            },
        };
        c.Indexar();
        return new Buscador(c);
    }

    private static int[] Ids(string texto) => Crear().Buscar(texto).resultados.Select(h => h.Objeto.Id).ToArray();

    [Fact]
    public void Una_palabra_de_enlace_no_esconde_el_que_buscabas()
    {
        var r = Ids("moneda de mistica");
        Assert.Contains(500, r);
        Assert.Contains(19976, r);   // antes desaparecía: no tiene «de»
    }

    [Fact]
    public void Un_enlace_que_no_es_de_un_objeto_no_se_busca_como_nombre()
    {
        var receta = "[&" + Convert.ToBase64String(new byte[] { 0x0B, 0x01, 0x00, 0x00 }) + "]";
        Assert.Empty(Ids(receta));
        var espadon = "[&" + Convert.ToBase64String(new byte[] { 0x02, 0x01, 0x92, 0xB6, 0x00, 0x00 }) + "]";   // 46738
        Assert.Equal(new[] { 46738 }, Ids("mira esto " + espadon + " qué bonito"));   // pegado dentro de un texto
    }

    [Fact]
    public void Con_signo_no_es_un_numero_de_objeto() => Assert.DoesNotContain(5, Ids("+5"));

    [Fact]
    public void Lo_engarzado_es_tuyo_pero_no_se_vende_asi()
    {
        Assert.True(DatosCuenta.NoSeVende("Banco" + DatosCuenta.Engarzado));
        Assert.False(DatosCuenta.NoSeVende("Banco"));
    }
}
