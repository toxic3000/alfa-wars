namespace AlfaWars.Datos;

/// <summary>
/// Todo lo que se puede hacer cada día o cada semana y que la API marca como hecho (jefes del mundo, cofres de mapa,
/// rutas de mazmorra y encuentros de incursión), con su nombre en español. La API solo dice lo hecho; con esto se ve lo que falta.
/// Los nombres de mapa salen de la API en español; los que no tienen traducción oficial se dejan como en el juego.
/// </summary>
public static class Diarios
{
    public static readonly (string id, string nombre)[] Jefes =
    {
        ("admiral_taidha_covington", "Almirante Taidha Covington"),
        ("claw_of_jormag", "Garra de Jormag"),
        ("drakkar", "Drakkar"),
        ("fire_elemental", "Elemental de fuego"),
        ("great_jungle_wurm", "Gran sierpe de la selva"),
        ("inquest_golem_mark_ii", "Gólem de la Inquisa serie II"),
        ("karka_queen", "Reina karka"),
        ("megadestroyer", "Megadestructor"),
        ("mists_and_monsters_titans", "De Niebla y monstruos (titanes)"),
        ("modniir_ulgoth", "Ulgoth modniir"),
        ("shadow_behemoth", "Behemot de las sombras"),
        ("svanir_shaman_chief", "Jefe chamán svanir"),
        ("tequatl_the_sunless", "Tequatl el Sombrío"),
        ("the_shatterer", "El Asolador"),
        ("triple_trouble_wurm", "Problema x3"),
    };

    /// <summary>Cofres «A elección del héroe» de los metaeventos (uno al día por mapa).</summary>
    public static readonly (string id, string nombre)[] Cofres =
    {
        ("verdant_brink_heros_choice_chest", "Umbral Verdeante"),
        ("auric_basin_heros_choice_chest", "Valle Áurico"),
        ("tangled_depths_heros_choice_chest", "Profundidades Enredadas"),
        ("dragons_stand_heros_choice_chest", "Defensa del Dragón"),
        ("crystal_oasis_heros_choice_chest", "Oasis de Cristal"),
        ("elon_riverlands_heros_choice_chest", "La Ribera del Elon"),
        ("the_desolation_heros_choice_chest", "La Desolación"),
        ("domain_of_vabbi_heros_choice_chest", "Dominio de Vabbi"),
        ("seitung_province_heros_choice_chest", "Provincia de Seitung"),
        ("new_kaineng_city_heros_choice_chest", "Ciudad de Nueva Kaineng"),
        ("echovald_wilds_heros_choice_chest", "Las Selvas de Echovald"),
        ("dragons_end_heros_choice_chest", "Muerte del Dragón"),
        ("gyala_delve_heros_choice_chest", "Hondonada de Gyala"),
        ("skywatch_archipelago_heros_choice_chest", "Archipiélago Vistacielo"),
        ("amnytas_heros_choice_chest", "Amnytas"),
        ("inner_nayos_heros_choice_chest", "Zona interior de Nayos"),
        ("convergence_heros_choice_chest", "Convergencias"),
        ("citadel_of_zakiros_heros_choice_chest", "Ciudadela de Zakiros"),
        ("wild_island_heros_choice_chest", "Wild Island"),
    };

    /// <summary>Mazmorras y sus rutas (la de historia y las explorables, por el nombre con que se conocen en el juego).</summary>
    public static readonly (string nombre, (string id, string nombre)[] rutas)[] Mazmorras =
    {
        ("Catacumbas Ascalonianas", new[] { ("ac_story", "Historia"), ("hodgins", "Hodgins"), ("detha", "Detha"), ("tzark", "Tzark") }),
        ("Mansión de Caudecus", new[] { ("cm_story", "Historia"), ("asura", "Asura"), ("seraph", "Serafín"), ("butler", "Mayordomo") }),
        ("Enramada Crepuscular", new[] { ("ta_story", "Historia"), ("leurent", "Leurent"), ("vevina", "Vevina"), ("aetherpath", "Senda etérea") }),
        ("Abrazo del Pesar", new[] { ("se_story", "Historia"), ("fergg", "Fergg"), ("rasalov", "Rasalov"), ("koptev", "Koptev") }),
        ("Ciudadela de la Llama", new[] { ("cof_story", "Historia"), ("ferrah", "Ferrah"), ("magg", "Magg"), ("rhiannon", "Rhiannon") }),
        ("Honor de las Olas", new[] { ("hotw_story", "Historia"), ("butcher", "Carnicero"), ("plunderer", "Saqueador"), ("zealot", "Fanático") }),
        ("Crisol de la Eternidad", new[] { ("coe_story", "Historia"), ("submarine", "Submarino"), ("teleporter", "Teletransportador"), ("front_door", "Puerta principal") }),
        ("Ruinas de la Ciudad de Arah", new[] { ("arah_story", "Historia"), ("jotun", "Jotun"), ("mursaat", "Mursaat"), ("forgotten", "Olvidados"), ("seer", "Vidente") }),
    };

    /// <summary>
    /// Incursiones por alas, como las organizan los grupos (y /v2/raids): cada ala con sus encuentros. Se reinician cada semana.
    /// 1.2: las alas 1 a 3 iban juntas como «Espesura Abandonada» (el mapa que las contiene).
    /// </summary>
    public static readonly (string nombre, (string id, string nombre)[] encuentros)[] Incursiones =
    {
        ("Ala 1 · Valle Espiritual", new[] { ("vale_guardian", "Guardián del Valle"), ("spirit_woods", "Bosque de los espíritus"), ("gorseval", "Gorseval"), ("sabetha", "Sabetha") }),
        ("Ala 2 · Paso de la Salvación", new[] { ("slothasor", "Slothasor"), ("bandit_trio", "Trío de bandidos"), ("matthias", "Matthias") }),
        ("Ala 3 · Fortaleza de los Fieles", new[] { ("escort", "Escolta"), ("keep_construct", "Constructo de la fortaleza"), ("twisted_castle", "Castillo retorcido"), ("xera", "Xera") }),
        ("Ala 4 · Bastión del Penitente", new[] { ("cairn", "Cairn"), ("mursaat_overseer", "Supervisor mursaat"), ("samarog", "Samarog"), ("deimos", "Deimos") }),
        ("Ala 5 · Sala de las Cadenas", new[] { ("soulless_horror", "Horror desalmado"), ("river_of_souls", "Río de almas"), ("statues_of_grenth", "Estatuas de Grenth"), ("voice_in_the_void", "Voz en el vacío") }),
        ("Ala 6 · Táctica del Forjador de Mitos", new[] { ("conjured_amalgamate", "Amalgama conjurada"), ("twin_largos", "Largos gemelos"), ("qadim", "Qadim") }),
        ("Ala 7 · La Llave de Ahdashim", new[] { ("gate", "Puerta"), ("adina", "Adina"), ("sabir", "Sabir"), ("qadim_the_peerless", "Qadim el Inigualable") }),
        ("Ala 8 · Monte Balrior", new[] { ("camp", "Campamento"), ("greer", "Greer"), ("decima", "Decima"), ("ura", "Ura") }),
    };

    /// <summary>
    /// ¿Está en la lista de hechos de la API? Lo guardado viene como «Admiral taidha covington» o «admiral_taidha_covington»:
    /// se compara sin mayúsculas ni guiones bajos.
    /// </summary>
    public static bool Hecho(IEnumerable<string> hechos, string id) => hechos.Any(h => Igual(h, id));

    private static bool Igual(string a, string b) => string.Equals(a.Replace('_', ' ').Trim(), b.Replace('_', ' ').Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>Lo hecho que no está en la lista (p. ej. un jefe nuevo): se enseña con el nombre de la API para no perderlo.</summary>
    public static IEnumerable<string> Desconocidos(IEnumerable<string> hechos, IEnumerable<string> ids) =>
        hechos.Where(h => !ids.Any(i => Igual(h, i)));

    /// <summary>1.2: lo que se gana en incursiones y lo que piden los grupos (kill proofs): moneda o objeto, id y nombre en el juego.</summary>
    public static readonly (bool moneda, int id, string nombre)[] RecompensasIncursion =
    {
        (true, 28, "Esquirla de magnetita"), (true, 39, "Cristal de Gaets"), (true, 77, "Cristal de Gaets (Janthir)"),
        (false, 77302, "Conocimiento legendario"), (false, 88485, "Adivinación legendaria"), (false, 94020, "Esencia de fractal inestable"),
    };

    /// <summary>La magnetita tiene un límite semanal (la API solo da cuánta tienes, no cuánta llevas esta semana).</summary>
    public const int LimiteMagnetitaSemana = 800;

    public static int TotalRutas => Mazmorras.Sum(m => m.rutas.Length);
    public static int TotalEncuentros => Incursiones.Sum(i => i.encuentros.Length);
}
