namespace AlfaWars.Datos;

/// <summary>
/// 1.5: filtros escritos en la búsqueda de la Enciclopedia, para no tener que tocar los desplegables:
/// <c>r:legendario</c> (rareza), <c>t:arma</c> (tipo), <c>n:80</c> o <c>n:&gt;=60</c> (nivel), y <c>#tengo</c>, <c>#fab</c> (lo que
/// puedo fabricar), <c>#fav</c> (favoritos), <c>#bazar</c> (se vende en el Bazar). Se escriben en cualquier parte y en cualquier orden,
/// sin tildes ni mayúsculas, y bastan las primeras letras («r:leg», «t:mat»). Lo demás se busca como siempre.
/// </summary>
/// <summary>Rareza: clave de la API («Exotic»). Tipo: el nombre en español, como en el desplegable («Herramienta»).</summary>
public sealed record FiltrosBusqueda(string Texto, string? Rareza, string? Tipo, int? NivelMin, int? NivelMax, bool Tengo, bool Fabricar, bool Favoritos, bool Bazar,
    List<string> NoEntendidos)
{
    public bool Alguno => Rareza is not null || Tipo is not null || NivelMin is not null || NivelMax is not null || Tengo || Fabricar || Favoritos || Bazar;

    public static readonly string Ayuda = "Filtros: r:exótico · t:arma · n:80 (o n:>=60) · #tengo · #fab · #fav · #bazar";

    private static string N(string s) => Buscador.Normalizar(s);

    public static FiltrosBusqueda Separar(string texto)
    {
        string? rareza = null, tipo = null; int? min = null, max = null;
        bool tengo = false, fab = false, fav = false, bazar = false;
        var resto = new List<string>();
        var raros = new List<string>();
        foreach (var palabra in (texto ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = palabra.Trim();
            int dos = p.IndexOf(':');
            string clave = dos > 0 ? N(p[..dos]) : "", valor = dos > 0 ? p[(dos + 1)..] : "";
            if (dos > 0 && valor.Length > 0 && clave is "r" or "rareza")
            {
                var v = N(valor);
                if (v.Length == 0) { raros.Add(p); continue; }   // «r:.»: antes valía cualquiera
                // Primero el nombre exacto y después por las primeras letras («t:arma» es Arma, no Armadura)
                if (v is "comun" or "normal") v = "basico";   // 3.6: en el juego es «Básico», pero mucha gente dice «común»
                var k = Interfaz.Textos.Rarezas.FirstOrDefault(r => N(r.Value.nombre) == v || N(r.Key) == v).Key
                     ?? Interfaz.Textos.Rarezas.FirstOrDefault(r => N(r.Value.nombre).StartsWith(v, StringComparison.Ordinal) || N(r.Key).StartsWith(v, StringComparison.Ordinal)).Key;
                if (k is not null) rareza = k; else raros.Add(p);
            }
            else if (dos > 0 && valor.Length > 0 && clave is "t" or "tipo")
            {
                var v = N(valor);
                if (v.Length == 0) { raros.Add(p); continue; }
                var k = Interfaz.Textos.Tipos.FirstOrDefault(t => N(t.Value) == v || N(t.Key) == v).Key
                     ?? Interfaz.Textos.Tipos.FirstOrDefault(t => N(t.Value).StartsWith(v, StringComparison.Ordinal) || N(t.Key).StartsWith(v, StringComparison.Ordinal)).Key;
                if (k is not null) tipo = Interfaz.Textos.Tipos[k]; else raros.Add(p);   // por su nombre: «Herramienta» son dos tipos de la API
            }
            else if (dos > 0 && valor.Length > 0 && clave is "n" or "nivel")
            {
                var v = valor.Replace(" ", "");
                if (v.StartsWith(">=") && int.TryParse(v[2..], out var a)) min = a;
                else if (v.StartsWith("<=") && int.TryParse(v[2..], out var b)) max = b;
                else if (v.StartsWith('>') && int.TryParse(v[1..], out var c)) min = c == int.MaxValue ? c : c + 1;
                else if (v.StartsWith('<') && int.TryParse(v[1..], out var d)) max = d == int.MinValue ? d : d - 1;
                else if (v.Contains('-') && v.Split('-') is [var x, var y] && int.TryParse(x, out var lx) && int.TryParse(y, out var ly)) { min = Math.Min(lx, ly); max = Math.Max(lx, ly); }   // «80-60» también
                else if (int.TryParse(v, out var e)) min = max = e;
                else raros.Add(p);
            }
            else if (p.StartsWith('#') && p.Length > 1)
            {
                switch (N(p[1..]))
                {
                    case "tengo": case "mio": case "mios": tengo = true; break;
                    case "fab": case "fabricar": case "fabrico": fab = true; break;
                    case "fav": case "favoritos": case "favorito": fav = true; break;
                    case "bazar": case "vende": case "tp": bazar = true; break;
                    default: raros.Add(p); break;
                }
            }
            else resto.Add(p);
        }
        return new FiltrosBusqueda(string.Join(' ', resto), rareza, tipo, min, max, tengo, fab, fav, bazar, raros);
    }

    /// <summary>Los filtros que entendió, en palabras (para decirlo en el recuento de resultados).</summary>
    public string Resumen()
    {
        var p = new List<string>();
        if (Rareza is not null) p.Add(Interfaz.Textos.Rarezas[Rareza].nombre.ToLowerInvariant());
        if (Tipo is not null) p.Add(Tipo.ToLowerInvariant());
        if (NivelMin is int a && NivelMax is int b) p.Add(a == b ? $"nivel {a}" : $"nivel {a}-{b}");
        else if (NivelMin is int c) p.Add($"nivel {c}+");
        else if (NivelMax is int d) p.Add($"hasta nivel {d}");
        if (Tengo) p.Add("lo que tengo");
        if (Fabricar) p.Add("lo que puedo fabricar");
        if (Favoritos) p.Add("favoritos");
        if (Bazar) p.Add("se vende en el Bazar");
        return string.Join(", ", p);
    }
}
