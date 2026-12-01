using AlfaWars.Api;
using AlfaWars.Guias;
using AlfaWars.Juego;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.9.13: lo que salió al revisar la exploración y las guías.</summary>
public class PruebasGuias0913
{
    private static Guia ConLogro() => new()
    {
        Id = "g", Titulo = "Prueba",
        Pasos = new() { new Paso { Texto = "Consigue el logro", Tipo = "logro", Logro = 5 }, new Paso { Texto = "Después", Tipo = "manual" } },
    };

    [Fact]
    public void Volver_atras_a_un_logro_ya_hecho_deja_leerlo()
    {
        var ahora = DateTime.Now;
        var cuenta = new DatosCuenta { LogrosHechos = new() { 5 } };
        var m = new MotorGuia(() => ahora);
        m.Iniciar(ConLogro());
        ahora = ahora.AddSeconds(5);
        Assert.True(m.Actualizar(null, cuenta));        // al empezar, un logro ya hecho se da por hecho
        m.Anterior();
        ahora = ahora.AddSeconds(5);
        Assert.False(m.Actualizar(null, cuenta));       // al volver atrás, no salta otra vez (antes, al instante)
        Assert.Equal(0, m.Indice);
    }

    [Fact]
    public void Llegar_cuenta_la_altura()
    {
        var p = new Paso { Texto = "Sube", Mapa = 15, Destino = new[] { 0f, 30f, 0f }, Radio = 3 };
        EstadoJugador En(float y) => new(1, 15, 0, y, 0, 0, 1, "Toxica", 1, false, false);
        Assert.False(MotorGuia.Cumplido(p, En(0), null));    // debajo, 30 m más abajo
        Assert.True(MotorGuia.Cumplido(p, En(29), null));
    }
}
