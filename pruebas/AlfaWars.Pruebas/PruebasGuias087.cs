using AlfaWars.Datos;
using AlfaWars.Guias;
using AlfaWars.Juego;
using AlfaWars.Objetivos;
using static AlfaWars.Pruebas.Catalogos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.7: guías del panel y comparación de modos por lo que de verdad pagas.</summary>
public class PruebasGuias087
{
    private static EstadoJugador En(float x, float z) => new(1, 15, x, 0, z, 0, 1, "Toxica", 1, false, false);

    private static Guia DosPasosAqui() => new()
    {
        Id = "g", Titulo = "Prueba",
        Pasos = new()
        {
            new Paso { Texto = "Ve al herrero", Mapa = 15, Destino = new[] { 0f, 0f, 0f }, Radio = 8 },
            new Paso { Texto = "Habla con el herrero", Mapa = 15, Destino = new[] { 1f, 0f, 1f }, Radio = 8 },
            new Paso { Texto = "Vuelve", Tipo = "manual" },
        },
    };

    [Fact]
    public void Volver_atras_a_un_paso_en_el_que_estas_no_lo_salta_otra_vez()
    {
        var ahora = DateTime.Now;
        var m = new MotorGuia(() => ahora);
        m.Iniciar(DosPasosAqui(), 1);
        m.Anterior();                                   // vuelves a «Ve al herrero» estando en el herrero
        ahora = ahora.AddSeconds(5);
        Assert.False(m.Actualizar(En(0, 0), null));     // no se da por hecho mientras sigues ahí
        Assert.Equal(0, m.Indice);
        Assert.False(m.Actualizar(En(50, 50), null));   // te alejas…
        Assert.True(m.Actualizar(En(0, 0), null));      // …y al volver, sí
    }

    [Fact]
    public void Dos_pasos_en_el_mismo_sitio_dejan_leer_el_segundo()
    {
        var ahora = DateTime.Now;
        var m = new MotorGuia(() => ahora);
        m.Iniciar(DosPasosAqui());
        Assert.False(m.Actualizar(En(50, 50), null));   // llegas desde lejos
        Assert.True(m.Actualizar(En(0, 0), null));      // paso 1 hecho
        Assert.False(m.Actualizar(En(0, 0), null));     // el 2 está aquí mismo, pero espera un momento
        ahora = ahora.AddSeconds(2);
        Assert.True(m.Actualizar(En(0, 0), null));
        Assert.Equal(2, m.Indice);
    }

    [Fact]
    public void Una_guia_hecha_a_mano_con_fallos_pequenos_se_arregla_al_cargar()
    {
        var g = new Guia { Id = "", Titulo = null!, Pasos = new() { null!, new Paso { Texto = null!, Tipo = "Llegar", Radio = 0, Destino = new[] { 1f, 2f, 3f } } } };
        CargadorGuias.Sanear(g, "mi-guia");
        Assert.Equal("mi-guia", g.Id);
        Assert.Equal("mi-guia", g.Titulo);
        var p = Assert.Single(g.Pasos);
        Assert.Equal("", p.Texto);
        Assert.Equal("llegar", p.Tipo);
        Assert.Equal(8, p.Radio);
    }

    [Fact]
    public void Barato_compara_lo_que_pagas_por_lo_que_te_falta_no_el_precio_por_unidad()
    {
        // El mango se fabrica de 5 en 5 con 1 lingote (500 c): 100 c/u «en papel», pero para 1 mango pagas 500.
        // En el Bazar está a 150: para 1 mango, mejor comprarlo.
        var precios = new Dictionary<int, int> { [Mango] = 150, [Lingote] = 500, [Mineral] = 1000 };
        var r = new GeneradorRuta(Nuevo(), null, precios: precios).Generar(Mango, 1);
        Assert.Equal(Fuente.Bazar, r.Fuente);
        // Para 5 mangos, la tanda sí compensa (500 frente a 750)
        var r5 = new GeneradorRuta(Nuevo(), null, precios: precios).Generar(Mango, 5);
        Assert.Equal(Fuente.Receta, r5.Fuente);
    }

    [Fact]
    public void Comprar_elige_el_vendedor_si_cobra_menos_oro_que_el_bazar()
    {
        var c = Nuevo();
        c.Vendedores[Lingote] = new() { new Venta("Mercader", new[] { new Precio(1, null, 80) }) };
        var r = new GeneradorRuta(c, null, precios: new Dictionary<int, int> { [Lingote] = 200 }, modo: ModoRuta.Comprar).Generar(Lingote, 3);
        Assert.Equal(Fuente.Vendedor, r.Fuente);
    }
}
