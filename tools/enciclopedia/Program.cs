// Descarga la enciclopedia completa y la deja en src/AlfaWars/contenido para que vaya dentro del instalador (3.4).
// Uso, desde la raíz: dotnet run --project tools/enciclopedia
var destino = Path.GetFullPath("src/AlfaWars/contenido/catalogo-es.json.gz");
if (!Directory.Exists(Path.GetDirectoryName(destino))) { Console.Error.WriteLine("Ejecútalo desde la raíz del repositorio"); return 1; }
var datos = Directory.CreateTempSubdirectory("alfawars-enciclopedia-").FullName;
Environment.SetEnvironmentVariable("ALFAWARS_DATOS", datos);
try
{
    var c = await AlfaWars.Datos.Catalogo.Descargar(new Progress<(string fase, double avance)>(_ => { }));
    Console.WriteLine($"{c.Objetos.Count} objetos, {c.Recetas.Count} recetas, {c.Logros.Count} logros");
    if (c.Objetos.Count < 70_000 || c.Logros.Count < 8_000) { Console.Error.WriteLine("Faltan datos: no se cambia la incluida"); return 1; }
    File.Copy(Path.Combine(datos, "catalogo-es.json.gz"), destino, true);
    File.SetLastWriteTime(destino, DateTime.Now);
    return 0;
}
finally { Directory.Delete(datos, true); }
