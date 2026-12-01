using System.Text.Json;

namespace AlfaWars.Personajes;

/// <summary>
/// 1.4: el código de build del juego ([&amp;D…]): lo que copias de una guía (Snow Crows, MetaBattle…) o de la ventana de plantillas.
/// Formato de la wiki (Chat link format → Build template): 0x0D, profesión, 3 × (especialización, elecciones de rasgos en 2 bits),
/// 10 × paleta de habilidad (2 bytes; tierra y agua alternos), 16 bytes de mascotas (guardabosques) o leyendas (retornado) y, desde
/// 2023, las armas y las variantes de habilidad. El código no lleva el equipo ni los atributos.
/// </summary>
public sealed record CodigoBuild(int Profesion, (int spec, int[] elecciones)[] Especializaciones, int[] Paleta, int[] Mascotas, int[] Leyendas, int[] Armas)
{
    /// <summary>Paleta terrestre: curación, 3 utilidades, élite (0 = vacío).</summary>
    public int[] PaletaTierra => new[] { Paleta[0], Paleta[2], Paleta[4], Paleta[6], Paleta[8] };

    public static readonly IReadOnlyDictionary<int, string> TiposArma = new Dictionary<int, string>
    {
        [5] = "Hacha", [35] = "Arco largo", [47] = "Daga", [49] = "Foco", [50] = "Mandoble", [51] = "Martillo", [53] = "Maza", [54] = "Pistola",
        [85] = "Rifle", [86] = "Cetro", [87] = "Escudo", [89] = "Báculo", [90] = "Espada", [102] = "Antorcha", [103] = "Cuerno de guerra",
        [107] = "Arco corto", [265] = "Lanza",
    };

    /// <summary>Lee un código («[&amp;D…]», con o sin corchetes). Null si no es un código de build válido.</summary>
    public static CodigoBuild? Leer(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        // Puede venir con más texto o con otros enlaces delante (un objeto, un punto de ruta): vale el primero que es una build
        var candidatos = new List<string>();
        var t = texto.Trim();
        for (int i = t.IndexOf("[&", StringComparison.Ordinal); i >= 0; i = t.IndexOf("[&", i + 2, StringComparison.Ordinal))
        {
            int f = t.IndexOf(']', i);
            candidatos.Add(f > i ? t[(i + 2)..f] : t[(i + 2)..]);
        }
        if (candidatos.Count == 0) candidatos.Add(t);
        foreach (var c in candidatos)
            if (Bytes(c) is { } b && Leer(b) is { } r) return r;
        return null;
    }

    private static byte[]? Bytes(string base64)
    {
        var t = base64.Trim();
        if (t.Length % 4 != 0) t = t.PadRight(t.Length + 4 - t.Length % 4, '=');   // sin relleno también vale
        try { return Convert.FromBase64String(t); } catch (FormatException) { return null; }
    }

    private static CodigoBuild? Leer(byte[] b)
    {
        if (b.Length < 44 || b[0] != 0x0D || b[1] is < 1 or > 9) return null;
        var specs = new (int, int[])[3];
        for (int s = 0; s < 3; s++)
        {
            int e = b[2 + s * 2];
            specs[s] = (e, new[] { e == 0 ? 0 : b[3 + s * 2] & 3, (b[3 + s * 2] >> 2) & 3, (b[3 + s * 2] >> 4) & 3 });
        }
        var paleta = Enumerable.Range(0, 10).Select(k => b[8 + k * 2] | (b[9 + k * 2] << 8)).ToArray();
        int[] mascotas = Array.Empty<int>(), leyendas = Array.Empty<int>();
        if (b[1] == 4) mascotas = new[] { (int)b[28], b[29], b[30], b[31] };
        if (b[1] == 9) leyendas = new[] { (int)b[28], b[29], b[30], b[31] };
        var armas = new List<int>();
        if (b.Length > 44)
        {
            int n = b[44];
            for (int k = 0; k < n && 45 + k * 2 + 1 < b.Length; k++) armas.Add(b[45 + k * 2] | (b[46 + k * 2] << 8));
        }
        return new CodigoBuild(b[1], specs, paleta, mascotas, leyendas, armas.ToArray());
    }

    /// <summary>Escribe el código (sin variantes de habilidad): lo que se pega en el chat o en la ventana de plantillas del juego.</summary>
    public string Escribir()
    {
        var b = new List<byte> { 0x0D, (byte)Profesion };
        foreach (var (spec, el) in Especializaciones.Concat(Enumerable.Repeat((0, new[] { 0, 0, 0 }), 3)).Take(3))
        {
            b.Add((byte)spec);
            b.Add((byte)((el.ElementAtOrDefault(0) & 3) | ((el.ElementAtOrDefault(1) & 3) << 2) | ((el.ElementAtOrDefault(2) & 3) << 4)));
        }
        foreach (var p in Paleta.Concat(Enumerable.Repeat(0, 10)).Take(10)) { b.Add((byte)(p & 0xFF)); b.Add((byte)(p >> 8)); }
        var extra = new byte[16];
        var datos = Profesion == 4 ? Mascotas : Profesion == 9 ? Leyendas : Array.Empty<int>();
        for (int k = 0; k < Math.Min(4, datos.Length); k++) extra[k] = (byte)datos[k];
        b.AddRange(extra);
        b.Add((byte)Armas.Length);
        foreach (var a in Armas) { b.Add((byte)(a & 0xFF)); b.Add((byte)(a >> 8)); }
        b.Add(0);   // sin variantes de habilidad
        return "[&" + Convert.ToBase64String(b.ToArray()) + "]";
    }
}

/// <summary>Una build en ids de la API (especialización y sus 3 rasgos mayores, curación/utilidades/élite, leyendas, mascotas).</summary>
/// <summary>
/// SinLeer: huecos de la guía con una habilidad que los datos del juego no conocen (se avisa en vez de darlos por iguales).
/// Agua: habilidades, leyendas y mascotas bajo el agua (solo para escribir el código; no se comparan).
/// </summary>
public sealed record BuildIds(string Profesion, List<(int spec, int[] rasgos)> Especializaciones, int?[] Habilidades, int[] Leyendas, int[] Mascotas)
{
    public int SinLeer { get; init; }
    public int?[]? HabilidadesAgua { get; init; }
    public int[]? LeyendasAgua { get; init; }
    public int[]? MascotasAgua { get; init; }
}

/// <summary>Los datos del juego que hacen falta para traducir un código a ids y al revés (de la API, guardados en el PC).</summary>
public sealed class DatosBuild
{
    /// <summary>Profesión (nombre de la API) → código del juego y paleta → habilidad.</summary>
    public Dictionary<string, (int codigo, Dictionary<int, int> paleta)> Profesiones { get; } = new();
    /// <summary>Especialización → sus 9 rasgos mayores (3 por nivel: arriba, medio, abajo).</summary>
    public Dictionary<int, int[]> Rasgos { get; } = new();

    public string? ProfesionDe(int codigo) => Profesiones.FirstOrDefault(p => p.Value.codigo == codigo).Key;

    /// <summary>
    /// Del código a ids de la API. Null si los datos del juego no conocen alguna de sus especializaciones (desactualizados o a medias):
    /// así nunca se dan por iguales unos rasgos que no se pudieron leer.
    /// </summary>
    public BuildIds? Resolver(CodigoBuild c)
    {
        if (ProfesionDe(c.Profesion) is not { } prof) return null;
        var paleta = Profesiones[prof].paleta;
        if (c.Especializaciones.Any(e => e.spec > 0 && Rasgos.GetValueOrDefault(e.spec) is not { Length: 9 })) return null;
        var specs = c.Especializaciones.Where(e => e.spec > 0).Select(e =>
        {
            var mayores = Rasgos[e.spec];
            var r = Enumerable.Range(0, 3).Select(n => e.elecciones[n] is >= 1 and <= 3 ? mayores[n * 3 + e.elecciones[n] - 1] : 0).ToArray();
            return (e.spec, r);
        }).ToList();
        var habs = c.PaletaTierra.Select(p => p != 0 && paleta.TryGetValue(p, out var h) ? h : (int?)null).ToArray();
        // Las del retornado salen de sus leyendas: que no estén en la paleta no es un fallo
        int sinLeer = c.Profesion == 9 ? 0 : c.PaletaTierra.Count(p => p != 0 && !paleta.ContainsKey(p));
        return new BuildIds(prof, specs, habs, c.Leyendas.Take(2).Where(l => l > 0).ToArray(), c.Mascotas.Take(2).Where(m => m > 0).ToArray()) { SinLeer = sinLeer };
    }

    /// <summary>
    /// De ids de la API al código (para copiar tu build y pegarla en el juego). Null si falta algún dato (un rasgo o una habilidad que
    /// los datos del juego no conocen): mejor no copiar nada que un código que deja la build a medias.
    /// </summary>
    public CodigoBuild? Codificar(BuildIds b)
    {
        if (!Profesiones.TryGetValue(b.Profesion, out var p)) return null;
        var inversa = p.paleta.GroupBy(x => x.Value).ToDictionary(g => g.Key, g => g.First().Key);
        var specs = new List<(int, int[])>();
        foreach (var e in b.Especializaciones)
        {
            if (Rasgos.GetValueOrDefault(e.spec) is not { Length: 9 } mayores) return null;
            var el = new int[3];
            for (int n = 0; n < 3; n++)
            {
                int r = e.rasgos.ElementAtOrDefault(n);
                if (r == 0) continue;
                int i = Array.IndexOf(mayores, r);
                if (i < 0) return null;
                el[n] = i % 3 + 1;
            }
            specs.Add((e.spec, el));
        }
        bool retornado = b.Profesion == "Revenant";   // sus habilidades las pone la leyenda
        int Paleta(int? h)
        {
            if (h is not int x) return 0;
            if (inversa.TryGetValue(x, out var pal)) return pal;
            return retornado ? 0 : -1;
        }
        var paleta = new int[10];
        for (int k = 0; k < 5; k++)
        {
            int t = Paleta(b.Habilidades.ElementAtOrDefault(k)), a = Paleta(b.HabilidadesAgua?.ElementAtOrDefault(k));
            if (t < 0) return null;
            paleta[k * 2] = t;
            paleta[k * 2 + 1] = Math.Max(0, a);   // bajo el agua: si no se conoce, vacío (no se compara)
        }
        static int[] Cuatro(int[] tierra, int[]? agua) => tierra.Take(2).Concat(Enumerable.Repeat(0, 2)).Take(2).Concat((agua ?? Array.Empty<int>()).Take(2).Concat(Enumerable.Repeat(0, 2)).Take(2)).ToArray();
        return new CodigoBuild(p.codigo, specs.ToArray(), paleta, Cuatro(b.Mascotas, b.MascotasAgua), Cuatro(b.Leyendas, b.LeyendasAgua), Array.Empty<int>());
    }

    internal void CargarProfesion(JsonElement e)
    {
        var paleta = new Dictionary<int, int>();
        if (e.TryGetProperty("skills_by_palette", out var sp))
            foreach (var par in sp.EnumerateArray()) paleta[par[0].GetInt32()] = par[1].GetInt32();
        Profesiones[e.GetProperty("id").GetString() ?? ""] = (e.GetProperty("code").GetInt32(), paleta);
    }

    internal void CargarEspecializacion(JsonElement e)
    {
        if (e.TryGetProperty("major_traits", out var m)) Rasgos[e.GetProperty("id").GetInt32()] = m.EnumerateArray().Select(x => x.GetInt32()).ToArray();
    }
}

/// <summary>Lo que cambia de tu build a la de la guía, en frases cortas.</summary>
public static class CompararBuild
{
    public static List<string> Diferencias(BuildIds guia, BuildIds mia, Func<string, int, string> nombre)
    {
        var r = new List<string>();
        if (guia.Profesion != mia.Profesion) { r.Add($"Esta build es de {AlfaWars.Interfaz.Textos.Profesion(guia.Profesion)} y tu personaje es {AlfaWars.Interfaz.Textos.Profesion(mia.Profesion)}."); return r; }
        var sobran = new Queue<int>(mia.Especializaciones.Select(e => e.spec).Where(s => guia.Especializaciones.All(g => g.spec != s)));
        foreach (var (spec, rasgos) in guia.Especializaciones)
        {
            var mio = mia.Especializaciones.FirstOrDefault(e => e.spec == spec);
            if (mio.rasgos is null)
            {
                r.Add($"Pon la especialización «{nombre("specializations", spec)}»" + (sobran.TryDequeue(out var sobra) ? $" en vez de «{nombre("specializations", sobra)}»." : "."));
                continue;
            }
            for (int n = 0; n < 3; n++)
            {
                int quiere = rasgos.ElementAtOrDefault(n), tiene = mio.rasgos.ElementAtOrDefault(n);
                if (quiere > 0 && quiere != tiene)
                    r.Add($"En «{nombre("specializations", spec)}», elige «{nombre("traits", quiere)}»" + (tiene > 0 ? $" (llevas «{nombre("traits", tiene)}»)." : "."));
            }
        }
        string[] hueco = { "Curación", "Utilidad", "Utilidad", "Utilidad", "Élite" };
        foreach (int k in new[] { 0, 4 })
            if (guia.Habilidades.ElementAtOrDefault(k) is int q && q != mia.Habilidades.ElementAtOrDefault(k))
                r.Add($"{hueco[k]}: «{nombre("skills", q)}»" + (mia.Habilidades.ElementAtOrDefault(k) is int t ? $" (llevas «{nombre("skills", t)}»)." : "."));
        // Las utilidades, sin importar el orden
        var quiereU = guia.Habilidades.Skip(1).Take(3).OfType<int>().ToList();
        var tieneU = mia.Habilidades.Skip(1).Take(3).OfType<int>().ToList();
        var faltan = quiereU.Except(tieneU).ToList();
        var sobranU = tieneU.Except(quiereU).ToList();
        for (int k = 0; k < faltan.Count; k++)
            r.Add($"Utilidad: pon «{nombre("skills", faltan[k])}»" + (k < sobranU.Count ? $" en vez de «{nombre("skills", sobranU[k])}»." : "."));
        if (guia.SinLeer > 0)
            r.Add($"⚠ {(guia.SinLeer == 1 ? "1 habilidad de la guía no se pudo leer" : $"{guia.SinLeer} habilidades de la guía no se pudieron leer")} (los datos del juego no la conocen: quizá es nueva). Compárala a mano.");
        // (un hueco vacío es 0: no cuenta)
        int[] Ley(BuildIds x) => x.Leyendas.Where(l => l > 0).OrderBy(l => l).ToArray();
        int[] Mas(BuildIds x) => x.Mascotas.Where(m => m > 0).OrderBy(m => m).ToArray();
        if (Ley(guia).Length > 0 && !Ley(guia).SequenceEqual(Ley(mia)))
            r.Add("Leyendas: " + string.Join(" y ", Ley(guia).Select(l => $"«{nombre("legends", l)}»")) + (Ley(mia).Length > 0 ? $" (llevas {string.Join(" y ", Ley(mia).Select(l => $"«{nombre("legends", l)}»"))})." : "."));
        if (Mas(guia).Length > 0 && !Mas(guia).SequenceEqual(Mas(mia)))
            r.Add("Mascotas: " + string.Join(" y ", Mas(guia).Select(m => $"«{nombre("pets", m)}»")) + (Mas(mia).Length > 0 ? $" (llevas {string.Join(" y ", Mas(mia).Select(m => $"«{nombre("pets", m)}»"))})." : "."));
        return r;
    }
}
