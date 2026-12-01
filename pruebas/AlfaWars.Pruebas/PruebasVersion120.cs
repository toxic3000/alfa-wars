using AlfaWars.Api;
using AlfaWars.Comercio;
using AlfaWars.Datos;
using AlfaWars.Objetivos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 1.2: incursiones por alas, aclamación en oro, temporada de la Bóveda y plazos de las rutas.</summary>
public class PruebasVersion120
{
    [Fact]
    public void Las_incursiones_van_por_sus_ocho_alas()
    {
        Assert.Equal(8, Diarios.Incursiones.Length);
        Assert.Equal(new[] { "vale_guardian", "spirit_woods", "gorseval", "sabetha" }, Diarios.Incursiones[0].encuentros.Select(e => e.id));
        Assert.Equal(30, Diarios.TotalEncuentros);
        Assert.All(Diarios.Incursiones.Select((a, i) => (a, i)), x => Assert.StartsWith($"Ala {x.i + 1} · ", x.a.nombre));
        Assert.Contains(Diarios.RecompensasIncursion, r => r.moneda && r.id == 28);
    }

    [Fact]
    public void Una_oferta_con_limite_no_cuenta_mas_compras_de_las_que_quedan()
    {
        var c = new Conversion(1, "x", 50, 0, 1, 100.0, 100_000) { Limite = 2 };
        Assert.Equal(2, c.Compras(1_000));
        Assert.Equal(20, (c with { Limite = null }).Compras(1_000));
    }

    [Fact]
    public void Quedan_las_diarias_y_semanales_hasta_el_fin_de_temporada()
    {
        var ahora = new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc);    // martes
        var fin = new DateTime(2026, 12, 8, 17, 0, 0, DateTimeKind.Utc);     // martes siguiente
        Assert.Equal(7, TemporadaBoveda.Diarias(ahora, fin));
        Assert.Equal(1, TemporadaBoveda.Semanales(ahora, fin));              // el lunes 7 a las 07:30 UTC
        Assert.Equal(0, TemporadaBoveda.Semanales(ahora, new DateTime(2026, 12, 7, 7, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(6, TemporadaBoveda.Diarias(ahora, new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc)));   // el reinicio del fin no cuenta
    }

    [Fact]
    public void Una_oferta_de_una_compra_no_da_valor_a_toda_la_aclamacion()
    {
        var opciones = new[]
        {
            new Conversion(1, "raro", 10, 0, 1, 1000.0, 100_000) { Limite = 1 },     // 10 puntos a 1.000 cobre
            new Conversion(2, "normal", 100, 0, 1, 10.0, 100_000) { Limite = 50 },  // el resto a 10 cobre
        };
        var (cobre, usada) = Analisis.ValorAclamacion(opciones, 1_010);
        Assert.Equal(1_010, usada);
        Assert.Equal(10 * 1000.0 + 1000 * 10.0, cobre);
        Assert.True(cobre / usada < 20);   // antes valía lo de la mejor oferta para los 1.010
    }

    [Fact]
    public void Un_bloqueo_en_varias_ramas_suma_lo_que_falta()
    {
        var raiz = new NodoRuta { Id = 1, Necesitas = 1 };
        Objeto Don() => new(19678, "Don de la batalla", "Trophy", "Legendary", 0, "", true);
        raiz.Hijos.Add(new NodoRuta { Id = 19678, Necesitas = 1, Fuente = Fuente.Nota, Objeto = Don() });
        raiz.Hijos.Add(new NodoRuta { Id = 19678, Necesitas = 2, Fuente = Fuente.Nota, Objeto = Don() });
        var b = Assert.Single(GeneradorRuta.Plazos(raiz).bloqueos);
        Assert.StartsWith("3 × ", b.nombre);
    }

    [Fact]
    public void El_plan_de_temporada_suma_lo_que_queda_y_lo_compara_con_la_tienda()
    {
        static TareaBoveda T(int a, bool r) => new("t", "PvE", 0, 1, a, r);
        var c = new DatosCuenta
        {
            Cartera = new() { (63, 500) },
            BovedaDiaria = new Boveda(1, 3, false, new() { T(10, true), T(10, false), T(10, false) }, 20),
            BovedaSemanal = new Boveda(0, 3, false, new() { T(50, false), T(50, false) }, 100),
            BovedaEspecial = new Boveda(0, 1, true, new() { T(30, false), T(30, true) }),
            TiendaBoveda = new()
            {
                new OfertaBoveda(1, 1, "Featured", 400, 0, 1),
                new OfertaBoveda(2, 1, "Normal", 100, 1, 3),     // quedan 2
                new OfertaBoveda(3, 1, "Legacy", 900, 0, 1),     // de otra temporada: no cuenta
                new OfertaBoveda(4, 1, "Normal", 1, 0, null),    // sin límite: no cuenta
            },
        };
        var p = TemporadaBoveda.Calcular(new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 8, 17, 0, 0, DateTimeKind.Utc), c)!;
        // hoy: 20 + meta 20; 7 diarias × 50; semana: 100 + meta 100; 1 semanal × 200; especial: 30
        Assert.Equal(40 + 350 + 200 + 200 + 30, p.PorGanar);
        Assert.Equal(600, p.CosteQueda);
        Assert.Equal(0, p.Faltan);
        Assert.Equal(1, p.PorComprar[0].Objeto);                          // la destacada primero
        Assert.Null(TemporadaBoveda.Calcular(DateTime.UtcNow, DateTime.UtcNow.AddDays(-1), c));
    }

    [Fact]
    public void La_ruta_dice_los_dias_minimos_y_lo_que_no_se_compra()
    {
        var raiz = new NodoRuta { Id = 1, Necesitas = 1 };
        var diario = new NodoRuta { Id = 46742, Necesitas = 5, Tienes = 2, Fuente = Fuente.Receta, Receta = new Receta(1, 46742, 1, new[] { "Weaponsmith" }, 450, Array.Empty<Ingrediente>()) };
        var exploracion = new NodoRuta { Id = 19677, Necesitas = 2, Fuente = Fuente.Nota, Objeto = new Objeto(19677, "Don de la exploración", "Trophy", "Legendary", 0, "", true) };
        var debajo = new NodoRuta { Id = 99, Necesitas = 1, Fuente = Fuente.Desconocida, Objeto = new Objeto(99, "Algo", "Trophy", "Rare", 0, "", true) };
        exploracion.Hijos.Add(debajo);
        var hecho = new NodoRuta { Id = 19678, Necesitas = 1, Tienes = 1, Fuente = Fuente.Tienes };
        raiz.Hijos.AddRange(new[] { diario, exploracion, hecho });
        var (dias, _, bloqueos) = GeneradorRuta.Plazos(raiz);
        Assert.Equal(3, dias);
        Assert.Single(bloqueos);                                           // lo de debajo de un bloqueo ya va incluido; lo hecho no sale
        Assert.Contains("mapa del mundo", bloqueos[0].como);
    }
}
