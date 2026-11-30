using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Eventos;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.8.4: lo crítico antes de la 1.0 (errores claros, datos a salvo, eventos más rápidos).</summary>
public class PruebasCritico084
{
    [Fact]
    public void Un_error_desconocido_no_se_ensena_en_crudo()
    {
        var t = Textos.Error(new FormatException("Input string was not in a correct format."));
        Assert.DoesNotContain("Input string", t);
        Assert.Contains("registro", t);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "clave de API")]
    [InlineData(HttpStatusCode.Forbidden, "clave de API")]
    [InlineData(HttpStatusCode.TooManyRequests, "demasiadas consultas")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "mantenimiento")]
    public void Un_error_http_con_codigo_no_se_dice_sin_conexion(HttpStatusCode codigo, string esperado)
    {
        var t = Textos.Error(new HttpRequestException("x", null, codigo));
        Assert.Contains(esperado, t);
        Assert.DoesNotContain("sin conexión", t);
    }

    [Fact]
    public void Los_mensajes_ya_escritos_para_personas_salen_tal_cual()
    {
        var t = Textos.Error(new InvalidOperationException("Tu clave de API no tiene el permiso «tradingpost» (el del Bazar). Crea otra."));
        Assert.StartsWith("Tu clave de API no tiene el permiso «tradingpost»", t);
    }

    [Fact]
    public void Una_pagina_html_de_mantenimiento_queda_en_una_linea_corta()
    {
        var html = "<html><head><title>503 Service Unavailable</title></head>\n<body>\n<h1>Service Unavailable</h1>\n" + new string('x', 5000) + "</body></html>";
        var m = ClienteGw2.MensajeCorto(html);
        Assert.DoesNotContain("<", m);
        Assert.DoesNotContain("\n", m);
        Assert.True(m.Length <= 101, m.Length.ToString());
        Assert.StartsWith("503 Service Unavailable", m);
    }

    [Fact]
    public void El_mensaje_json_de_la_api_se_usa_tal_cual() => Assert.Equal("Invalid access token", ClienteGw2.MensajeCorto("{\"text\":\"Invalid access token\"}"));

    [Fact]
    public void Un_archivo_bueno_que_no_sirve_no_se_cambia_por_su_copia_bak()
    {
        var d = Directory.CreateTempSubdirectory("aw-084-").FullName;
        try
        {
            var ruta = Path.Combine(d, "cuenta.json");
            File.WriteAllText(ruta, "{\"clave\":\"otra\"}");
            File.WriteAllText(ruta + ".bak", "{\"clave\":\"esta\"}");
            var r = ArchivoSeguro.Leer(ruta, t => JsonSerializer.Deserialize<Dictionary<string, string>>(t) is { } x && x["clave"] == "esta" ? x : null);
            Assert.Null(r);                                                  // no sirve, pero no está dañado
            Assert.Equal("{\"clave\":\"otra\"}", File.ReadAllText(ruta));    // y no se pisó con la copia vieja
            Assert.Empty(Directory.GetFiles(d, "*.dañado-*"));
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact]
    public void Si_el_principal_esta_danado_si_se_usa_la_copia_bak()
    {
        var d = Directory.CreateTempSubdirectory("aw-084-").FullName;
        try
        {
            var ruta = Path.Combine(d, "progreso.json");
            File.WriteAllText(ruta, "{ \"v\": [1");
            File.WriteAllText(ruta + ".bak", "{\"v\":7}");
            var r = ArchivoSeguro.Leer(ruta, t => JsonSerializer.Deserialize<Dictionary<string, int>>(t));
            Assert.Equal(7, r!["v"]);
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact]
    public void Los_pinceles_se_reutilizan_y_estan_congelados()
    {
        var a = Textos.Pincel("#8BE04E");
        Assert.Same(a, Textos.Pincel("#8be04e"));
        Assert.True(a.IsFrozen);
    }

    [Fact]
    public void El_dia_de_un_grupo_es_lo_mismo_que_filtrar_el_dia_entero()
    {
        var hoy = DateTime.UtcNow.Date;
        var todo = Calendario.Dia(hoy);
        foreach (var g in Calendario.Grupos.Take(10))
        {
            var esperado = todo.Where(o => ReferenceEquals(o.Grupo, g)).Select(o => (o.Fase.Nombre, o.InicioUtc)).ToList();
            Assert.Equal(esperado, Calendario.Dia(hoy, new[] { g }).Select(o => (o.Fase.Nombre, o.InicioUtc)).ToList());
        }
    }

    [Fact]
    public void Los_favoritos_dan_lo_mismo_con_la_lista_compartida()
    {
        var ahora = DateTime.UtcNow;
        var proximas = Calendario.Proximos(ahora, 48);
        foreach (var o in proximas.Take(20))
            Assert.Equal(Calendario.Siguiente(o.Clave, ahora)?.InicioUtc, Calendario.Siguiente(o.Clave, ahora, proximas)?.InicioUtc);
    }
}
