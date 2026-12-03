using System.IO;
using AlfaWars.Datos;
using AlfaWars.Juego;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 3.2: actualizar sola, el informe de salud, calibrar con el juego y la instancia de pruebas.</summary>
public class PruebasVersion320
{
    private static string Release(string etiqueta, string url = "https://github.com/toxic3000/alfa-wars/releases/download/v3.3.0/Instalar-AlfaWars.exe",
        string nombre = "Instalar-AlfaWars.exe", long tam = 160_000_000, bool pre = false) =>
        $$"""{"tag_name":"{{etiqueta}}","draft":false,"prerelease":{{(pre ? "true" : "false")}},"body":"notas","assets":[{"name":"AlfaWars-Manual-English.pdf","browser_download_url":"https://github.com/toxic3000/alfa-wars/releases/download/{{etiqueta}}/AlfaWars-Manual-English.pdf","size":5000000},{"name":"{{nombre}}","browser_download_url":"{{url}}","size":{{tam}}}]}""";

    [Fact]
    public void Ve_la_version_nueva_y_solo_con_su_instalador()
    {
        var actual = new Version(3, 2, 0);
        var v = Actualizaciones.Interpretar(Release("v3.3.0"), actual)!;
        Assert.Equal(new Version(3, 3, 0), v.Version);
        Assert.EndsWith("/v3.3.0/Instalar-AlfaWars.exe", v.Url);
        Assert.Equal(160_000_000, v.Tamano);
        // La misma o una más vieja: nada
        Assert.Null(Actualizaciones.Interpretar(Release("v3.2.0"), actual));
        Assert.Null(Actualizaciones.Interpretar(Release("v3.1.1"), actual));
        // 3.10 > 3.9 (no como texto)
        Assert.NotNull(Actualizaciones.Interpretar(Release("v3.10.0", "https://github.com/toxic3000/alfa-wars/releases/download/v3.10.0/Instalar-AlfaWars.exe"), new Version(3, 9, 0)));
        // Las de prueba no
        Assert.Null(Actualizaciones.Interpretar(Release("v3.3.0", pre: true), actual));
        // Sin instalador, o un instalador de otro sitio, o uno diminuto: nada
        Assert.Null(Actualizaciones.Interpretar(Release("v3.3.0", nombre: "Otro.exe"), actual));
        Assert.Null(Actualizaciones.Interpretar(Release("v3.3.0", url: "https://ejemplo.com/Instalar-AlfaWars.exe"), actual));
        Assert.Null(Actualizaciones.Interpretar(Release("v3.3.0", url: "https://github.com/otro/alfa-wars/releases/download/v3.3.0/Instalar-AlfaWars.exe"), actual));
        Assert.Null(Actualizaciones.Interpretar(Release("v3.3.0", tam: 1000), actual));
        Assert.False(Actualizaciones.EsDescargaNuestra("https://github.com/toxic3000/alfa-wars/releases/download/../../otro/Instalar-AlfaWars.exe"));
        Assert.False(Actualizaciones.EsDescargaNuestra("http://github.com/toxic3000/alfa-wars/releases/download/v3.3.0/Instalar-AlfaWars.exe"));
    }

    [Fact]
    public void Busca_como_mucho_cada_6_horas_y_solo_si_lo_quieres()
    {
        var ahora = new DateTime(2026, 12, 3, 12, 0, 0);
        Assert.True(Actualizaciones.TocaBuscar(true, default, ahora));
        Assert.False(Actualizaciones.TocaBuscar(true, ahora.AddHours(-2), ahora));
        Assert.True(Actualizaciones.TocaBuscar(true, ahora.AddHours(-7), ahora));
        Assert.True(Actualizaciones.TocaBuscar(true, ahora.AddDays(2), ahora));   // reloj cambiado: no se queda sin mirar para siempre
        Assert.False(Actualizaciones.TocaBuscar(false, default, ahora));
    }

    [Fact]
    public void El_informe_de_salud_dice_lo_que_falla()
    {
        var ahora = new DateTime(2026, 12, 3, 12, 0, 0);
        string L(DateTime f, string t) => $"{f:yyyy-MM-dd HH:mm:ss}  {t}";
        var registro = new List<string>
        {
            L(ahora.AddDays(-10), "Error: viejo, no cuenta"),
            L(ahora.AddDays(-1), "Arranque: inicio 0 ms · panel visible 600 ms · datos de la cuenta leídos 5639 ms · 114 MB"),
            L(ahora.AddHours(-3), "Error: System.InvalidOperationException: algo"),
            "   at Algo.Metodo()",
        };
        for (int i = 0; i < 6; i++) registro.Add(L(ahora.AddHours(-i), $"API account/raids: An error occurred ({i} s)"));

        var p = Salud.Revisar(registro, (ahora.AddMinutes(-5), 1), true, ahora, 2);
        Assert.Contains(p, x => !x.Bien && x.Titulo.Contains("versión vieja"));
        Assert.Contains(p, x => !x.Bien && x.Titulo.StartsWith("1 error"));
        Assert.Contains(p, x => !x.Bien && x.Titulo.StartsWith("Se repite 6 veces") && x.Titulo.Contains("account/raids"));
        Assert.Contains(p, x => x.Bien && x.Titulo.Contains("5,6 s") || x.Bien && x.Titulo.Contains("5.6 s"));

        var bien = Salud.Revisar(new[] { L(ahora.AddHours(-1), "Arranque: datos de la cuenta leídos 3000 ms") }, (ahora.AddMinutes(-5), 2), true, ahora, 2);
        Assert.All(bien, x => Assert.True(x.Bien, x.Titulo));
        Assert.Contains(Salud.Revisar(Array.Empty<string>(), (ahora.AddDays(-3), 2), true, ahora, 2), x => !x.Bien && x.Titulo.Contains("no se actualiza"));
        Assert.Contains(Salud.Revisar(Array.Empty<string>(), null, false, ahora, 2), x => x.Bien && x.Titulo.Contains("Sin clave"));
    }

    private static EstadoJugador Mapa(float px, float py, float cx = 1000, float cy = 1000, float esc = 2) =>
        new(1, 15, 0, 0, 0, 0, 1, "Pj", 1, false, true, ContX: px, ContY: py, MapaCentroX: cx, MapaCentroY: cy, MapaEscala: esc);

    [Fact]
    public void Calibrar_saca_el_ajuste_de_un_clic_encima_del_personaje()
    {
        // Personaje 400 unidades a la derecha y 200 abajo del centro, escala 2 → (200, 100) px; en tu pantalla cae a ×1,1
        var j = Mapa(1400, 1200);
        var (a, _) = Proyeccion.Calibrar(j, 1920, 1080, 960 + 220, 540 + 110, 1.0);
        Assert.Equal(1.1, a!.Value, 2);
        // Con la interfaz grande (factor 1,11) el ajuste es lo que falta encima de ese factor
        var (b, _) = Proyeccion.Calibrar(j, 1920, 1080, 960 + 222, 540 + 111, 1.11);
        Assert.Equal(1.0, b!.Value, 2);
        // Personaje en el centro: no se puede
        Assert.Null(Proyeccion.Calibrar(Mapa(1010, 1000), 1920, 1080, 970, 540, 1).ajuste);
        // Clic hacia el otro lado: no se acepta
        Assert.Null(Proyeccion.Calibrar(j, 1920, 1080, 960 - 220, 540 - 110, 1).ajuste);
        // Fuera de lo normal: no se acepta
        Assert.Null(Proyeccion.Calibrar(j, 1920, 1080, 960 + 600, 540 + 300, 1).ajuste);
        // Y con el ajuste que sale, la ruta pone al personaje donde hiciste clic
        var (x, y) = Proyeccion.EnMapa(j.ContX, j.ContY, j, 1920, 1080, a.Value);
        Assert.Equal(960 + 220, x, 0); Assert.Equal(540 + 110, y, 0);
    }

    [Fact]
    public void Una_carpeta_de_datos_aparte_es_otra_instancia()
    {
        Assert.Equal("", App.Sufijo(null));
        Assert.Equal("", App.Sufijo(""));
        var a = App.Sufijo(@"C:\Temp\prueba-a");
        Assert.StartsWith("-", a);
        Assert.NotEqual(a, App.Sufijo(@"C:\Temp\prueba-b"));
        Assert.Equal(a, App.Sufijo(@"c:\temp\PRUEBA-A\"));   // la misma carpeta escrita de otra forma
    }

    [Fact]
    public void El_lobo_deja_sitio_a_los_iconos_del_juego()
    {
        // En el juego, con la interfaz normal, los iconos llegan a unos 285 px: el lobo empieza bastante después
        Assert.True(Proyeccion.LoboPorDefecto(1).x >= 320);
    }

    // ── Lo que encontró la revisión ──

    [Fact]
    public void Guarda_la_huella_sha256_de_GitHub_si_viene()
    {
        var hex = new string('a', 64);
        var json = Release("v3.3.0").Replace("\"size\":160000000}", "\"size\":160000000,\"digest\":\"sha256:" + hex.ToUpperInvariant() + "\"}");
        Assert.Contains("digest", json);
        Assert.Equal(hex, Actualizaciones.Interpretar(json, new Version(3, 2, 0))!.Sha256);
        Assert.Equal("", Actualizaciones.Interpretar(Release("v3.3.0"), new Version(3, 2, 0))!.Sha256);   // sin huella, se comprueba lo de siempre
    }

    [Fact]
    public void El_registro_y_la_salud_no_dependen_de_la_region()
    {
        var antes = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            // Una región con otro separador de horas: la fecha se escribe y se lee igual
            var raro = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
            raro.DateTimeFormat.TimeSeparator = ".";
            System.Globalization.CultureInfo.CurrentCulture = raro;
            var ahora = new DateTime(2026, 12, 3, 12, 0, 0);
            var linea = ahora.AddHours(-1).ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + "  Actualizar: el instalador falló: sin espacio";
            var r = Salud.Revisar(new[] { linea }, null, false, ahora, 2);
            Assert.Contains(r, p => !p.Bien && p.Titulo.StartsWith("1 error"));   // un fallo al actualizar cuenta como error
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = antes; }
    }

    [Fact]
    public void Una_ruta_de_datos_rara_no_impide_arrancar()
    {
        var s = App.Sufijo("C:\a" + (char)0 + "b");   // GetFullPath no acepta el caracter nulo
        Assert.StartsWith("-", s);
        Assert.Equal(13, s.Length);
    }

    [Fact]
    public void Publicar_se_para_ante_la_duda()
    {
        var raiz = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(raiz, "construir.ps1"))) raiz = Path.GetDirectoryName(raiz)!;
        var p = File.ReadAllText(Path.Combine(raiz, "tools", "publicar.ps1"));
        Assert.Contains("$prohibido.Count -eq 0", p);                  // privado.txt vacío: no se publica
        Assert.Contains("$codigo -ne 1", p);                           // git grep que falla no cuenta como «limpio»
        Assert.Contains("Test-Privado ([IO.File]::ReadAllBytes($f))", p);   // lo que se sube (el .exe) también se mira
        Assert.Contains("--verify-tag", p);                            // sin push, no hay versión
        Assert.Contains("PathMap", File.ReadAllText(Path.Combine(raiz, "construir.ps1")));   // el .exe sin tu usuario de Windows
        Assert.DoesNotContain("-match 'Error", File.ReadAllText(Path.Combine(raiz, "tools", "humo.ps1")));   // «An error occurred» sin conexión no cuenta
    }
}
