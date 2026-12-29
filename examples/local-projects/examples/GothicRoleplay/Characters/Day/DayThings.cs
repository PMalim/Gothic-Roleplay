namespace GothicRoleplay.Characters.Day;

/// <summary>An object of the world the character can use.</summary>
/// <param name="Items">What it needs to have; it gets it by itself.</param>
public sealed record DayObject(string Name, params string[] Items)
{
    /// <summary>Translated when read, because the list is made once and the language may be loaded later.</summary>
    public string Name { get => Tr(field); init; } = Name;
}

/// <summary>What a character can use in a routine: objects of the game, poses and moves with readable names.</summary>
public static class DayThings
{
    /// <summary>Beginning of the name of an MDS model → object.</summary>
    public static IReadOnlyDictionary<string, DayObject> Objects { get; } = new Dictionary<string, DayObject>(StringComparer.OrdinalIgnoreCase)
    {
        ["BARBQ"] = new("Roasting spit"),
        ["BAUMSAEGE"] = new("Wood saw", "ITMI_SAW"),
        ["BEDHIGH"] = new("Bed"),
        ["BENCH"] = new("Bench"),
        ["BOOK"] = new("Lectern with a book"),
        ["BSANVIL"] = new("Anvil", "ITMISWORDRAWHOT"),
        ["BSCOOL"] = new("Smith's bucket", "ITMISWORDBLADEHOT"),
        ["BSFIRE"] = new("Forge", "ITMISWORDRAW"),
        ["BSSHARP"] = new("Grindstone", "ITMISWORDBLADE"),
        ["CAULDRON"] = new("Cauldron", "ITMI_SCOOP"),
        ["CHAIR"] = new("Chair"),
        ["HERB"] = new("Herb mortar table", "ITMI_STOMPER"),
        ["INNOS"] = new("Shrine of Innos"),
        ["LAB"] = new("Alchemy table", "ITMI_FLASK"),
        ["ORE"] = new("Lump of ore"),
        ["PAN"] = new("Pan", "ITFOMUTTONRAW"),
        ["REPAIR"] = new("Wall to repair", "ITMI_HAMMER"),
        ["RMAKER"] = new("Rune table"),
        ["SMOKE"] = new("Water pipe"),
        ["STOVE"] = new("Stove", "ITFOMUTTONRAW"),
        ["THRONE"] = new("Armchair"),
    };

    public const string Standing = "S_LGUARD";
    public const string Sitting = "S_SIT";
    public const string Sleeping = "S_SLEEPGROUND";
    public const string Praying = "S_PRAY";

    public static IReadOnlyDictionary<string, string> Poses { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [Standing] = Tr("Stands at ease"),
        ["S_HGUARD"] = Tr("Stands guard"),
        [Sitting] = Tr("Sits on the ground"),
        [Sleeping] = Tr("Sleeps on the ground"),
        [Praying] = Tr("Kneels and prays"),
        ["S_WASH"] = Tr("Works with the hands at a counter"),
        ["S_PEE"] = Tr("Relieves himself"),
    };

    public static IReadOnlyDictionary<string, string> Animations { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["T_PLUNDER"] = Tr("Bends down and picks"),
        ["T_DIALOGGESTURE_01"] = Tr("Gestures (1)"),
        ["T_DIALOGGESTURE_05"] = Tr("Gestures (5)"),
        ["T_DIALOGGESTURE_09"] = Tr("Gestures (9)"),
        ["T_DIALOGGESTURE_11"] = Tr("Gestures (11)"),
        ["T_YES"] = Tr("Nods"),
        ["T_NO"] = Tr("Shakes the head"),
        ["T_DONTKNOW"] = Tr("Shrugs"),
        ["T_FORGETIT"] = Tr("Waves a hand"),
        ["T_1HSFREE"] = Tr("Practises sword cuts"),
        ["T_DANCE_01"] = Tr("Dances (1)"),
        ["T_DANCE_02"] = Tr("Dances (2)"),
        ["T_DANCE_03"] = Tr("Dances (3)"),
        ["T_DANCE_04"] = Tr("Dances (4)"),
        ["T_SEARCH"] = Tr("Looks around"),
        ["T_GREETNOV"] = Tr("Bows"),
        ["R_SCRATCHHEAD"] = Tr("Scratches the head"),
    };

    private static readonly HashSet<string> RestingObjects = new(["BEDHIGH", "BENCH", "CHAIR", "THRONE", "SMOKE", "INNOS"], StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> RestingExits = new([ExitOf(Sitting), ExitOf(Sleeping), ExitOf(Praying)], StringComparer.OrdinalIgnoreCase);

    /// <summary>Sits, lies or kneels. Getting up only to greet somebody would be odd.</summary>
    /// <param name="mob">The object in use.</param>
    /// <param name="exit">The animation that leaves its pose.</param>
    public static bool IsResting(string? mob, string? exit) =>
        (mob is not null && RestingObjects.Contains(mob)) || (exit is not null && RestingExits.Contains(exit));

    /// <summary>S_SIT → T_SIT_2_STAND.</summary>
    public static string ExitOf(string pose) => $"T_{pose[2..].ToUpperInvariant()}_2_STAND";

    public static bool IsPose(string animation) => animation.StartsWith("S_", StringComparison.OrdinalIgnoreCase);

    /// <summary>E.g. "Stove"; an unknown one keeps its name from the game.</summary>
    public static string NameOf(string thing) =>
        Objects.GetValueOrDefault(thing)?.Name ?? Poses.GetValueOrDefault(thing) ?? Animations.GetValueOrDefault(thing) ?? thing;

    /// <summary>What the step needs in the inventory.</summary>
    public static IEnumerable<string> ItemsFor(DayStep step) =>
        step.Item is { } item ? [item] : step.Mob is { } mob ? Objects.GetValueOrDefault(mob)?.Items ?? [] : [];
}
