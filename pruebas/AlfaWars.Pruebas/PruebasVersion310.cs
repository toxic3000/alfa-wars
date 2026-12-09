using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Juego;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 3.1: dentro del juego (ruta en el mapa y el minimapa, el lobo), recomendaciones y metas.</summary>
public class PruebasVersion310
{
    private static EstadoJugador J(bool mapa, float cx = 1000, float cy = 2000, float escala = 2, int bw = 200, int bh = 200, bool arriba = false, bool rota = false, float giro = 0, float px = 1000, float py = 2000) =>
        new(1, 15, 0, 0, 0, 0, 1, "Pj", 1, false, mapa, ContX: px, ContY: py, MapaCentroX: cx, MapaCentroY: cy, MapaEscala: escala,
            BrujulaAncho: bw, BrujulaAlto: bh, BrujulaArriba: arriba, BrujulaRota: rota, BrujulaGiro: giro);

    [Fact]
    public void Lee_lo_que_hace_falta_para_pintar_en_el_juego()
    {
        var b = new byte[1108 + 256];
        void F(int o, float v) => BitConverter.GetBytes(v).CopyTo(b, o);
        F(1108 + 68, 123.5f); F(1108 + 72, 456.25f); F(1108 + 76, 3.5f); F(1108 + 56, 1.25f);
        BitConverter.GetBytes((ushort)300).CopyTo(b, 1108 + 52); BitConverter.GetBytes((ushort)280).CopyTo(b, 1108 + 54);
        BitConverter.GetBytes(0x01u | 0x02u | 0x04u).CopyTo(b, 1108 + 48);
        var j = EnlaceMumble.Interpretar(b, new EnlaceMumble.Identidad("x", 1, 0, 1, false));
        Assert.Equal(123.5f, j.MapaCentroX); Assert.Equal(456.25f, j.MapaCentroY); Assert.Equal(3.5f, j.MapaEscala);
        Assert.Equal(300, j.BrujulaAncho); Assert.Equal(280, j.BrujulaAlto); Assert.Equal(1.25f, j.BrujulaGiro);
        Assert.True(j.MapaAbierto); Assert.True(j.BrujulaArriba); Assert.True(j.BrujulaRota);
    }

    [Fact]
    public void La_ruta_cae_en_su_sitio_en_el_mapa_grande()
    {
        var j = J(mapa: true);
        Assert.Equal((960, 540), Proyeccion.EnMapa(1000, 2000, j, 1920, 1080));          // el centro del mapa, en el centro de la pantalla
        Assert.Equal((1010, 520), Proyeccion.EnMapa(1100, 1960, j, 1920, 1080));         // 100 unidades a escala 2 = 50 px
        Assert.Equal((1020, 540), Proyeccion.EnMapa(1100, 2000, j, 1920, 1080, ajuste: 1.2));
    }

    [Fact]
    public void En_el_minimapa_y_fuera_de_el()
    {
        var j = J(mapa: false);
        var (mx, my, mw, mh) = Proyeccion.Minimapa(j, 1920, 1080);
        Assert.Equal((1720, 843, 200, 200), (mx, my, mw, mh));   // abajo a la derecha, sobre la barra
        Assert.Equal((1820, 943), Proyeccion.EnMinimapa(1000, 2000, j, 1920, 1080));   // el centro del minimapa
        Assert.Null(Proyeccion.EnMinimapa(5000, 2000, j, 1920, 1080));   // lejos: no se pinta
        Assert.Equal(0, Proyeccion.Minimapa(J(false, arriba: true), 1920, 1080).y);
        // Si gira con la cámara, el punto gira: 90° lleva «a la derecha» a «abajo» o «arriba»
        var g = Proyeccion.EnMinimapa(1100, 2000, J(false, rota: true, giro: (float)(Math.PI / 2)), 1920, 1080)!.Value;
        Assert.Equal(1820, g.x, 3);
        Assert.Null(Proyeccion.EnMinimapa(1000, 2000, J(false, bw: 0), 1920, 1080));
    }

    [Fact]
    public void El_lobo_por_defecto_segun_la_interfaz()
    {
        Assert.Equal((328, 3), Proyeccion.LoboPorDefecto(1));   // 3.6: un poco al lado del León Negro, no tan a la derecha
        Assert.True(Proyeccion.LoboPorDefecto(3).x > Proyeccion.LoboPorDefecto(1).x);
        Assert.True(Proyeccion.LoboPorDefecto(0).x < Proyeccion.LoboPorDefecto(1).x);
    }

    [Fact]
    public void El_plan_de_oro()
    {
        // Meta 200 o, tienes 50 o: vender 30 o, fabricar 20 o, y el resto (100 o) farmeando a 25 o/h = 4 h
        var p = MetaOro.Calcular(2_000_000, 500_000, 300_000, new[] { ("Lingote", 200_000L) }, ("Mapa X", 250_000));
        Assert.Equal(1_500_000, p.Falta);
        Assert.Equal(new[] { 300_000L, 200_000L, 1_000_000L }, p.Pasos.Select(x => x.oro));
        Assert.Equal(4, p.Horas!.Value, 3);
        Assert.Equal("oro:Sesion", p.Pasos[^1].accion);
        // Sin sesiones de farmeo: sin tiempo (no se inventa)
        Assert.Null(MetaOro.Calcular(2_000_000, 500_000, 0, Array.Empty<(string, long)>(), null).Horas);
        // Ya la tienes
        Assert.True(MetaOro.Calcular(2_000_000, 3_000_000, 0, Array.Empty<(string, long)>(), null).Conseguida);
        // Lo que se vende no pasa de lo que falta
        Assert.Equal(1_500_000, MetaOro.Calcular(2_000_000, 500_000, 9_000_000, Array.Empty<(string, long)>(), null).Pasos.Single().oro);
    }

    [Fact]
    public void Recomienda_lo_que_tienes_y_no_lo_completado()
    {
        var cat = new Catalogo
        {
            Fecha = DateTime.Now,
            Objetos =
            {
                new(1, "Alba", "Weapon", "Exotic", 80, "", false), new(2, "Amanecer", "Weapon", "Legendary", 80, "", false),
                new(3, "Botella", "Trophy", "Rare", 0, "", true), new(4, "Otra botella", "Trophy", "Rare", 0, "", true),
            },
            Recetas = { new(1, 2, 1, new[] { "Weaponsmith" }, 0, new[] { new Ingrediente(1, 1) }) },   // las de la Forja se recargan de sus archivos al indexar
            Logros =
            {
                new(10, "Club de la cerveza", "", Array.Empty<int>(), new[] { new Pedido(3, "Botella"), new Pedido(4, "Otra") }, 2, Tipo: "ItemSet"),
                new(11, "Hecha", "", Array.Empty<int>(), new[] { new Pedido(3, "Botella") }, 1, Tipo: "ItemSet"),
                new(12, "Casi", "", Array.Empty<int>(), new[] { new Pedido(0, "a"), new Pedido(0, "b"), new Pedido(0, "c"), new Pedido(0, "d") }, 4, Tipo: "ItemSet"),
            },
            Categorias = { new CategoriaLogro(1, "Col", "", "", 0, new[] { 10, 11, 12 }) },
        };
        cat.Indexar();
        var c = new DatosCuenta
        {
            Objetos = new() { [1] = 1, [3] = 1, [4] = 1 },
            LogrosHechos = new() { 11 },
            PasosHechos = new() { [10] = new() { 1 } },   // el paso de «Otra botella» ya lo hiciste
            AvanceLogros = new() { [12] = (3, 4) },
        };
        var pasos = Recomendaciones.PasosQueTienes(cat, c);
        var paso = Assert.Single(pasos);   // «Hecha» está completada: no sale
        Assert.Contains("«Botella»", paso.Titulo);
        Assert.Equal("logro:10", paso.Accion);
        var prec = Assert.Single(Recomendaciones.Precursores(cat, c, new HashSet<int>()));
        Assert.Contains("Amanecer", prec.Titulo);
        Assert.Empty(Recomendaciones.Precursores(cat, c, new HashSet<int> { 2 }));   // ya la tienes en la armería
        var casi = Assert.Single(Recomendaciones.ColeccionesCasi(cat, c));
        Assert.Equal(0.75, casi.Avance!.Value, 3);
    }
}
