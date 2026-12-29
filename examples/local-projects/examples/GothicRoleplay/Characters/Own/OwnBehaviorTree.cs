namespace GothicRoleplay.Characters.Own;

/// <summary>Turns "when → what, step by step" into tree nodes.</summary>
public static class OwnBehaviorTree
{
    private const double DefaultEvery = 60;
    private const double CentimetersInMeter = 100;

    public static NodeDefinition Build(string name, BehaviorBody body)
    {
        NodeDefinition[] steps = [.. body.Do!.Select(Step)];
        NodeDefinition work = steps.Length == 1 ? steps[0] : NodeDefinition.Create("Sequence", Tr("one after another"), null, steps);
        if (body.When?.Chance is { } chance)
        {
            work = NodeDefinition.Create("Chance", null, new { p = chance / 100 }, work);
        }

        // A fight or an escape with a pause would leave the character standing in the middle of it.
        double every = body.Every ?? (body.Do!.Exists(step => step.Fight is not null || step.Flee is not null) ? 0 : DefaultEvery);
        if (every > 0)
        {
            work = NodeDefinition.Create("Cooldown", null, new { seconds = every }, work);
        }

        // Without a pause the conditions are watched all the time, so a fight ends together with its reason.
        return NodeDefinition.Create("Sequence", name, new { abort = every > 0 ? "None" : "Self" }, [.. Conditions(body.When), work]);
    }

    private static IEnumerable<NodeDefinition> Conditions(BehaviorWhen? when)
    {
        if (when is null)
        {
            yield break;
        }

        if (when.Enemy is { } sees)
        {
            yield return Compare(sees ? Tr("sees an enemy") : Tr("sees no enemy"), "enemy", sees ? "exists" : "missing");
        }

        if (when.Attacked is { } isAttacked)
        {
            yield return Compare(isAttacked ? Tr("hit") : Tr("nobody hits him"), "attacker", isAttacked ? "exists" : "missing");
        }

        if (when.HealthBelow is { } percent)
        {
            yield return Compare(Tr("wounded"), "health", "<", percent / 100);
        }

        if (when.Uses is { } thing)
        {
            yield return Compare(Tr("uses it"), "activity", "==", thing);
        }

        if (when.Hours is [var from, var to])
        {
            yield return Hours(Schedule.ParseMinutes(from) % 1440, Schedule.ParseMinutes(to) % 1440);
        }

        if (when.PlayerWithin is { } meters)
        {
            yield return Compare(Tr("player nearby"), "player.distance", "<=", meters * CentimetersInMeter);
        }

        if (when.PlayerArmed is { } isArmed)
        {
            yield return Compare(isArmed ? Tr("player with a weapon") : Tr("player without a weapon"), "player.armed", "==", isArmed);
        }

        if (when.Attitude is { } attitude)
        {
            yield return Compare(Tr("attitude to the player"), "player.attitude", "==", attitude.ToString().ToLowerInvariant());
        }
    }

    private static NodeDefinition Hours(int from, int to)
    {
        NodeDefinition[] bounds =
        [
            Compare(Tr("after the start"), "global.minute", ">=", from),
            Compare(Tr("before the end"), "global.minute", "<", to),
        ];
        return NodeDefinition.Create(from <= to ? "Sequence" : "Selector", Tr("at this hour"), null, bounds);
    }

    private static NodeDefinition Step(BehaviorStep step) => step switch
    {
        { Say: { } lines } => NodeDefinition.Create("Say", null, new { lines, about = "player" }),
        { Animation: { } anim } => NodeDefinition.Create("Gesture", null, new { anim, seconds = 3 }),
        { Wait: { } seconds } => NodeDefinition.Create("Wait", null, new { seconds }),
        { LookAtPlayer: not null } => NodeDefinition.Create("Face", null, new { target = "player" }),
        { GoTo: { } place } => NodeDefinition.Create("MoveTo", null, new { target = "at:" + place, walk = true, timeout = 180 }),
        { Wander: { } meters } => NodeDefinition.Create("Wander", null, new { around = "here", radius = meters * CentimetersInMeter }),
        { UseItem: { } item } => NodeDefinition.Create("UseItem", null, new { item, seconds = 20 }),
        { CallHelp: not null } => NodeDefinition.Create("RaiseAlarm", null, new { about = "threat" }),
        { Fight: not null } => NodeDefinition.Create("Use", Tr("fights"), new { tree = "TREE_COMBAT_MELEE", with = new { target = "enemy" } }),
        { Flee: not null } => NodeDefinition.Create("Flee", null, new { from = "threat" }),
        { Sheathe: not null } => NodeDefinition.Create("Sheathe", null),
        { Tree: { } tree } => NodeDefinition.Create("Use", tree, new { tree }),
        _ => throw new InvalidDataException(Tr("empty step in 'do'")),
    };

    private static NodeDefinition Compare(string name, string key, string op) => NodeDefinition.Create("Compare", name, new { key, op });

    private static NodeDefinition Compare(string name, string key, string op, object value) => NodeDefinition.Create("Compare", name, new { key, op, value });
}
