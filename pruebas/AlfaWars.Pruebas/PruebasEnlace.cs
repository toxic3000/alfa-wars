using System.IO.MemoryMappedFiles;
using System.Text;
using AlfaWars.Guias;
using AlfaWars.Interfaz;
using AlfaWars.Juego;

namespace AlfaWars.Pruebas;

/// <summary>
/// El lector del juego probado con un MumbleLink simulado: se escribe el bloque tal como lo hace Guild Wars 2
/// (disposición estándar de Mumble + contexto de GW2) y se comprueba que se lee bien.
/// </summary>
public class PruebasEnlace
{
    /// <summary>Simula el bloque que publica el juego.</summary>
    internal sealed class JuegoSimulado : IDisposable
    {
        public readonly string Nombre = "AlfaWarsPrueba-" + Guid.NewGuid().ToString("N");
        private readonly MemoryMappedFile _mmf;
        private readonly MemoryMappedViewAccessor _v;
        public JuegoSimulado() { _mmf = MemoryMappedFile.CreateNew(Nombre, EnlaceMumble.Tamano); _v = _mmf.CreateViewAccessor(); }

        public void Escribir(uint tick, string identidad, uint mapa = 15, uint tipo = 5, uint ui = 0x08, byte montura = 0, uint pid = 0,
                             float x = 10, float y = 20, float z = 30, float contX = 1000, float contY = 2000)
        {
            _v.Write(0, 2u); _v.Write(4, tick);
            _v.Write(8, x); _v.Write(12, y); _v.Write(16, z);
            _v.Write(568, 0f); _v.Write(576, 1f);
            var id = new byte[512];
            Encoding.Unicode.GetBytes(identidad).CopyTo(id, 0);
            _v.WriteArray(592, id, 0, id.Length);
            const int c = 1108;
            _v.Write(c + 28, mapa); _v.Write(c + 32, tipo); _v.Write(c + 48, ui);
            _v.Write(c + 60, contX); _v.Write(c + 64, contY);
            _v.Write(c + 80, pid); _v.Write(c + 84, montura);
        }

        public void Dispose() { _v.Dispose(); _mmf.Dispose(); }
    }

    private const string Ident = "{\"name\":\"Toxica Alfa\",\"profession\":4,\"spec\":55,\"race\":3,\"map_id\":15,\"world_id\":0,\"team_color_id\":0,\"commander\":true,\"fov\":0.873,\"uisz\":2}";

    [Fact]
    public void Lee_posicion_mapa_y_personaje()
    {
        using var juego = new JuegoSimulado();
        juego.Escribir(1, Ident, mapa: 15, x: 1.5f, y: 2.5f, z: -3.5f, contX: 4000, contY: 5000);
        using var enlace = new EnlaceMumble(juego.Nombre);
        var j = enlace.Leer()!;
        Assert.Equal(15u, j.MapaId);
        Assert.Equal((1.5f, 2.5f, -3.5f), (j.X, j.Y, j.Z));
        Assert.Equal((4000f, 5000f), (j.ContX, j.ContY));
        Assert.Equal("Toxica Alfa", j.Personaje);
        Assert.Equal(4, j.Profesion);
        Assert.Equal(55, j.Especializacion);
        Assert.True(j.Comandante);
        Assert.Equal(2, j.TamanoUi);
        Assert.Equal(1.1, j.EscalaUi);
    }

    [Theory]
    [InlineData(0x01u, true, false, false, false, false)]
    [InlineData(0x08u, false, true, false, false, false)]
    [InlineData(0x10u, false, false, true, false, false)]
    [InlineData(0x20u, false, false, false, true, false)]
    [InlineData(0x40u, false, false, false, false, true)]
    public void Lee_cada_bit_del_estado_de_la_interfaz(uint ui, bool mapa, bool foco, bool comp, bool chat, bool combate)
    {
        using var juego = new JuegoSimulado();
        juego.Escribir(1, Ident, ui: ui);
        using var enlace = new EnlaceMumble(juego.Nombre);
        var j = enlace.Leer()!;
        Assert.Equal((mapa, foco, comp, chat, combate), (j.MapaAbierto, j.JuegoConFoco, j.Competitivo, j.EscribiendoChat, j.EnCombate));
    }

    [Fact]
    public void Lee_montura_tipo_de_mapa_y_proceso()
    {
        using var juego = new JuegoSimulado();
        juego.Escribir(1, Ident, tipo: 9, montura: 8, pid: 4242);
        using var enlace = new EnlaceMumble(juego.Nombre);
        var j = enlace.Leer()!;
        Assert.Equal((9u, (byte)8, 4242u), (j.MapaTipo, j.Montura, j.ProcesoId));
        Assert.Contains("escamacielo", Panel.Montura(j.Montura));
        Assert.True(Panel.EsCompetitivo(j));
    }

    [Fact]
    public void Sin_juego_no_hay_jugador()
    {
        using var juego = new JuegoSimulado();   // bloque a ceros: tick 0
        using var enlace = new EnlaceMumble(juego.Nombre);
        Assert.Null(enlace.Leer());
        Assert.False(enlace.Cargando);
    }

    [Fact]
    public void Si_el_tick_se_para_el_juego_esta_cerrado_o_cargando()
    {
        var ahora = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        using var juego = new JuegoSimulado();
        juego.Escribir(7, Ident, pid: (uint)Environment.ProcessId);   // un proceso vivo: el de las pruebas, que aquí hace de juego
        using var enlace = new EnlaceMumble(juego.Nombre, () => ahora, esJuego: _ => true);
        Assert.NotNull(enlace.Leer());
        ahora = ahora.AddSeconds(1);
        Assert.NotNull(enlace.Leer());            // 1 s sin cambios: todavía vale
        ahora = ahora.AddSeconds(3);
        Assert.Null(enlace.Leer());               // más de 2 s parado
        Assert.True(enlace.Cargando);             // el proceso sigue vivo: pantalla de carga
        Assert.Equal("Toxica Alfa", enlace.Ultimo!.Personaje);
        juego.Escribir(8, Ident, pid: (uint)Environment.ProcessId);
        Assert.NotNull(enlace.Leer());            // vuelve en cuanto el tick avanza
        Assert.False(enlace.Cargando);
    }

    [Fact]
    public void Si_ese_numero_ya_es_de_otro_programa_no_es_carga_sino_juego_cerrado()
    {
        // 0.9.10: el juego se cerró, otra herramienta mantiene el enlace y Windows dio su número a otro programa (aquí, las pruebas)
        var ahora = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        using var juego = new JuegoSimulado();
        juego.Escribir(7, Ident, pid: (uint)Environment.ProcessId);
        using var enlace = new EnlaceMumble(juego.Nombre, () => ahora);   // por defecto solo cuenta GW2
        enlace.Leer();
        ahora = ahora.AddSeconds(5);
        Assert.Null(enlace.Leer());
        Assert.False(enlace.Cargando);            // antes: «cargando» (y el panel oculto) para siempre
        Assert.Null(enlace.Ultimo);
    }

    [Fact]
    public void Con_el_proceso_muerto_no_es_carga_sino_juego_cerrado()
    {
        var ahora = DateTime.UtcNow;
        using var juego = new JuegoSimulado();
        juego.Escribir(7, Ident, pid: 999_999_9);
        using var enlace = new EnlaceMumble(juego.Nombre, () => ahora);
        enlace.Leer();
        ahora = ahora.AddSeconds(5);
        Assert.Null(enlace.Leer());
        Assert.False(enlace.Cargando);
    }

    [Fact]
    public void Al_cambiar_de_personaje_se_lee_la_nueva_identidad()
    {
        using var juego = new JuegoSimulado();
        juego.Escribir(1, Ident);
        using var enlace = new EnlaceMumble(juego.Nombre);
        Assert.Equal("Toxica Alfa", enlace.Leer()!.Personaje);
        juego.Escribir(2, "{\"name\":\"Otra\",\"profession\":1,\"uisz\":0}");
        var j = enlace.Leer()!;
        Assert.Equal(("Otra", 1, 0), (j.Personaje, j.Profesion, j.TamanoUi));
        Assert.Equal(0.9, j.EscalaUi);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{roto")]
    [InlineData("{\"name\":5}")]
    public void Una_identidad_rota_no_tumba_el_lector(string json)
    {
        var id = EnlaceMumble.LeerIdentidad(json);
        Assert.Equal(1, id.TamanoUi);
        Assert.False(id.Comandante);
    }

    [Fact]
    public void Un_tamano_de_interfaz_raro_se_limita()
    {
        var b = new byte[1108 + 256];
        var j = EnlaceMumble.Interpretar(b, new EnlaceMumble.Identidad("x", 1, 0, 9, false));
        Assert.Equal(3, j.TamanoUi);
    }

    [Fact]
    public void En_la_pantalla_de_carga_se_oculta_si_se_pide()
    {
        var a = new Progreso();
        Assert.True(Panel.DebeOcultarse(a, false, null, true, cargando: true));
        a.OcultarCargando = false;
        Assert.False(Panel.DebeOcultarse(a, false, null, true, cargando: true));
    }

    [Theory]
    [InlineData(5u, false, false)]
    [InlineData(5u, true, true)]
    [InlineData(2u, false, true)]
    [InlineData(10u, false, true)]
    [InlineData(4u, false, false)]
    public void Modo_competitivo(uint tipo, bool bit, bool esperado) =>
        Assert.Equal(esperado, Panel.EsCompetitivo(new EstadoJugador(1, 1, 0, 0, 0, 0, 0, "", 1, false, false, MapaTipo: tipo, Competitivo: bit)));

    [Fact]
    public void El_panel_nunca_pone_World_bosses_como_mapa()
    {
        var g = AlfaWars.Eventos.Calendario.Leer(System.IO.File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "contenido", "eventos.json")));
        var o = AlfaWars.Eventos.Calendario.Proximos(new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc), 1, g.Where(x => x.Id == "core-wb"))[0];
        Assert.DoesNotContain("World bosses", Panel.DondeEs(o));
    }

    [Fact]
    public void Los_atajos_no_se_repiten()
    {
        Assert.Equal(Panel.Atajos.Length, Panel.Atajos.Select(a => a.id).Distinct().Count());
        Assert.Equal(Panel.Atajos.Length, Panel.Atajos.Select(a => a.vk).Distinct().Count());
    }

    [Fact]
    public void Las_flechas_nunca_escriben_un_caracter()
    {
        // Con cualquier distribución, Ctrl+Alt+flecha no escribe nada (sirve de control de la comprobación)
        Assert.False(Panel.EscribeCaracter(0x27, IntPtr.Zero));
        Assert.False(Panel.EscribeCaracter(0x25, IntPtr.Zero));
    }
}
