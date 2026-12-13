using System.IO;
using System.Text.Json;
using AlfaWars.Guias;

namespace AlfaWars.Exploracion;

/// <summary>
/// 3.8: la altura de los puntos. La API solo da el sitio en plano; Alfa Wars apunta a qué altura estabas tú al completar cada uno y, con
/// tu siguiente personaje, lo dice («30 m más arriba»). Solo en tu PC (alturas.json): números de puntos y metros, nada tuyo.
/// </summary>
public static class Alturas
{
    private static Dictionary<string, float>? _a;
    private static string Ruta => Path.Combine(Rutas.Datos, "alturas.json");
    private static Dictionary<string, float> A => _a ??= Datos.ArchivoSeguro.Leer(Ruta, t => JsonSerializer.Deserialize<Dictionary<string, float>>(t)) ?? new();
    private const byte Grifo = 2, Dragon = 8;   // volando no estás a la altura del punto

    public static int Sabidas => A.Count;
    public static float? De(int mapa, Punto p) => p.Altura ?? (A.TryGetValue($"{mapa}|{p.Clave}", out var y) ? y : null);

    /// <summary>Estás en el punto: se apunta la altura (andando, no volando).</summary>
    public static void Anotar(int mapa, Punto p, float y, byte montura)
    {
        if (p.Tipo == TipoPunto.Destino || montura is Grifo or Dragon || !float.IsFinite(y)) return;
        var k = $"{mapa}|{p.Clave}";
        if (A.TryGetValue(k, out var ya) && Math.Abs(ya - y) < 3) return;
        A[k] = MathF.Round(y, 1);
        try { Datos.ArchivoSeguro.Escribir(Ruta, JsonSerializer.Serialize(A)); } catch (Exception ex) { Api.Registro.Escribir("alturas.json: " + ex.Message); }
    }

    /// <summary>«▲ 30 m más arriba», «▼ 12 m más abajo», o que no se sabe si estás encima y no lo encuentras.</summary>
    /// <param name="y">Tu altura; <paramref name="altura"/>, la del punto (null: no se sabe).</param>
    public static string Texto(float y, float? altura, double metros)
    {
        if (altura is not { } a) return metros < 15 ? "¿No lo ves? Puede estar en otro piso" : "";
        int dif = (int)Math.Round(a - y);
        // De lejos, unos metros de cuesta no dicen nada; de cerca, un piso sí
        if (Math.Abs(dif) < (metros < 60 ? 6 : 25)) return "";
        return dif > 0 ? $"▲ {dif} m más arriba" : $"▼ {-dif} m más abajo";
    }

    internal static void Olvidar() => _a = new();
}
