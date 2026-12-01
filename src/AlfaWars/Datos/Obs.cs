using System.IO;
using AlfaWars.Guias;

namespace AlfaWars.Datos;

/// <summary>
/// 1.3: un archivo de texto para OBS (fuente «Texto» → «Leer desde archivo») o para lo que quieras enseñar en directo. Solo se reescribe
/// si cambia, y de golpe (a un temporal y luego se cambia el nombre) para que OBS nunca lea un archivo a medias.
/// </summary>
public static class Obs
{
    public static string Ruta => Path.Combine(Rutas.Datos, "obs.txt");
    private static string? _ultimo;

    /// <summary>Al quitar la opción: sin archivo (si no, OBS seguiría enseñando lo último).</summary>
    public static void Borrar()
    {
        _ultimo = null;
        try { if (File.Exists(Ruta)) File.Delete(Ruta); } catch (Exception ex) { Api.Registro.Escribir("obs.txt: " + ex.Message); }
    }

    public static void Escribir(string texto)
    {
        if (texto == _ultimo) return;
        try
        {
            var tmp = Ruta + ".tmp";
            File.WriteAllText(tmp, texto);
            File.Move(tmp, Ruta, true);
            _ultimo = texto;
        }
        catch (Exception ex) { Api.Registro.Escribir("obs.txt: " + ex.Message); _ultimo = texto; }   // no reintentar cada 5 s
    }
}
