using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace AlfaWars.Api;

/// <summary>Lo que sabemos de la cuenta según la API oficial (se refresca cada minuto).</summary>
public sealed class DatosCuenta
{
    public string Cuenta { get; init; } = "";
    public HashSet<int> LogrosHechos { get; init; } = new();
    /// <summary>Id de logro → (pasos hechos, pasos totales) para los que están empezados.</summary>
    public Dictionary<int, (int hechos, int total)> AvanceLogros { get; init; } = new();
    /// <summary>Id de logro → índices de sus pasos (bits) ya hechos.</summary>
    public Dictionary<int, HashSet<int>> PasosHechos { get; init; } = new();
    /// <summary>Id de objeto → cantidad total (personajes, banco, materiales e inventario compartido).</summary>
    public Dictionary<int, int> Objetos { get; init; } = new();
    public DateTime Fecha { get; init; } = DateTime.Now;

    public int Cantidad(int objeto) => Objetos.TryGetValue(objeto, out var n) ? n : 0;
}

/// <summary>Cliente propio de https://api.guildwars2.com/v2. Solo lectura.</summary>
public sealed class ClienteGw2
{
    private static readonly HttpClient Http = new() { BaseAddress = new Uri("https://api.guildwars2.com/v2/"), Timeout = TimeSpan.FromSeconds(20) };

    /// <summary>Comprueba la clave y devuelve su nombre y permisos.</summary>
    public static async Task<(string nombre, string[] permisos)> Validar(string clave)
    {
        using var doc = await Pedir("tokeninfo", clave);
        var r = doc.RootElement;
        return (r.GetProperty("name").GetString() ?? "", r.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()!).ToArray());
    }

    public static async Task<DatosCuenta> Leer(string clave)
    {
        var (_, permisos) = await Validar(clave);
        using var cuenta = await Pedir("account", clave);

        var logros = new HashSet<int>();
        var avance = new Dictionary<int, (int, int)>();
        var pasosHechos = new Dictionary<int, HashSet<int>>();
        if (permisos.Contains("progression"))
        {
            using var doc = await Pedir("account/achievements", clave);
            foreach (var a in doc.RootElement.EnumerateArray())
            {
                int id = a.GetProperty("id").GetInt32();
                if (a.TryGetProperty("done", out var d) && d.GetBoolean()) logros.Add(id);
                int cur = a.TryGetProperty("current", out var c) ? c.GetInt32() : 0;
                int max = a.TryGetProperty("max", out var m) ? m.GetInt32() : 0;
                if (max > 0) avance[id] = (cur, max);
                if (a.TryGetProperty("bits", out var bs)) pasosHechos[id] = bs.EnumerateArray().Select(x => x.GetInt32()).ToHashSet();
            }
        }

        var objetos = new Dictionary<int, int>();
        if (permisos.Contains("inventories"))
        {
            foreach (var ruta in new[] { "account/bank", "account/materials", "account/inventory" })
            {
                using var doc = await Pedir(ruta, clave);
                Sumar(doc.RootElement, objetos);
            }
            if (permisos.Contains("characters"))
            {
                using var doc = await Pedir("characters?ids=all", clave);
                foreach (var pj in doc.RootElement.EnumerateArray())
                    if (pj.TryGetProperty("bags", out var bolsas))
                        foreach (var b in bolsas.EnumerateArray())
                            if (b.ValueKind == JsonValueKind.Object && b.TryGetProperty("inventory", out var inv))
                                Sumar(inv, objetos);
            }
        }

        return new DatosCuenta
        {
            Cuenta = cuenta.RootElement.GetProperty("name").GetString() ?? "",
            LogrosHechos = logros,
            AvanceLogros = avance,
            PasosHechos = pasosHechos,
            Objetos = objetos,
        };
    }

    private static void Sumar(JsonElement lista, Dictionary<int, int> objetos)
    {
        foreach (var o in lista.EnumerateArray())
        {
            if (o.ValueKind != JsonValueKind.Object) continue; // huecos vacíos vienen como null
            int id = o.GetProperty("id").GetInt32();
            int n = o.TryGetProperty("count", out var c) ? c.GetInt32() : 1;
            objetos[id] = objetos.GetValueOrDefault(id) + n;
        }
    }

    private static async Task<JsonDocument> Pedir(string ruta, string clave)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, ruta);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
        req.Headers.Add("X-Schema-Version", "2022-03-23T19:00:00.000Z");
        using var res = await Http.SendAsync(req);
        var cuerpo = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
        {
            string msg = cuerpo;
            try { msg = JsonDocument.Parse(cuerpo).RootElement.GetProperty("text").GetString() ?? cuerpo; } catch { }
            throw new InvalidOperationException($"API de GW2 ({(int)res.StatusCode}): {msg}");
        }
        return JsonDocument.Parse(cuerpo);
    }
}

/// <summary>Guarda la clave cifrada con la cuenta de Windows del usuario (DPAPI).</summary>
public static class AlmacenClave
{
    private static string Ruta => Path.Combine(Guias.Rutas.Datos, "clave.bin");

    public static string? Cargar()
    {
        try
        {
            var datos = System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(Ruta), null,
                System.Security.Cryptography.DataProtectionScope.CurrentUser);
            return System.Text.Encoding.UTF8.GetString(datos);
        }
        catch { return null; }
    }

    public static void Guardar(string? clave)
    {
        if (string.IsNullOrWhiteSpace(clave)) { File.Delete(Ruta); return; }
        File.WriteAllBytes(Ruta, System.Security.Cryptography.ProtectedData.Protect(
            System.Text.Encoding.UTF8.GetBytes(clave.Trim()), null,
            System.Security.Cryptography.DataProtectionScope.CurrentUser));
    }
}
