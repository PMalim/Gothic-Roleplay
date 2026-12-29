namespace GothicRoleplay.Editor;

/// <summary>
/// Typed fields of all nodes from <see cref="NodeRegistry"/> (the registry has only a description). The tests
/// (tests/GothicRoleplay.Checks) make sure every type of the registry has an entry here and that field names agree with the
/// description.
/// </summary>
public static class EditorSchema
{
    private static ParamSpec Seconds(string name, string? fallback, string? hint = null, bool required = false) =>
        new(name, ParamKind.Number, fallback, hint ?? Tr("seconds"), required);

    public static readonly IReadOnlyDictionary<string, ParamSpec[]> Params = new Dictionary<string, ParamSpec[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["Sequence"] =
        [
            new("abort", ParamKind.Enum, "None", Tr("Self: conditions at the start are checked every tick"), Options: ["None", "Self"]),
            Seconds("resume", null, Tr("when interrupted, returns to its step if no more time than this has passed")),
        ],
        ["Selector"] = [new("abort", ParamKind.Enum, "None", Tr("LowerPriority: a higher branch interrupts a lower one"), Options: ["None", "LowerPriority"])],
        ["Parallel"] =
        [
            new("success", ParamKind.Enum, "All", Tr("when it succeeds"), Options: ["One", "All"]),
            new("failure", ParamKind.Enum, "One", Tr("when it fails"), Options: ["One", "All"]),
        ],
        ["RandomSelector"] = [],
        ["RandomSequence"] = [],
        ["WeightedRandom"] = [new("weights", ParamKind.Numbers, Tr("equal"), Tr("weights of the children, e.g. 3, 1, 1"))],
        ["Inverter"] = [],
        ["Succeeder"] = [],
        ["Failer"] = [],
        ["Repeat"] =
        [
            new("count", ParamKind.Int, "-1", Tr("how many times (-1 = endless)")),
            new("untilFailure", ParamKind.Bool, "false", Tr("ends at the first failure")),
        ],
        ["Retry"] = [new("attempts", ParamKind.Int, "3", Tr("how many tries"))],
        ["Cooldown"] = [Seconds("seconds", null, Tr("blocked after the end"), true), new("onlyAfterSuccess", ParamKind.Bool, "false", Tr("only after a success"))],
        ["TimeLimit"] = [Seconds("seconds", null, Tr("time limit"), true)],
        ["Chance"] = [new("p", ParamKind.Number, null, Tr("probability 0..1"), true)],
        ["Once"] = [],
        ["Guard"] = [new("if", ParamKind.Json, null, Tr("a condition node, e.g. {\"type\":\"Compare\",\"key\":\"enemy\"}"), true)],
        ["UtilitySelector"] =
        [
            Seconds("interval", "2", Tr("seconds between scorings")),
            new("margin", ParamKind.Number, "0.1", Tr("hysteresis: how much better a new option must be")),
        ],
        ["Option"] =
        [
            new("weight", ParamKind.Number, "1", Tr("score multiplier")),
            new("considerations", ParamKind.Considerations, null, Tr("a line = source [curve k=v]: need:hunger logistic threshold=0.6 slope=10")),
        ],
        ["Wait"] = [new("seconds", ParamKind.Range, null, Tr("seconds or a range 2-5"), true)],
        ["Compare"] =
        [
            new("key", ParamKind.Key, null, Tr("blackboard key (global. = world)"), true),
            new("op", ParamKind.Enum, "exists", Tr("comparison"), Options: ["exists", "missing", "==", "!=", "<", "<=", ">", ">="]),
            new("value", ParamKind.Value, null, Tr("a number, text or true/false")),
        ],
        ["SetValue"] = [new("key", ParamKind.Key, null, Tr("blackboard key"), true), new("value", ParamKind.Value, null, "puste = usuwa")],
        ["Log"] = [new("text", ParamKind.Text, null, Tr("entry in the server log"), true)],
        ["Succeed"] = [],
        ["Fail"] = [],

        ["MoveTo"] =
        [
            new("target", ParamKind.Target, null, Tr("where to"), true),
            new("distance", ParamKind.Number, "150", Tr("cm from the target")),
            new("walk", ParamKind.Bool, "false", Tr("walks instead of running")),
            new("route", ParamKind.Bool, "true", Tr("path along waypoints")),
            Seconds("timeout", "40"),
        ],
        ["Wander"] =
        [
            new("around", ParamKind.Target, "here", Tr("around what")),
            new("radius", ParamKind.Number, "600", Tr("radius in cm")),
            new("walk", ParamKind.Bool, "true", Tr("walks instead of running")),
            Seconds("timeout", "20"),
        ],
        ["Chase"] =
        [
            new("target", ParamKind.Target, "enemy", Tr("whom")),
            new("distance", ParamKind.Number, "$reach", Tr("cm (reach of a strike)")),
            new("walk", ParamKind.Bool, "false", Tr("walks instead of running")),
            Seconds("timeout", "8"),
        ],
        ["Flee"] =
        [
            new("from", ParamKind.Target, "threat", Tr("from whom")),
            new("distance", ParamKind.Number, "2500", Tr("how far in cm")),
            Seconds("timeout", "10"),
        ],
        ["Patrol"] =
        [
            new("kind", ParamKind.PlaceKind, "patrol", Tr("kind of patrol places")),
            new("walk", ParamKind.Bool, "true", Tr("walks instead of running")),
            Seconds("timeout", "40"),
        ],
        ["Face"] = [new("target", ParamKind.Target, null, Tr("towards what"), true)],
        ["InRange"] = [new("target", ParamKind.Target, "enemy", Tr("target")), new("distance", ParamKind.Number, "$reach", "cm")],
        ["Animate"] =
        [
            new("enter", ParamKind.Anim, null, Tr("start, e.g. T_STAND_2_SIT")),
            new("loop", ParamKind.Anim, null, Tr("loop, e.g. S_SIT")),
            new("exit", ParamKind.Anim, null, Tr("end, e.g. T_SIT_2_STAND")),
            new("seconds", ParamKind.Range, "10", Tr("time of the loop or a range")),
        ],
        ["Gesture"] = [new("anim", ParamKind.Anims, null, Tr("animation (a line = one of the random ones)"), true), Seconds("seconds", "2")],
        ["Say"] =
        [
            new("lines", ParamKind.Lines, null, "kwestie (losowa); {player} {target} {name}", true),
            Seconds("seconds", "4"),
            new("about", ParamKind.Key, "player", "o kim ({target})"),
        ],
        ["Greeting"] = [new("resting", ParamKind.Bool, "false", Tr("for those sitting and lying"))],
        ["Rescue"] = [],
        ["Company"] = [],
        ["UsePlace"] =
        [
            new("kind", ParamKind.PlaceKind, null, Tr("kind of place (or role / id)")),
            new("id", ParamKind.PlaceId, null, Tr("a certain place")),
            new("key", ParamKind.Key, "spot", Tr("key with the position of the slot")),
            new("within", ParamKind.Number, null, Tr("largest distance in cm")),
        ],
        ["Satisfy"] =
        [
            new("need", ParamKind.Need, null, Tr("need"), true),
            new("rate", ParamKind.Number, "0.05", Tr("decrease per second")),
            new("until", ParamKind.Number, "0.05", Tr("ends below this (-1 = never)")),
        ],
        ["UseMob"] =
        [
            new("scheme", ParamKind.Text, null, Tr("scheme of the object, e.g. BENCH"), true),
            new("state", ParamKind.Int, "1", Tr("state")),
            Seconds("timeout", "8"),
            new("seconds", ParamKind.Range, null, Tr("occupies the object for so many seconds; empty = only uses it")),
        ],
        ["UseItem"] =
        [
            new("item", ParamKind.Text, null, Tr("instance of the item, e.g. ITMI_RAKE, ITMI_BROOM"), true),
            new("state", ParamKind.Int, "1", Tr("state (1 = work in a loop)")),
            new("seconds", ParamKind.Range, "20", Tr("time of work or a range")),
        ],
        ["DrawWeapon"] = [new("mode", ParamKind.Enum, Tr("as the character has it"), Tr("way of fighting"), Options: ["Fists", "OneHandedSword", "TwoHandedSword", "Bow", "Crossbow"])],
        ["Sheathe"] = [],
        ["HoldGuard"] =
        [
            new("target", ParamKind.Target, "enemy", Tr("from whom")),
            Seconds("seconds", "1"),
            new("distance", ParamKind.Number, "350", Tr("in cm, ends further away")),
            new("reaction", ParamKind.Number, Tr("from the skill"), Tr("chance in % to avoid a strike in time")),
        ],
        ["StrikeTurn"] = [new("target", ParamKind.Target, "enemy", Tr("whom it strikes")), new("end", ParamKind.Bool, "false", Tr("gives the turn back"))],
        ["SkoloAttack"] = [new("target", ParamKind.Target, "enemy", Tr("whom"))],
        ["Attack"] = [new("target", ParamKind.Target, "enemy", Tr("whom")), new("swing", ParamKind.Enum, null, Tr("kind of strike"), Options: ["Forward", "Run", "Left", "Right"]), Seconds("timeout", "3")],
        ["RaiseAlarm"] = [new("about", ParamKind.Target, "threat", Tr("who is the threat"))],
        ["Hosted"] = [],

        ["Use"] =
        [
            new("tree", ParamKind.Tree, null, Tr("a tree from behaviors/trees"), true),
            new("with", ParamKind.With, null, Tr("parameters of the subtree: a line 'name = value'")),
        ],
    };

    /// <summary>The pseudo node "Use" (a subtree) is not in the registry: the builder expands it itself.</summary>
    public static string UseDescription => Tr("Inserts a named tree from behaviors/trees (a subtree, like a prefab).");

    /// <summary>The pseudo node "Routine": replaced by the routine from the sheet of the character.</summary>
    public static string RoutineDescription => Tr("Does what the character's routine says: hours, places and steps.");
}
