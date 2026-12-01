using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 2.5: las rutas de legendarias sin pasos «no se sabe de dónde sale» (notas revisadas en la wiki).</summary>
public class PruebasVersion250
{
    // Los 49 que quedaban sin fuente en las rutas de las 205 legendarias (con los vendedores de la wiki ya consultados)
    private static readonly int[] Nuevos =
    {
        67122, 67120, 67123, 67133, 67116, 67132, 67126, 67153, 67119, 67121, 67129, 67134, 67125, 67130, 67127, 67149, 67124, 67154,
        81140, 81023, 81062, 81086, 81047, 81196, 81165, 81064, 81168, 81066, 81033, 81059, 81146, 81160, 81195, 81032,
        85953, 85787, 85937, 86381, 86339, 85869, 77302, 109363, 71597, 71533, 76030, 105256, 75962, 74065, 81296,
    };

    [Fact]
    public void Las_notas_nuevas_estan_y_dicen_algo()
    {
        var cat = Catalogos.Nuevo();   // al indexar se lee forja.json de verdad
        Assert.Equal(49, Nuevos.Distinct().Count());
        Assert.Contains("logro de fractales", cat.Fuentes[105196]);   // revisión: la chispa, por su logro (la omnipoción ya no se consigue)
        Assert.Contains("Ya no se puede conseguir", cat.Fuentes[105256]);
        Assert.Contains("Draconis Mons", cat.Fuentes[81140]);
        Assert.All(Nuevos, id => Assert.True(cat.Fuentes.TryGetValue(id, out var n) && n.Length > 30, $"falta la nota de {id}"));
        Assert.Contains("vales de torneo", cat.Fuentes[67122]);
        Assert.Contains("Piedra rúnica druídica", cat.Fuentes[81023]);
        Assert.Contains("Mundo contra Mundo", cat.Fuentes[81296]);
    }

    [Fact]
    public void La_ruta_usa_la_nota_en_vez_de_no_se_sabe()
    {
        var cat = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos = { new(81296, "Pincho legendario", "Trophy", "Legendary", 0, "", true), new(9_100_001, "Algo raro", "Trophy", "Rare", 0, "", true) },
        };
        cat.Indexar();
        var g = new GeneradorRuta(cat, null);
        var pincho = g.Generar(81296);
        Assert.Equal(Fuente.Nota, pincho.Fuente);
        Assert.Contains("Mundo contra Mundo", pincho.Detalle);
        // Lo que de verdad no se sabe, sigue diciéndolo (y la wiki se consulta aparte)
        Assert.Equal(Fuente.Desconocida, g.Generar(9_100_001).Fuente);
    }
}
