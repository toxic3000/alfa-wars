using System.IO;
using System.Text.Json;
using AlfaWars.Comercio;
using AlfaWars.Datos;
using AlfaWars.Exploracion;
using AlfaWars.Guias;
using AlfaWars.Interfaz;
using AlfaWars.Juego;
using Xunit;

namespace AlfaWars.Pruebas;

/// <summary>4.1: el resultado de la prueba guiada, atajos con montura, rutas dibujadas y con notas, puntos de ruta, monedas y sitios de eventos.</summary>
public class PruebasVersion410
{
    private static float U(double metros) => (float)(metros / EstadoJugador.MetrosPorUnidad);
    private static Punto P(int i, double metrosX, double metrosY = 0, TipoPunto t = TipoPunto.Destino) => new(t, i, "P" + i, U(metrosX), U(metrosY));

    // ---------------- 1: el resultado de la prueba guiada ----------------

    [Fact]
    public void El_resultado_de_la_prueba_dice_cada_paso_y_si_se_marco_solo()
    {
        var a = new Progreso();
        var pasos = PruebaGuiada.Pasos;
        PruebaGuiada.Responder(a, pasos[0], true, "4.1.0", solo: true);
        PruebaGuiada.Responder(a, pasos[1], false, "4.1.0");
        PruebaGuiada.Responder(a, pasos[2], true, "4.0.0");   // de otra versión: vuelve a estar sin probar
        var t = PruebaGuiada.Informe(a, "4.1.0").Split('\n');
        Assert.Equal($"Prueba de Alfa Wars 4.1.0: 1 bien, 1 mal, {pasos.Length - 2} sin probar", t[0]);
        Assert.Equal(pasos.Length + 1, t.Length);
        Assert.StartsWith(" 1. [bien] (solo) teclado:", t[1]);
        Assert.StartsWith(" 2. [MAL]  menu:", t[2]);
        Assert.StartsWith(" 3. [ ]    ruta:", t[3]);
    }

    [Fact]
    public void La_prueba_tiene_los_pasos_de_la_41_sin_repetir()
    {
        var ids = PruebaGuiada.Pasos.Select(p => p.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Contains("atajo", ids); Assert.Contains("verruta", ids); Assert.Contains("nota", ids);
        Assert.Equal(21, ids.Count);
    }

    // ---------------- 2: atajar con montura ----------------

    [Fact]
    public void A_pie_el_atajo_llega_a_600_m_y_con_montura_rapida_mas_lejos()
    {
        Assert.Equal(600, Explorador.MaxSalto(null, 0));   // sin medir: 400 m/min → 267 m, pero nunca menos de 600
        var t = new Dictionary<string, Medida>();
        for (int i = 0; i < 3; i++) { Llegar.Anotar(t, 1500, 3); Llegar.Anotar(t, 3000, 8); }
        Assert.InRange(Explorador.MaxSalto(t, 3), 999, 1001);   // 1500 m/min · 40 s
        Assert.Equal(2000, Explorador.MaxSalto(t, 8));           // 3000 m/min (lo más que se apunta): 2 km
    }

    [Fact]
    public void Con_montura_el_atajo_salta_paradas_que_a_pie_no()
    {
        var l = Enumerable.Range(0, 8).Select(i => P(i, i * 150)).ToList();   // una cada 150 m
        Assert.Null(Explorador.SaltoHasta(l, _ => true, p => p.Id == 6));                  // 900 m: a pie, no
        Assert.Equal(6, Explorador.SaltoHasta(l, _ => true, p => p.Id == 6, 1000));        // con grifo, sí
    }

    // ---------------- 3 y 4: rutas dibujadas y con notas ----------------

    private static RutaMia Ruta(params ParadaMia[] p) => new() { Nombre = "Mina", Minutos = 7, Paradas = p.ToList() };

    [Fact]
    public void Una_ruta_sin_notas_sale_como_antes()
    {
        var j = JsonDocument.Parse(MisRutas.Exportar(Ruta(new(15, 100, 200), new(15, 300, 400)))).RootElement;
        Assert.Equal(1, j.GetProperty("version").GetInt32());   // la abre una 4.0
        Assert.All(j.GetProperty("paradas").EnumerateArray(), x => Assert.Equal(3, x.GetArrayLength()));
    }

    [Fact]
    public void Las_notas_viajan_en_el_archivo()
    {
        var texto = MisRutas.Exportar(Ruta(new(15, 100, 200), new(15, 300, 400, "Salta desde la roca")));
        var j = JsonDocument.Parse(texto).RootElement;
        Assert.Equal(2, j.GetProperty("version").GetInt32());
        var r = MisRutas.Importar(texto, DateTime.Now, out var error);
        Assert.Equal("", error);
        Assert.Null(r!.Paradas[0].Nota);
        Assert.Equal("Salta desde la roca", r.Paradas[1].Nota);
    }

    [Fact]
    public void Una_nota_de_otro_se_limpia_y_se_corta()
    {
        var larga = new string('a', 120);
        var r = MisRutas.Importar($$"""{"formato":"alfawars-ruta","version":2,"paradas":[[15,1,2,"línea\nnueva\u0007"],[15,3,4,"{{larga}}"],[15,5,6,"   "]]}""", DateTime.Now, out _);
        Assert.Equal("líneanueva", r!.Paradas[0].Nota);
        Assert.Equal(MisRutas.MaxNota, r.Paradas[1].Nota!.Length);
        Assert.Null(r.Paradas[2].Nota);   // en blanco: sin nota
    }

    [Fact]
    public void Una_nota_que_no_es_texto_no_se_acepta()
    {
        Assert.Null(MisRutas.Importar("""{"formato":"alfawars-ruta","paradas":[[15,1,2,7],[15,3,4]]}""", DateTime.Now, out var e1));
        Assert.Equal("Una parada de la ruta no se entiende.", e1);
        Assert.Null(MisRutas.Importar("""{"formato":"alfawars-ruta","paradas":[[15,1,2,"a","b"],[15,3,4]]}""", DateTime.Now, out _));
    }

    [Fact]
    public void Anotar_pone_y_quita_la_nota()
    {
        var r = Ruta(new(15, 100, 200), new(15, 300, 400));
        MisRutas.Anotar(r, 1, "  Usa el grifo aquí  ");
        Assert.Equal("Usa el grifo aquí", r.Paradas[1].Nota);
        MisRutas.Anotar(r, 1, "");
        Assert.Null(r.Paradas[1].Nota);
        MisRutas.Anotar(r, 5, "fuera");   // no existe: nada
        Assert.All(r.Paradas, p => Assert.Null(p.Nota));
    }

    [Fact]
    public void El_dibujo_separa_los_mapas_y_cabe_en_su_sitio()
    {
        var r = Ruta(new(15, 0, 0), new(15, 1000, 0), new(15, 1000, 500), new(17, 5, 5), new(17, 50, 90));
        var tramos = VentanaRutaVer.Tramos(r);
        Assert.Equal(2, tramos.Count);
        Assert.Equal(new[] { 1, 2, 3 }, tramos[0].paradas.Select(x => x.n));
        Assert.Equal(new[] { 4, 5 }, tramos[1].paradas.Select(x => x.n));
        var pts = VentanaRutaVer.Encajar(tramos[0].paradas.Select(x => x.p).ToList(), 540, 240);
        Assert.All(pts, p => { Assert.InRange(p.X, 0, 540); Assert.InRange(p.Y, 0, 240); });
        // misma escala en los dos ejes: 1000 de ancho y 500 de alto siguen siendo el doble
        Assert.Equal(2, (pts[1].X - pts[0].X) / (pts[2].Y - pts[1].Y), 3);
        // una sola parada (o todas en el mismo sitio) no rompe nada
        Assert.Single(VentanaRutaVer.Encajar(new[] { new ParadaMia(15, 7, 7) }, 540, 240));
    }

    // ---------------- 5: puntos de ruta ----------------

    private static double Coste(IReadOnlyList<Punto> r, (float x, float y) desde, IReadOnlyList<(float x, float y)> viajes)
    {
        double viaje = Mapas.MetrosPorViaje / EstadoJugador.MetrosPorUnidad;
        double C(float ax, float ay, Punto b) => Math.Min(Math.Sqrt((ax - b.X) * (ax - b.X) + (ay - b.Y) * (ay - b.Y)),
            viaje + viajes.Min(w => Math.Sqrt((w.x - b.X) * (w.x - b.X) + (w.y - b.Y) * (w.y - b.Y))));
        double s = C(desde.x, desde.y, r[0]);
        for (int k = 1; k < r.Count; k++) s += C(r[k - 1].X, r[k - 1].Y, r[k]);
        return s;
    }

    [Fact]
    public void Con_puntos_de_ruta_el_orden_nunca_sale_peor()
    {
        var azar = new Random(41);
        for (int vez = 0; vez < 20; vez++)
        {
            var puntos = Enumerable.Range(0, 40).Select(i => P(i, azar.Next(0, 4000), azar.Next(0, 3000))).ToList();
            var viajes = Enumerable.Range(0, 4).Select(_ => (U(azar.Next(0, 4000)), U(azar.Next(0, 3000)))).ToList();
            var desde = (U(2000), U(1500));
            var antes = Mapas.Ordenar(puntos, desde);
            var ahora = Mapas.Ordenar(puntos, desde, viajes);
            Assert.Equal(puntos.OrderBy(p => p.Id), ahora.OrderBy(p => p.Id));   // todos, una vez
            Assert.True(Coste(ahora, desde, viajes) <= Coste(antes, desde, viajes) + 0.01);
        }
    }

    [Fact]
    public void Viajar_evita_cruzar_el_mapa_dos_veces()
    {
        // Dos cerca de ti, uno lejos al este y dos lejos al oeste, junto a un punto de ruta que ya tienes: tras el este,
        // a los del oeste se viaja (no se cruza el mapa andando), y se empieza por el que está junto al punto de ruta.
        var desde = (U(0), U(0));
        var puntos = new List<Punto> { P(1, 100), P(2, 200), P(3, 3000), P(4, -2900), P(5, -3000) };
        var viajes = new List<(float, float)> { (U(-3000), U(0)) };
        var r = Mapas.Ordenar(puntos, desde, viajes);
        Assert.True(Coste(r, desde, viajes) <= Coste(Mapas.Ordenar(puntos, desde), desde, viajes));
        Assert.Equal(new[] { 1, 2, 3, 5, 4 }, r.Select(p => p.Id));
        Assert.True(Coste(r, desde, viajes) < Coste(Mapas.Ordenar(puntos, desde), desde, viajes));
    }

    [Fact]
    public void Sin_puntos_de_ruta_el_orden_es_el_de_siempre()
    {
        var puntos = Enumerable.Range(0, 15).Select(i => P(i, (i * 397) % 1000, (i * 211) % 700)).ToList();
        Assert.Equal(Mapas.Ordenar(puntos, (0, 0)), Mapas.Ordenar(puntos, (0, 0), new List<(float, float)>()));
    }

    [Fact]
    public void Un_mapa_grande_se_ordena_rapido()
    {
        var azar = new Random(7);
        var puntos = Enumerable.Range(0, 250).Select(i => P(i, azar.Next(0, 8000), azar.Next(0, 6000))).ToList();
        var viajes = Enumerable.Range(0, 12).Select(_ => (U(azar.Next(0, 8000)), U(azar.Next(0, 6000)))).ToList();
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal(250, Mapas.Ordenar(puntos, (U(4000), U(3000)), viajes).Count);
        Assert.True(reloj.ElapsedMilliseconds < 3000, $"{reloj.ElapsedMilliseconds} ms");
    }

    // ---------------- 6: monedas de la sesión ----------------

    [Fact]
    public void Las_monedas_ganadas_valen_aparte_y_las_gastadas_no_restan()
    {
        var valor = new Dictionary<int, double> { [2] = 1.4, [28] = 25, [32] = 0 };
        var (cobre, con, sin) = Sesiones.ValorDeMonedas(new List<(int, long)> { (1, 5000), (4, 10), (2, 1000), (28, 30), (32, 50), (45, 3), (61, -20) }, valor);
        Assert.Equal(1400 + 750, cobre);   // sin oro (1) ni gemas (4); lo gastado (-20) no cuenta
        Assert.Equal(2, con);
        Assert.Equal(2, sin);               // 32 vale 0 y 45 no tiene valor
    }

    // ---------------- 7: eventos con su sitio ----------------

    [Fact]
    public void Los_sitios_de_eventos_son_de_eventos_que_existen()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "contenido");
        var sitios = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "eventos-sitios.json"))).RootElement.EnumerateObject().Where(x => !x.Name.StartsWith('_')).ToList();
        var eventos = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "eventos.json"))).RootElement.GetProperty("events");
        Assert.Equal(30, sitios.Count);
        foreach (var s in sitios)
        {
            var (grupo, nombre) = (s.Name.Split('|')[0], s.Name.Split('|')[1]);
            Assert.Contains(eventos.GetProperty(grupo).GetProperty("segments").EnumerateObject(), x => x.Value.TryGetProperty("name", out var n) && n.GetString() == nombre);
            Assert.Equal(4, s.Value.GetArrayLength());
        }
        Assert.Contains(sitios, s => s.Name == "lws4-tp|Thunderhead Keep");
    }
}
