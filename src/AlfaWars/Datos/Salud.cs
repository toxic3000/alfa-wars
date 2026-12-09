using System.IO;
using System.Text.RegularExpressions;

namespace AlfaWars.Datos;

/// <summary>Una comprobación del informe de salud: bien o no, qué pasa y, si hace falta, qué hacer.</summary>
public sealed record PuntoSalud(bool Bien, string Titulo, string Detalle = "");

/// <summary>
/// 3.2: el informe de salud de Ajustes. Alfa Wars se revisa a sí misma en tu PC con lo que ya guarda: si la copia rápida de tu
/// cuenta se está guardando, los errores de la última semana, los avisos que se repiten y cuánto tarda en arrancar. Antes, un
/// fallo que solo pasaba en un PC (como el desinstalador de la 3.0 y la 3.1) podía durar versiones sin que nadie lo viera.
/// </summary>
public static partial class Salud
{
    /// <summary>Las líneas del registro de los últimos <paramref name="dias"/> días, con su fecha.</summary>
    internal static List<(DateTime cuando, string texto)> Recientes(IEnumerable<string> lineas, DateTime ahora, int dias = 7)
    {
        var r = new List<(DateTime, string)>();
        foreach (var l in lineas)
        {
            if (l.Length < 21 || !DateTime.TryParseExact(l[..19], "yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None, out var f)) continue;
            if (ahora - f <= TimeSpan.FromDays(dias)) r.Add((f, l[19..].Trim()));
        }
        return r;
    }

    [GeneratedRegex(@"\d+")] private static partial Regex Numeros();

    /// <summary>Revisa todo. <paramref name="cuenta"/>: fecha y formato de cuenta.json (o null si no existe); hayClave: si tienes clave.</summary>
    internal static List<PuntoSalud> Revisar(IReadOnlyList<string> registro, (DateTime escrito, int formato)? cuenta, bool hayClave, DateTime ahora, int formatoActual)
    {
        var r = new List<PuntoSalud>();
        var recientes = Recientes(registro, ahora);

        // 1. La copia rápida de tu cuenta (para ver tus datos al instante al abrir y sin conexión)
        if (!hayClave) r.Add(new(true, "Sin clave de API: no hay datos de tu cuenta que guardar"));
        else if (cuenta is not { } c) r.Add(new(false, "La copia rápida de tu cuenta aún no existe", "Se crea tras la primera lectura completa de tu cuenta. Si sigue así tras unos minutos con la app abierta, mira «Probar la conexión»."));
        else if (c.formato != formatoActual) r.Add(new(false, "La copia rápida de tu cuenta es de una versión vieja y no se usa", $"Se guardó el {c.escrito:dd/MM HH:mm}. Al abrir, tus datos tardan en salir hasta que llega la API."));
        else if (ahora - c.escrito > TimeSpan.FromDays(1)) r.Add(new(false, $"La copia rápida de tu cuenta no se actualiza desde el {c.escrito:dd/MM HH:mm}",
            "Puede ser normal si no has abierto Alfa Wars desde entonces. Si la tienes abierta, la API está fallando en algo: mira los avisos de abajo."));
        else r.Add(new(true, $"La copia rápida de tu cuenta está al día ({c.escrito:dd/MM HH:mm})"));

        // 2. Errores de la última semana (los que se capturan para que la app no se cierre)
        var errores = recientes.Where(x => x.texto.StartsWith("Error") || x.texto.StartsWith("Tarea:") || x.texto.StartsWith("Actualizar:")).ToList();
        if (errores.Count == 0) r.Add(new(true, "Sin errores en los últimos 7 días"));
        else
        {
            var ultimo = errores[^1];
            var primera = ultimo.texto.Split('\n')[0].TrimEnd().TrimEnd('.');
            r.Add(new(false, $"{errores.Count} {(errores.Count == 1 ? "error" : "errores")} en los últimos 7 días",
                $"El último, el {ultimo.cuando:dd/MM HH:mm}: {(primera.Length > 160 ? primera[..160] + "…" : primera)}. «Copiar informe» lo incluye para pedir ayuda."));
        }

        // 3. Avisos que se repiten (la misma línea, sin contar los números, 5 veces o más)
        var repetidos = recientes.Where(x => !x.texto.StartsWith("Arranque:"))
            .GroupBy(x => Numeros().Replace(x.texto, "N")).Where(g => g.Count() >= 5).OrderByDescending(g => g.Count()).Take(3).ToList();
        foreach (var g in repetidos)
        {
            var t = g.Last().texto;
            r.Add(new(false, $"Se repite {g.Count()} veces: {(t.Length > 120 ? t[..120] + "…" : t)}"));
        }
        if (repetidos.Count == 0) r.Add(new(true, "Ningún aviso se repite"));

        // 4. Cuánto tarda en tener tus datos al arrancar
        if (recientes.LastOrDefault(x => x.texto.StartsWith("Arranque:")) is { texto: { } a } && Regex.Match(a, @"datos de la cuenta leídos (\d+) ms") is { Success: true } m)
        {
            double s = int.Parse(m.Groups[1].Value) / 1000.0;
            r.Add(new(s <= 15, $"Al arrancar, tus datos estuvieron listos en {s:0.#} s" + (s > 15 ? " (lento: la API de GW2 tarda, o tu conexión)" : "")));
        }
        return r;
    }

    /// <summary>3.5: la memoria, lo que más usas (contado solo en tu PC) y las flechas que apuntaban mal.</summary>
    internal static List<PuntoSalud> LoTuyo(Guias.Progreso a, long memoriaMb, bool enciclopedia, long? cerradaMb = null)
    {
        // Esto se mira con la ventana abierta: la cifra que importa es la de con la ventana cerrada (mientras juegas)
        bool bien = cerradaMb is null or <= 150;
        var r = new List<PuntoSalud>
        {
            new(bien, cerradaMb is { } c ? $"Memoria con la ventana cerrada: {c} MB" + (bien ? "" : " (la meta es menos de 150 MB)") : $"Memoria: {memoriaMb} MB con la ventana abierta",
                $"Ahora, con la ventana abierta, {memoriaMb} MB" + (enciclopedia ? " (la enciclopedia ocupa unos 60–90 MB)" : "") +
                ". Al cerrarla, Alfa Wars suelta lo que no usa, y lo vuelve a mirar cada 5 minutos mientras juegas."),
        };
        var (mas, _) = Usos.Resumen(a.Usos, Array.Empty<string>(), 6);
        r.Add(new(true, mas.Count == 0 ? "Lo que más usas: aún nada contado" : "Lo que más usas: " + string.Join(" · ", mas.Select(u => $"{u.que} ({u.veces})")),
            "Se cuenta solo en tu PC y no sale de aquí. Sirve para saber qué sobra y qué falta (si copias el informe, va dentro)."));
        if (a.FlechasMal.Count > 0)
            r.Add(new(false, $"La flecha apuntó mal {a.FlechasMal.Count} {(a.FlechasMal.Count == 1 ? "vez" : "veces")} (👎)", "La última: " + a.FlechasMal[0].Replace("|", " · ") + ". «Copiar informe» lo incluye para arreglarlo."));
        if (a.SinConfirmar.Count > 0)
            r.Add(new(true, $"{a.SinConfirmar.Count} puntos de exploración dados por hechos al pasar, sin confirmar (salen con «¿hecho?» en Rutas)"));
        return r;
    }

    /// <summary>Lo de verdad, desde tus archivos.</summary>
    public static List<PuntoSalud> Revisar(bool hayClave)
    {
        var registro = File.Exists(Api.Registro.Ruta) ? File.ReadAllLines(Api.Registro.Ruta) : Array.Empty<string>();
        var ruta = Path.Combine(Guias.Rutas.Datos, "cuenta.json");
        (DateTime, int)? cuenta = null;
        if (File.Exists(ruta))
        {
            int formato = 0;
            try
            {
                // Solo el principio: {"Version":2,...}
                using var f = File.OpenRead(ruta);
                var buf = new byte[64]; int n = f.Read(buf, 0, buf.Length);
                var m = Regex.Match(System.Text.Encoding.UTF8.GetString(buf, 0, n), "\"Version\"\\s*:\\s*(\\d+)");
                if (m.Success) formato = int.Parse(m.Groups[1].Value);
            }
            catch { }
            cuenta = (File.GetLastWriteTime(ruta), formato);
        }
        // Los errores pueden llevar rutas con tu nombre de usuario de Windows: fuera
        return Revisar(registro, cuenta, hayClave, DateTime.Now, Api.CuentaGuardada.Formato)
            .Select(p => p with { Titulo = Diagnostico.SinUsuario(p.Titulo), Detalle = Diagnostico.SinUsuario(p.Detalle) }).ToList();
    }
}
