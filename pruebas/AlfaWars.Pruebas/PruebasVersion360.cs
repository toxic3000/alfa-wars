using System.IO;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Exploracion;
using AlfaWars.Objetivos;
using Xunit;

namespace AlfaWars.Pruebas;

/// <summary>3.6: mapas que ya tienes al 100 %, farmear los materiales de tu meta, ir al vendedor y filtros que se notan.</summary>
public class PruebasVersion360
{
    [Fact]
    public void Un_mapa_esta_completo_si_tienes_todas_sus_zonas()
    {
        Exploradores.Cargar("""{"mapas":[{"logro":1,"mapa":50,"bits":[0,1,2]},{"logro":2,"mapa":51,"bits":[0,1]}]}""");
        var cuenta = new DatosCuenta { LogrosHechos = new() { 2 }, PasosHechos = new() { [1] = new() { 0, 1, 2, 5 } } };
        Assert.True(Exploradores.Completo(50, cuenta));
        Assert.True(Exploradores.Completo(51, cuenta));   // el logro entero hecho
        var a_medias = new DatosCuenta { PasosHechos = new() { [1] = new() { 0, 2 } } };
        Assert.False(Exploradores.Completo(50, a_medias));
        Assert.Null(Exploradores.Completo(99, cuenta));   // sin datos del mapa: no se sabe
        Assert.Null(Exploradores.Completo(50, null));
    }

    /// <summary>3.8: los logros son de toda la cuenta: un personaje nuevo no tiene el mapa hecho.</summary>
    [Fact]
    public void Los_logros_de_la_cuenta_solo_sugieren_que_el_mapa_esta_completo()
    {
        Exploradores.Cargar("""{"mapas":[{"logro":1,"mapa":50,"bits":[0,1]}]}""");
        var cuenta = new DatosCuenta { LogrosHechos = new() { 1 } };
        Assert.False(Explorador.Completo(50, "Nuevo 380"));
        Assert.True(Explorador.Sugerido(50, "Nuevo 380", cuenta));
        Estado.Ajustes.MapasIncompletos["Nuevo 380"] = new() { 50 };   // «Aún me falta algo»
        Assert.False(Explorador.Sugerido(50, "Nuevo 380", cuenta));
    }

    [Fact]
    public void Las_zonas_de_exploracion_cubren_el_Arco_del_Leon()
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "contenido", "exploradores.json");
        Assert.True(File.Exists(ruta));
        Exploradores.Cargar(File.ReadAllText(ruta));
        Assert.True(Exploradores.Conocido(50));
        Assert.True(Exploradores.Conocido(15));   // Valle de la Reina
    }

    private const string Farm = """
        {"rutas":{"orr":{"nombre":"Ribera Maldita","mapa":62,"chat":"[&BBkDAAA=]","x":1,"y":2,"minutos":20,"que":"Pica oricalco"},
                  "gorja":{"nombre":"Gorjaescarcha","mapa":30,"chat":"[&BHkCAAA=]","x":3,"y":4,"minutos":20,"que":"Pica"}},
         "materiales":{"19701":[["orr",25],["gorja",20]],"1":[["nada",5]]}}
        """;

    [Fact]
    public void Farmeo_dice_donde_y_cuantas_vueltas()
    {
        Farmeo.Cargar(Farm);
        var o = Farmeo.Opciones(19701);
        Assert.Equal(2, o.Count);
        Assert.Equal("orr", o[0].Ruta.Clave);
        Assert.Equal(62, o[0].Ruta.Mapa);
        Assert.Empty(Farmeo.Opciones(1));   // una ruta que no existe no cuenta
        Assert.Empty(Farmeo.Opciones(2));
        Assert.Equal(17, Farmeo.Vueltas(424, 25));
        Assert.Equal(1, Farmeo.Vueltas(5, 25));
        Assert.Equal(0, Farmeo.Vueltas(0, 25));
    }

    [Fact]
    public void Farmeo_corrige_la_cuenta_con_lo_que_sacas_de_verdad()
    {
        // Antes de la primera vuelta: lo típico (25 por vuelta)
        var a = Farmeo.Calcular(inicio: 10, tienes: 10, faltaban: 100, vueltas: 0, estimado: 25);
        Assert.Equal((0, 100, 25, false, 4), (a.Ganado, a.Faltan, a.PorVuelta, a.Medido, a.VueltasMas));
        // Dos vueltas y +80: te da 40 por vuelta → faltan 20, una vuelta más
        var b = Farmeo.Calcular(10, 90, 100, 2, 25);
        Assert.Equal((80, 20, 40, true, 1), (b.Ganado, b.Faltan, b.PorVuelta, b.Medido, b.VueltasMas));
        // Si gastaste parte (tienes menos que al empezar) no cuenta en negativo
        var c = Farmeo.Calcular(50, 30, 100, 1, 25);
        Assert.Equal(0, c.Ganado);
        Assert.Equal(100, c.Faltan);
        // Ya está
        Assert.Equal(0, Farmeo.Calcular(0, 120, 100, 3, 25).VueltasMas);
    }

    [Fact]
    public void Vendedores_con_su_zona()
    {
        SitiosVendedores.Cargar("""{"sitios":{"Miyani":[50,49005,31022,"Foro de los Comerciantes"]}}""");
        var s = SitiosVendedores.Donde("miyani");
        Assert.NotNull(s);
        Assert.Equal(50, s!.Mapa);
        Assert.Equal("Foro de los Comerciantes", s.Zona);
        Assert.Null(SitiosVendedores.Donde("Nadie"));
    }

    [Fact]
    public void Los_datos_incluidos_de_farmeo_y_vendedores_se_leen()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "contenido");
        Farmeo.Cargar(File.ReadAllText(Path.Combine(dir, "farmeo.json")));
        Assert.NotEmpty(Farmeo.Opciones(19701));   // mineral de oricalco
        Assert.NotEmpty(Farmeo.Opciones(19721));   // ectoplasma
        SitiosVendedores.Cargar(File.ReadAllText(Path.Combine(dir, "vendedores-sitios.json")));
        Assert.Equal(50, SitiosVendedores.Donde("Miyani")?.Mapa);   // la Forja Mística, en el Arco del León
    }

    [Fact]
    public void El_lobo_de_la_35_vuelve_a_su_sitio_una_vez()
    {
        var a = new AlfaWars.Guias.Progreso { LoboX = 400, LoboY = 2 };
        a.MoverLobo36(); Assert.Equal(-1, a.LoboX);
        a.LoboX = 420; a.LoboY = 2; a.MoverLobo36(); Assert.Equal(420, a.LoboX);   // si luego lo pones ahí tú, se queda
        var b = new AlfaWars.Guias.Progreso { LoboX = 900, LoboY = 600 }; b.MoverLobo36(); Assert.Equal(900, b.LoboX);   // abajo en la pantalla: lo pusiste tú
    }

    [Fact]
    public void Comun_es_la_rareza_basica()
    {
        Assert.Equal("Basic", FiltrosBusqueda.Separar("r:común").Rareza);
        Assert.Equal("Basic", FiltrosBusqueda.Separar("r:comun espada").Rareza);
        Assert.Equal("Basic", FiltrosBusqueda.Separar("r:básico").Rareza);
    }
}
