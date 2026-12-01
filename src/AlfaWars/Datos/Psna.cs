namespace AlfaWars.Datos;

/// <summary>
/// 1.3: los agentes de la red de suministros del Pacto (PSNA). Seis vendedores de karma que cambian de sitio cada día a las 08:00 UTC
/// siguiendo una rotación de 7 días. Datos de la wiki oficial (plantilla «Pact Supply Network Agent row», leída el 1-12-2026, GNU FDL):
/// el índice es ((ahora − 29-10-2015 08:00 UTC) en días) mod 7. Los nombres en español son los de la wiki en español.
/// </summary>
public static class Psna
{
    public sealed record Sitio(string Lugar, string Zona, int Punto)
    {
        /// <summary>El código de chat del punto ([&amp;B…=]) para pegarlo en el juego.</summary>
        public string Chat => Enlace(Punto);
    }

    public sealed record Agente(string Nombre, string Region, Sitio[] Sitios);

    private static readonly DateTime Origen = new(2015, 10, 29, 8, 0, 0, DateTimeKind.Utc);

    public static readonly Agente[] Agentes =
    {
        new("Mehem el Viajero", "Páramos de Maguuma", new Sitio[] {
            new("Oasis Azul", "Los Páramos Argentos", 1963), new("Taller de Reparaciones", "Cima Seca", 1940), new("Campamento Determinación", "Los Páramos Argentos", 1919),
            new("Puerto de Azarr", "Cima Seca", 1929), new("Refugio de Restauración", "Cima Seca", 1927), new("Campamento Determinación", "Los Páramos Argentos", 1919),
            new("Ciudad de Prosperidad", "Cima Seca", 1918) }),
        new("El Zorro", "Jungla de Maguuma", new Sitio[] {
            new("Protectores Serafines", "Selvas Brisbanas", 79), new("Breth Ayahusasca", "Monte Vorágine", 707), new("Capricho de Gallardo", "Monte Vorágine", 697),
            new("Mercado Mabon", "Bosque de Caledon", 314), new("Pantano Wychmire", "Bosque de Caledon", 844), new("Desider Atum", "Provincia de Métrica", 72),
            new("Puesto de Vigilapantano", "Pantano de las Centellas", 450) }),
        new("Especialista Yana", "Ruinas de Orr", new Sitio[] {
            new("Puerto de la Armada", "Estrechos de la Devastación", 1021), new("Muelles del Refugio", "Salto de Malchor", 667), new("Antorcha del Augur", "Ribera Maldita", 785),
            new("Fuerte Trinidad", "Estrechos de la Devastación", 750), new("Plaza del Triunfo", "Estrechos de la Devastación", 1234), new("Hondonadas de Deshechos", "Salto de Malchor", 680),
            new("Sombrabuena de Caer", "Ribera Maldita", 765) }),
        new("Lady Derwena", "Kryta", new Sitio[] {
            new("Bazar de Arroyo del Altar", "Valle de la Reina", 131), new("Islote Perlado", "Cala del Sol Austral", 1749), new("Fortaleza de la Vigilia", "Campos de Gendarran", 402),
            new("Campamento de Llanofango", "Costa Mareasangrienta", 45), new("Colinas Transporte", "Costa Mareasangrienta", 422), new("Garenhoff", "Colinas Kessex", 25),
            new("Punta Cimaescudo", "Interior Harathi", 166) }),
        new("Despina Katelyn", "Picosescalofriantes", new Sitio[] {
            new("Rocaguarida", "Paso de Lornar", 1629), new("Paso Dolyak", "Colinas del Caminante", 379), new("Balddistead", "Cataratas de Linarbórea", 578),
            new("Olas Talabaroop", "Estrecho de Gorjaescarcha", 645), new("Ascenso Descarriado", "Estrecho de Gorjaescarcha", 643), new("Barranco de Rampanieve", "Acantilados de Guaridadraga", 612),
            new("Mennerheim", "Cúmulos de Guaridanieve", 824) }),
        new("Verna Dejarregalos", "Ascalon", new Sitio[] {
            new("Sima del Buhonero", "Fronteras de Hierro", 487), new("Bastión de Halcón de Ébano", "Campos de la Ruina", 211), new("Hacienda Bovarin", "Meseta de Diessa", 272),
            new("Balda de Lanzagélida", "Colina del Corazón de Fuego", 545), new("Vísceras de Haymal", "Colina del Corazón de Fuego", 527), new("Triunfo del Charr", "Llanuras de Ashford", 387),
            new("Aldea Ferrusatos", "Estepas Crestafulgurante", 497) }),
    };

    /// <summary>El día de la rotación (0-6): cambia a las 08:00 UTC.</summary>
    public static int Dia(DateTime utc) => (int)(((long)Math.Floor((utc - Origen).TotalDays) % 7 + 7) % 7);

    /// <summary>Dónde está hoy cada agente.</summary>
    public static IEnumerable<(Agente agente, Sitio sitio)> Hoy(DateTime utc)
    {
        int d = Dia(utc);
        return Agentes.Select(a => (a, a.Sitios[d]));
    }

    /// <summary>Cuándo se mueven (las próximas 08:00 UTC).</summary>
    public static DateTime Cambio(DateTime utc)
    {
        var c = utc.Date.AddHours(8);
        return c > utc ? c : c.AddDays(1);
    }

    /// <summary>Código de chat de un punto de interés o de ruta: [&amp;B + base64(0x04, id en 4 bytes little-endian)].</summary>
    public static string Enlace(int punto)
    {
        var b = new byte[5];
        b[0] = 0x04;
        BitConverter.GetBytes(punto).CopyTo(b, 1);
        if (!BitConverter.IsLittleEndian) Array.Reverse(b, 1, 4);
        return "[&" + Convert.ToBase64String(b) + "]";
    }
}
