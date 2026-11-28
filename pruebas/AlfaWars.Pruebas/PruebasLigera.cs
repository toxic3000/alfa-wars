using System.IO;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Guias;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.3.3: menos memoria, menos peticiones y pruebas que no tocan tus datos.</summary>
public class PruebasLigera
{
    [Fact]
    public void Las_pruebas_nunca_usan_tu_carpeta_de_datos()
    {
        var real = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlfaWars");
        Assert.NotEqual(Path.GetFullPath(real), Path.GetFullPath(Rutas.Datos));
        Assert.StartsWith(Path.GetFullPath(Path.GetTempPath()), Path.GetFullPath(Rutas.Datos));
    }

    [Fact]
    public void El_registro_de_las_pruebas_va_a_la_carpeta_temporal() =>
        Assert.StartsWith(Path.GetFullPath(Path.GetTempPath()), Path.GetFullPath(Registro.Ruta));

    [Fact]
    public void Los_textos_repetidos_del_catalogo_se_comparten()
    {
        var icono = new string("https://render.guildwars2.com/file/AAA/1.png".ToCharArray());
        var otro = new string(icono.ToCharArray());          // mismo texto, otra copia
        var c = new Catalogo { Objetos = { new Objeto(1, "Espada", "Weapon", "Rare", 80, icono, false), new Objeto(2, "Escudo", "Weapon", "Rare", 80, otro, false) } };
        c.Indexar();
        Assert.Same(c.PorId[1].Icono, c.PorId[2].Icono);
        Assert.Same(c.PorId[1].Tipo, c.PorId[2].Tipo);
    }

    [Fact]
    public void Buscar_por_nombre_no_distingue_mayusculas()
    {
        var c = new Catalogo { Objetos = { new Objeto(7, "Ectoplasma Global", "CraftingMaterial", "Rare", 0, "", false) } };
        c.Indexar();
        Assert.Equal(7, c.PorNombre["ectoplasma global"].Id);
        Assert.Equal(7, c.PorNombre["ECTOPLASMA GLOBAL"].Id);
    }

    [Fact]
    public void Los_personajes_se_reutilizan_cinco_minutos()
    {
        ClienteGw2.OlvidarGuardadas();
        var t = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        var json = JsonSerializer.SerializeToUtf8Bytes(new[] { new { name = "Toxica" } });
        Assert.False(ClienteGw2.SirveLaGuardada("characters?ids=all", "clave-prueba", t, out _));
        ClienteGw2.GuardarRespuesta("characters?ids=all", "clave-prueba", json, t);
        Assert.True(ClienteGw2.SirveLaGuardada("characters?ids=all", "clave-prueba", t.AddMinutes(4), out var g));
        Assert.Equal(json, g);
        Assert.False(ClienteGw2.SirveLaGuardada("characters?ids=all", "clave-prueba", t.AddMinutes(6), out _));
        Assert.False(ClienteGw2.SirveLaGuardada("characters?ids=all", "otra-clave", t.AddMinutes(1), out _));
    }

    [Fact]
    public void Lo_demas_se_pide_siempre()
    {
        ClienteGw2.GuardarRespuesta("account/wallet", "clave-prueba", new byte[] { 1 }, DateTime.UtcNow);
        Assert.False(ClienteGw2.SirveLaGuardada("account/wallet", "clave-prueba", DateTime.UtcNow, out _));
    }

    [Fact]
    public void Actualizar_a_mano_olvida_lo_guardado()
    {
        var t = DateTime.UtcNow;
        ClienteGw2.GuardarRespuesta("characters?ids=all", "clave-prueba", new byte[] { 1 }, t);
        ClienteGw2.OlvidarGuardadas();
        Assert.False(ClienteGw2.SirveLaGuardada("characters?ids=all", "clave-prueba", t, out _));
    }

    [Fact]
    public void Los_permisos_no_valen_para_otra_clave()
    {
        ClienteGw2.OlvidarPermisos();
        Assert.False(ClienteGw2.PermisosVigentes("cualquiera", DateTime.UtcNow));
    }

    [Fact]
    public void El_texto_de_memoria_explica_las_cifras()
    {
        var t = Diagnostico.TextoMemoria();
        Assert.Contains("MB de RAM en uso", t);
        Assert.Contains("reservados", t);
    }
}
