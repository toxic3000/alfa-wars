using System.IO;
using System.Text.Json;
using AlfaWars.Comercio;
using AlfaWars.Datos;
using AlfaWars.Exploracion;
using AlfaWars.Guias;
using AlfaWars.Juego;
using AlfaWars.Personajes;

namespace AlfaWars.Pruebas;

public class PruebasExploracion
{
    private static EstadoJugador Jugador(float x, float y, float miraX, float miraZ) =>
        new(1, 15, 0, 0, 0, miraX, miraZ, "Prueba", 1, false, false, x, y, 5);

    [Theory]
    [InlineData(0f, 1f, 0)]     // mirando al norte, punto al norte → de frente
    [InlineData(1f, 0f, -90)]   // mirando al este → el norte queda a la izquierda
    [InlineData(-1f, 0f, 90)]   // mirando al oeste → a la derecha
    public void La_flecha_apunta_bien(float miraX, float miraZ, double esperado)
    {
        var punto = new Punto(TipoPunto.PuntoRuta, 1, "Norte", 100, 0);        // en el continente, y crece hacia el sur
        var (_, angulo) = Mapas.Rumbo(Jugador(100, 100, miraX, miraZ), punto);
        Assert.Equal(esperado, angulo, 3);
    }

    [Fact]
    public void La_distancia_esta_en_metros()
    {
        var (metros, _) = Mapas.Rumbo(Jugador(0, 100, 0, 1), new Punto(TipoPunto.Vista, 1, "", 0, 0));
        Assert.Equal(60.96f, metros, 2);   // 100 unidades × 0,6096 m
    }

    [Fact]
    public void Se_marca_al_llegar_segun_el_radio_del_tipo()
    {
        var corazon = new Punto(TipoPunto.Corazon, 1, "", 0, 0);
        var vista = new Punto(TipoPunto.Vista, 2, "", 0, 0);
        var j = Jugador(20, 0, 0, 1);
        Assert.True(Mapas.Cerca(j, corazon));    // los corazones son zonas grandes
        Assert.False(Mapas.Cerca(j, vista));     // las vistas hay que escalarlas
    }

    [Fact]
    public void El_recorrido_mejorado_no_es_mas_largo_que_el_simple()
    {
        var azar = new Random(7);
        var puntos = Enumerable.Range(1, 60).Select(i => new Punto(TipoPunto.Interes, i, "", azar.Next(0, 3000), azar.Next(0, 3000))).ToList();
        var ruta = Mapas.Ordenar(puntos, (0, 0));
        Assert.Equal(60, ruta.Select(p => p.Id).Distinct().Count());
        // Vecino más cercano sin mejorar, para comparar
        var pend = puntos.ToList(); var simple = new List<Punto>(); (float x, float y) c = (0, 0);
        while (pend.Count > 0) { var s = pend.MinBy(p => (p.X - c.x) * (p.X - c.x) + (p.Y - c.y) * (p.Y - c.y))!; simple.Add(s); pend.Remove(s); c = (s.X, s.Y); }
        Assert.True(Mapas.Metros(ruta) <= Mapas.Metros(simple) + 0.01);
    }
}

public class PruebasBazar
{
    [Fact]
    public void La_comision_del_15_por_ciento_se_descuenta()
    {
        var p = new PrecioBazar(1, Compra: 1000, Venta: 1200, Demanda: 500, Oferta: 500, DateTime.Now);
        Assert.Equal(850, p.NetoRapido(1));
        Assert.Equal(1020, p.NetoVenta(1));
        Assert.Equal(20, p.Margen);
        Assert.False(p.PocaDemanda);
    }

    [Fact]
    public void Una_orden_superada_se_detecta()
    {
        // Sin precio conocido no se marca nada
        Assert.False(Bazar.Superada(new Orden(123456789, 100, 1, DateTime.Now, true)));
    }

    [Fact]
    public void El_cambio_de_la_semana_se_calcula()
    {
        var serie = new SortedDictionary<string, long>
        {
            [DateTime.Now.AddDays(-9).ToString("yyyy-MM-dd")] = 1000,
            [DateTime.Now.AddDays(-8).ToString("yyyy-MM-dd")] = 1500,
            [DateTime.Now.ToString("yyyy-MM-dd")] = 2000,
        };
        Assert.Equal(500, Historial.Diferencia(serie, 7));
    }
}

public class PruebasDatos
{
    [Fact]
    public void Los_ajustes_se_guardan_y_cargan_aunque_haya_NaN()
    {
        var p = new Progreso { VentanaX = double.NaN, Objetivos = new() { 30703, -2630 } };
        var copia = Progreso.Deserializar(Progreso.Serializar(p))!;
        Assert.True(double.IsNaN(copia.VentanaX));
        Assert.Equal(new[] { 30703, -2630 }, copia.Objetivos);
    }

    [Fact]
    public void Un_archivo_danado_se_recupera_de_su_copia()
    {
        var dir = Directory.CreateTempSubdirectory("alfawars-prueba").FullName;
        var ruta = Path.Combine(dir, "ajustes.json");
        ArchivoSeguro.Escribir(ruta, "{\"a\":1}");
        ArchivoSeguro.Escribir(ruta, "{\"a\":2}");          // la primera versión queda como .bak
        File.WriteAllText(ruta, "{ esto no es json");        // se daña
        var r = ArchivoSeguro.Leer(ruta, t => JsonSerializer.Deserialize<Dictionary<string, int>>(t));
        Assert.Equal(1, r!["a"]);
        Directory.Delete(dir, true);
    }

    [Fact]
    public void Escribir_no_deja_temporales()
    {
        var dir = Directory.CreateTempSubdirectory("alfawars-prueba").FullName;
        var ruta = Path.Combine(dir, "x.json");
        for (int i = 0; i < 5; i++) ArchivoSeguro.Escribir(ruta, $"{{\"v\":{i}}}");
        Assert.False(File.Exists(ruta + ".tmp"));
        Assert.Contains("4", File.ReadAllText(ruta));
        Directory.Delete(dir, true);
    }

    [Fact]
    public void El_requisito_de_un_logro_lleva_su_cifra()
    {
        var l = new Logro(1, "Asesino", "Mata a  sierpes.", Array.Empty<int>(), Array.Empty<Pedido>(), 1000, Niveles: new[] { 10, 100, 1000 }, PuntosNivel: new[] { 1, 5, 5 });
        Assert.Equal("Mata a 1,000 sierpes.", l.Requisito.Replace('.', ',').Replace(",", ".").Replace("1.000", "1,000").TrimEnd('.') + ".");
        Assert.Equal(11, l.Puntos);
    }

    [Fact]
    public void Los_reinicios_estan_en_el_futuro_y_en_orden()
    {
        var (diario, semanal) = Estado.Reinicios();
        Assert.InRange(diario, TimeSpan.Zero, TimeSpan.FromDays(1));
        Assert.InRange(semanal, TimeSpan.Zero, TimeSpan.FromDays(7));
    }
}

public class PruebasPersonajes
{
    [Fact]
    public void Suma_atributos_de_prefijos_e_infusiones_y_unifica_nombres()
    {
        var infusion = JsonDocument.Parse("""{"id":5,"rarity":"Exotic","details":{"infix_upgrade":{"attributes":[{"attribute":"AgonyResistance","modifier":9},{"attribute":"Power","modifier":5}]}}}""").RootElement;
        var objetos = new Dictionary<int, JsonElement> { [5] = infusion };
        var piezas = new List<Pieza>
        {
            new("Helm", 1, Array.Empty<int>(), new[] { 5 }, 161, new() { ["Power"] = 63, ["CritDamage"] = 45 }, "Equipped", new[] { 1 }),
            new("Coat", 2, Array.Empty<int>(), Array.Empty<int>(), 161, new() { ["Power"] = 141 }, "Equipped", new[] { 2 }),   // otra plantilla
        };
        var f = new Ficha("P", "Warrior", "Norn", "Male", 80, 1, 0, DateTime.Now, null, null, new(), 0, 0, piezas, 1, new(), new());
        var a = Fichas.AtributosEquipo(f, objetos);
        Assert.Equal(68, a["Power"]);              // 63 + 5 de la infusión; el peto es de otra plantilla
        Assert.Equal(45, a["Ferocity"]);           // CritDamage → Ferocidad
        Assert.Equal(9, a["AgonyResistance"]);
    }

    [Fact]
    public void Ranuras_y_atributos_en_espanol()
    {
        Assert.Equal("Hombreras", Fichas.NombreRanura("Shoulders"));
        Assert.Equal("Ferocidad", Fichas.NombreAtributo("Ferocity"));
        Assert.Equal("Resistencia a la agonía", Fichas.NombreAtributo("AgonyResistance"));
    }
}
