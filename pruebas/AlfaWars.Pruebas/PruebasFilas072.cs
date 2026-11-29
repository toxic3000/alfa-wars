using AlfaWars.Comercio;
using AlfaWars.Datos;
using AlfaWars.Interfaz;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 0.7.2: filas de Oro en líneas (lo esencial, consejos y avisos aparte).</summary>
public class PruebasFilas072
{
    private static readonly Objeto Salida = new(1, "Espada", "Weapon", "Exotic", 80, "", false);
    private static readonly Receta Rec = new(1, 1, 1, new[] { "Weaponsmith" }, 400, new[] { new Ingrediente(2, 1) });

    private static Rentable R(bool flojo = false, int hoja = 0) =>
        new(Rec, Salida, 10_000, 15_000, 9_000, 0, "Armero 400", false, MercadoFlojo: flojo) { Hoja = hoja, Precio = new PrecioBazar(1, 10_000, 18_000, 400, 100, DateTime.Now) };

    [Fact]
    public void La_primera_linea_de_fabricar_dice_coste_lo_que_te_llevas_y_cuantas_hacer()
    {
        var (detalle, aviso) = VentanaAlfa.TextosFabricar(R(), null, null);
        Assert.Equal("Armero 400 · cuesta 1 o → te llevas 1 o 50 p (+50%) · haz como mucho 20 de una vez", detalle.Split('\n')[0]);
        Assert.Equal("", aviso);
    }

    [Fact]
    public void Los_avisos_de_fabricar_van_aparte()
    {
        var (detalle, aviso) = VentanaAlfa.TextosFabricar(R(flojo: true, hoja: 99), "Hoja de espada", 2_500);
        Assert.DoesNotContain("🔒", detalle);
        Assert.Contains("🔒 antes aprende la receta con «Hoja de espada» (25 p)", aviso);
        Assert.Contains("⚠ poco movimiento", aviso);
    }

    private static Reventa Rv(int? vendidos = null) => new(new PrecioBazar(5, 1000, 1300, 2000, 2000, DateTime.Now), 1001, 1250, 61, 10) { Vendidos = vendidos };

    [Fact]
    public void Revender_en_dos_lineas_y_lo_tuyo_como_aviso()
    {
        var (detalle, aviso) = VentanaAlfa.TextosReventa(Rv(), (5, 990));
        var lineas = detalle.Split('\n');
        Assert.Equal(2, lineas.Length);
        Assert.StartsWith("orden de compra a 10 p 1 c → véndelo a 12 p 50 c", lineas[0]);
        Assert.StartsWith("mercado alta", lineas[1]);
        Assert.Contains("✔ ya tienes una orden de compra de 5 a 9 p 90 c (te superaron)", aviso);
    }

    [Fact]
    public void Uno_vendido_en_singular_y_ninguno_como_aviso()
    {
        Assert.Contains("📦 1 vendido", VentanaAlfa.TextosReventa(Rv(1), null).detalle);
        Assert.DoesNotContain("vendidos", VentanaAlfa.TextosReventa(Rv(1), null).detalle);
        Assert.Contains("⚠ no se vendió ninguno", VentanaAlfa.TextosReventa(Rv(0), null).aviso);
    }

    [Fact]
    public void Muchas_disciplinas_no_se_enumeran_todas()
    {
        Assert.Equal("cualquier disciplina (9) 400", Analisis.TextoDisciplinas(new[] { "a", "b", "c", "d", "e", "f", "g", "h", "i" }, 400));
        Assert.Equal("Sastre / Peletero 500", Analisis.TextoDisciplinas(new[] { "Tailor", "Leatherworker" }, 500));
    }
}
