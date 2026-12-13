using System.IO;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Exploracion;
using AlfaWars.Guias;
using AlfaWars.Juego;
using AlfaWars.Objetivos;
using Xunit;

namespace AlfaWars.Pruebas;

/// <summary>4.0: farmeo en el juego, atajos en tus rutas, el oro de tu semana, velocidad por montura, misiones por paradas y rutas para el gremio.</summary>
public class PruebasVersion400
{
    private static readonly DateTime T = new(2026, 12, 14, 20, 0, 0, DateTimeKind.Utc);
    private static float U(double metros) => (float)(metros / EstadoJugador.MetrosPorUnidad);
    private static Punto P(int i, double metrosX) => new(TipoPunto.Destino, i, "P" + i, U(metrosX), 0);

    // ---------------- 3: atajos ----------------

    [Fact]
    public void Si_atajas_a_una_parada_de_mas_adelante_las_de_antes_se_pasan()
    {
        var l = Enumerable.Range(0, 6).Select(i => P(i, i * 100)).ToList();   // una cada 100 m
        Assert.Equal(3, Explorador.SaltoHasta(l, _ => true, p => p.Id == 3));
        Assert.Null(Explorador.SaltoHasta(l, _ => true, _ => false));             // no estás en ninguna
        Assert.Null(Explorador.SaltoHasta(l, _ => true, p => p.Id == 0));         // la que toca no es un salto
    }

    [Fact]
    public void Una_vuelta_que_acaba_donde_empieza_no_se_da_por_hecha_al_salir()
    {
        // 10 paradas en círculo de 150 m: la última está junto a la primera, pero a más de 600 m de camino
        var l = Enumerable.Range(0, 10).Select(i => new Punto(TipoPunto.Destino, i, "P" + i,
            U(150 * Math.Cos(i * 2 * Math.PI / 10.5)), U(150 * Math.Sin(i * 2 * Math.PI / 10.5)))).ToList();
        Assert.Null(Explorador.SaltoHasta(l, _ => true, p => p.Id == 9));
        // y a 9 paradas o más, tampoco
        var larga = Enumerable.Range(0, 12).Select(i => P(i, i * 10)).ToList();
        Assert.Null(Explorador.SaltoHasta(larga, _ => true, p => p.Id == 10));
    }

    [Fact]
    public void El_salto_no_cruza_a_otro_mapa()
    {
        var l = Enumerable.Range(0, 4).Select(i => P(i, i * 100)).ToList();
        Assert.Null(Explorador.SaltoHasta(l, p => p.Id < 2, p => p.Id == 3));
    }

    // ---------------- 4: tu semana ----------------

    private static DatosCuenta C(long oro, DateTime utc) => new() { Cuenta = "Uno.1234", Cartera = { (1, (int)oro) }, Fecha = utc.ToLocalTime() };
    private static readonly Dictionary<string, double> Nada = new();

    [Fact]
    public void Si_vuelves_a_jugar_antes_de_leer_el_oro_la_partida_no_lo_pierde()
    {
        var a = new Progreso();
        for (int m = 0; m <= 30; m++) Partidas.Jugando(a, T.AddMinutes(m));
        Partidas.Cuenta(a, C(10_000, T), Nada);
        Assert.True(Partidas.SinJuego(a, T.AddMinutes(36)));
        // vuelves a los 8 minutos, antes de que se lea la cuenta
        Partidas.Jugando(a, T.AddMinutes(38));
        Assert.Single(a.Partidas);
        Assert.Null(a.Partidas[0].Oro1);
        Partidas.Cuenta(a, C(25_000, T.AddMinutes(38)), Nada);   // primera lectura de la nueva
        Assert.Equal(25_000, a.Partidas[0].Oro1);
        Assert.True(a.Partidas[0].Completa);
        Assert.Equal(25_000, a.UltimaPartida!.Oro0);
        Assert.Contains(Partidas.Semana(a, T.AddMinutes(40)), l => l.Contains("1 partida") || l.Contains("1 de 1") || l.Contains("+1 "));
    }

    [Fact]
    public void Con_otra_cuenta_la_partida_archivada_no_se_inventa_el_oro()
    {
        var a = new Progreso();
        for (int m = 0; m <= 30; m++) Partidas.Jugando(a, T.AddMinutes(m));
        Partidas.Cuenta(a, C(10_000, T), Nada);
        Partidas.SinJuego(a, T.AddMinutes(36));
        Partidas.Jugando(a, T.AddMinutes(38));
        Partidas.Cuenta(a, new DatosCuenta { Cuenta = "Otra.5678", Cartera = { (1, 99_000) }, Fecha = T.AddMinutes(38).ToLocalTime() }, Nada);
        Assert.Null(a.Partidas[0].Oro1);
        Assert.True(a.Partidas[0].Completa);
    }

    // ---------------- 5: velocidad por montura ----------------

    [Fact]
    public void Cada_montura_tiene_su_velocidad()
    {
        var t = new Dictionary<string, Medida>();
        for (int i = 0; i < 3; i++) { Llegar.Anotar(t, 250, 0); Llegar.Anotar(t, 900, 3); }
        Assert.InRange(Llegar.Velocidad(t, 3).metrosMinuto, 899, 901);
        Assert.InRange(Llegar.Velocidad(t, 0).metrosMinuto, 500, 650);   // a pie, sin montura: la media de todo
        Assert.InRange(Llegar.Velocidad(t, 5).metrosMinuto, 500, 650);   // una montura sin medir: también
        Llegar.Anotar(t, 900, 5);
        Assert.InRange(Llegar.Velocidad(t, 5).metrosMinuto, 500, 650);   // una sola vez no basta
    }

    [Fact]
    public void Al_cambiar_de_montura_el_velocimetro_empieza_otra_vez()
    {
        var v = new Velocimetro();
        double? medida = null;
        float paso = U(5);
        for (int i = 0; i <= 41; i++) medida ??= v.Mira(15, i * paso, 0, false, T.AddMilliseconds(500 * i), (byte)(i < 20 ? 0 : 3));
        Assert.Null(medida);
    }

    // ---------------- 6: misiones ----------------

    [Fact]
    public void La_mision_va_por_todos_sus_sitios_del_mas_cercano_al_siguiente()
    {
        var ini = new Parada(15, 0, 0, "Inicio", false);
        var lejos = new Parada(15, U(1000), 0, "Lejos", false);
        var cerca = new Parada(15, U(100), 0, "Cerca", false);
        var otroMapa = new Parada(28, 5, 5, "Otro", false);
        var soloMapa = new Parada(15, 0, 0, "Mapa", true);
        var r = Explorador.OrdenParadas(new[] { otroMapa, lejos, ini, soloMapa, cerca }, ini);
        Assert.Equal(new[] { "Inicio", "Cerca", "Lejos", "Otro" }, r.Select(x => x.Nombre));
    }

    // ---------------- 9: farmeo ----------------

    [Fact]
    public void Hay_mas_sitios_de_farmeo_y_todos_existen()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "contenido");
        Farmeo.Cargar(File.ReadAllText(Path.Combine(dir, "farmeo.json")));
        Assert.NotEmpty(Farmeo.Opciones(19748));   // resto de seda
        Assert.NotEmpty(Farmeo.Opciones(19729));   // trozo de cuero grueso
        Assert.Equal(2, Farmeo.Opciones(19745).Count);
        Assert.True(Farmeo.Opciones(19721).Count >= 3);   // ectoplasma
    }

    // ---------------- 13: rutas para el gremio ----------------

    private static RutaMia Ruta() => new() { Nombre = "Mina de mithril", Minutos = 12, Fecha = T, Paradas = { new(39, 100.25f, 200), new(39, 300, 400.5f), new(39, 500, 600) } };

    [Fact]
    public void Una_ruta_se_pasa_y_se_abre_igual_y_sin_nada_tuyo()
    {
        var texto = MisRutas.Exportar(Ruta());
        Assert.DoesNotContain("Fecha", texto, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("2026", texto);
        var r = MisRutas.Importar(texto, T, out var error)!;
        Assert.Equal("", error);
        Assert.Equal("Mina de mithril", r.Nombre);
        Assert.Equal(12, r.Minutos);
        Assert.Equal(3, r.Paradas.Count);
        Assert.Equal(400.5f, r.Paradas[1].Y, 1);
        Assert.Equal("Mina de mithril.alfaruta", MisRutas.Archivo(r));
    }

    [Theory]
    [InlineData("hola")]
    [InlineData("{}")]
    [InlineData("{\"formato\":\"otra-cosa\",\"paradas\":[[1,1,1],[1,2,2]]}")]
    [InlineData("{\"formato\":\"alfawars-ruta\",\"paradas\":[[1,1,1]]}")]
    [InlineData("{\"formato\":\"alfawars-ruta\",\"paradas\":[[1,1,1],[1,\"x\",2]]}")]
    [InlineData("{\"formato\":\"alfawars-ruta\",\"paradas\":[[1,1,1],[1,-5,2]]}")]
    [InlineData("[1,2,3]")]
    [InlineData("{\"formato\":\"alfawars-ruta\",\"minutos\":\"mucho\",\"paradas\":[[1,1,1],[1,2,\"3\"]]}")]
    public void Un_archivo_raro_no_se_abre(string texto)
    {
        Assert.Null(MisRutas.Importar(texto, T, out var error));
        Assert.NotEqual("", error);
    }

    [Fact]
    public void El_nombre_de_una_ruta_de_otro_se_limpia()
    {
        var r = MisRutas.Importar("{\"formato\":\"alfawars-ruta\",\"nombre\":\"Hola\\n\\u0007" + new string('a', 100) + "\",\"paradas\":[[1,1,1],[1,2,2]]}", T, out _)!;
        Assert.DoesNotContain('\n', r.Nombre);
        Assert.True(r.Nombre.Length <= 60);
        Assert.Equal("a.alfaruta", MisRutas.Archivo(new RutaMia { Nombre = "a/:*?" }).Replace(" ", ""));
    }

    // ---------------- 1: prueba guiada ----------------

    [Fact]
    public void La_prueba_guiada_tiene_lo_de_la_39_y_la_40()
    {
        var ids = PruebaGuiada.Pasos.Select(p => p.Id).ToList();
        foreach (var id in new[] { "plan", "escala", "mirutas", "vuelta", "mision" }) Assert.Contains(id, ids);
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }
}
