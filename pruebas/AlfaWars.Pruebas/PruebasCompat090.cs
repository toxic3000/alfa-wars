using System.IO;
using AlfaWars.Guias;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.0: tus ajustes sobreviven a un valor estropeado y a volver a una versión anterior.</summary>
public class PruebasCompat090
{
    [Fact]
    public void Un_valor_estropeado_no_tira_todos_tus_ajustes()
    {
        // «Tema» con un número donde va texto: antes se perdía el archivo entero
        var p = Progreso.Deserializar("{\"Tema\": 5, \"Objetivos\": [30704, 81908], \"Opacidad\": 0.5}");
        Assert.NotNull(p);
        Assert.Equal(new[] { 30704, 81908 }, p!.Objetivos);
        Assert.Equal(0.5, p.Opacidad);
        Assert.Equal("Jauría", p.Tema);   // el estropeado vuelve a su valor de siempre
    }

    [Fact]
    public void Un_perfil_vacio_se_quita_al_cargar()
    {
        var p = Progreso.Deserializar("{\"Perfiles\": {\"X\": null}}");
        Assert.NotNull(p);
        Assert.DoesNotContain("X", p!.Perfiles.Keys);
    }

    [Fact]
    public void Lo_que_escribe_una_version_nueva_se_conserva_al_guardar()
    {
        var p = Progreso.Deserializar("{\"Tema\": \"Océano\", \"AjusteDelFuturo\": {\"a\": 1}}")!;
        var texto = Progreso.Serializar(p);
        Assert.Contains("AjusteDelFuturo", texto);
        Assert.Equal("Océano", Progreso.Deserializar(texto)!.Tema);
    }

    [Fact]
    public void Un_archivo_que_no_es_json_sigue_contando_como_danado() =>
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => Progreso.Deserializar("{ esto no es json"));
}

public class PruebasRestaurar090
{
    [Fact]
    public void Una_copia_con_ajustes_danados_no_cambia_nada()
    {
        var zip = Path.Combine(Path.GetTempPath(), $"aw-090-{Guid.NewGuid():N}.zip");
        try
        {
            using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
            using (var w = new StreamWriter(z.CreateEntry("progreso.json").Open())) w.Write("{ esto no es json");
            var ex = Assert.Throws<InvalidDataException>(() => AlfaWars.Datos.Copias.Restaurar(zip));
            Assert.Contains("No se ha cambiado nada", ex.Message);
            Assert.False(AlfaWars.Datos.ArchivoSeguro.Congelado);
        }
        finally { File.Delete(zip); }
    }

    [Fact]
    public void Un_archivo_que_no_es_zip_se_explica()
    {
        var f = Path.Combine(Path.GetTempPath(), $"aw-090-{Guid.NewGuid():N}.zip");
        try
        {
            File.WriteAllText(f, "no soy un zip");
            var ex = Assert.Throws<InvalidDataException>(() => AlfaWars.Datos.Copias.Restaurar(f));
            Assert.Contains("no es una copia de Alfa Wars", ex.Message);
        }
        finally { File.Delete(f); }
    }
}
