using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.5: el modo para retransmitir también cambia los nombres de los personajes.</summary>
public class PruebasPrivacidad095
{
    private static readonly string[] Pjs = { "Toxica", "Toxica Dos", "Lobo" };

    [Fact]
    public void Cambia_cada_nombre_por_su_numero()
    {
        Assert.Equal("Personaje 1 ×3 · Banco ×2", Privacidad.Texto("Toxica ×3 · Banco ×2", Pjs));
        Assert.Equal("Personaje 3: 10", Privacidad.Texto("Lobo: 10", Pjs));
    }

    [Fact]
    public void El_nombre_mas_largo_primero()
    {
        Assert.Equal("Personaje 2 ×1 · Personaje 1 ×4", Privacidad.Texto("Toxica Dos ×1 · Toxica ×4", Pjs));
    }

    [Fact]
    public void Solo_palabras_enteras()
    {
        Assert.Equal("Lobotomía y Personaje 3", Privacidad.Texto("Lobotomía y Lobo", Pjs));
        Assert.Equal("Almacén de materiales ×215", Privacidad.Texto("Almacén de materiales ×215", Pjs));
    }

    [Fact]
    public void Nombres_con_signos_y_tildes()
    {
        Assert.Equal("Personaje 1 ×1", Privacidad.Texto("Ñandú (Él) ×1", new[] { "Ñandú (Él)" }));
        Assert.Equal("Personaje 1 (ligado) ×1", Privacidad.Texto("Zoë (ligado) ×1", new[] { "Zoë" }));
    }

    [Fact]
    public void Sin_personajes_o_sin_texto_no_cambia_nada()
    {
        Assert.Equal("Toxica", Privacidad.Texto("Toxica", Array.Empty<string>()));
        Assert.Equal("", Privacidad.Texto(null, Pjs));
    }
}
