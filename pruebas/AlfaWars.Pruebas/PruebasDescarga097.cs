using System.IO;
using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.7: la descarga de la enciclopedia se retoma donde se cortó.</summary>
public class PruebasDescarga097 : IDisposable
{
    private readonly string _antes = DescargaParcial.Carpeta;
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "alfawars-parcial-" + Guid.NewGuid().ToString("N"));

    public PruebasDescarga097() => DescargaParcial.Carpeta = _dir;
    public void Dispose() { DescargaParcial.Carpeta = _antes; if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void Una_pagina_guardada_se_vuelve_a_leer_igual()
    {
        Assert.Null(DescargaParcial.Leer("items?lang=es", 3));
        DescargaParcial.Guardar("items?lang=es", 3, "371", "[{\"id\":1,\"name\":\"a\\nb\"}]");
        Assert.Equal(("[{\"id\":1,\"name\":\"a\\nb\"}]", "371"), DescargaParcial.Leer("items?lang=es", 3));
        Assert.Null(DescargaParcial.Leer("recipes", 3));                         // cada ruta lo suyo
        Assert.Equal(1, DescargaParcial.Guardadas("items?lang=es"));
    }

    [Fact]
    public void Las_de_mas_de_un_dia_no_valen()
    {
        DescargaParcial.Guardar("recipes", 0, "60", "[]");
        Assert.NotNull(DescargaParcial.Leer("recipes", 0));
        Assert.Null(DescargaParcial.Leer("recipes", 0, DateTime.Now.AddHours(25)));
        Assert.Equal(0, DescargaParcial.Guardadas("recipes", DateTime.Now.AddHours(25)));
    }

    [Fact]
    public void Al_terminar_se_borra_solo_lo_de_esa_ruta()
    {
        DescargaParcial.Guardar("items?lang=es", 0, "2", "[]");
        DescargaParcial.Guardar("items?lang=en", 0, "2", "[]");
        DescargaParcial.Borrar("items?lang=es");
        Assert.Null(DescargaParcial.Leer("items?lang=es", 0));
        Assert.NotNull(DescargaParcial.Leer("items?lang=en", 0));
        DescargaParcial.Borrar("items?lang=en");
        Assert.False(Directory.Exists(_dir));                                     // vacía: fuera
    }

    [Fact]
    public void Un_archivo_roto_no_falla()
    {
        DescargaParcial.Guardar("recipes", 1, "5", "[]");
        foreach (var f in Directory.GetFiles(_dir)) File.WriteAllText(f, "sin salto");
        Assert.Null(DescargaParcial.Leer("recipes", 1));
    }
}
