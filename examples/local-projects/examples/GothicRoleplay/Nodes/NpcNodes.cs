namespace GothicRoleplay.Nodes;

/// <summary>Nodes of NPCs available in JSON and the utility score sources of the gamemode.</summary>
public static class NpcNodes
{
    public static void Register(NodeRegistry r)
    {
        string Move = Tr("5. Movement"), Act = Tr("6. Activities"), Fight = Tr("7. Fight"), World = Tr("8. World");

        r.Add("MoveTo", Move, NodeArity.Leaf, Tr("Walks or runs to the target."),
            Tr("`target` (enemy, bb:key, global:alarm, home, at:id, here), `distance` cm (150), `walk` (false), `route` on the walk grid and outside of it along waypoints (true), `timeout` s (40)"),
            (a, _, _) => new MoveTo(Target(a, "target"), (float)a.Number("distance", 150), a.Bool("walk", false), a.Bool("route", true), a.Seconds("timeout", 40)));
        r.Add("Wander", Move, NodeArity.Leaf, Tr("A walk to a random point."), "`around` (here), `radius` cm (600), `walk` (true), `timeout` s (20)",
            (a, _, _) => new Wander(Target(a, "around", "here"), (float)a.Number("radius", 600), a.Bool("walk", true), a.Seconds("timeout", 20)));
        r.Add("Chase", Move, NodeArity.Leaf, Tr("Chases a character up to the distance of a strike."), "`target` (enemy), `distance` cm ($reach), `walk` (false), `timeout` s (8)",
            (a, _, _) => new Chase(Target(a, "target", "enemy"), (float)a.Number("distance", Reach(a)), a.Bool("walk", false), a.Seconds("timeout", 8)));
        r.Add("Flee", Move, NodeArity.Leaf, Tr("Runs away from the target."), "`from` (threat), `distance` cm (2500), `timeout` s (10)",
            (a, _, _) => new Flee(Target(a, "from", "threat"), (float)a.Number("distance", 2500), a.Seconds("timeout", 10)));
        r.Add("Patrol", Move, NodeArity.Leaf, Tr("The next patrol point of the given kind."), "`kind` (patrol), `walk` (true), `timeout` s (40)",
            (a, _, _) => new Patrol(a.Text("kind", "patrol"), a.Bool("walk", true), a.Seconds("timeout", 40)));
        r.Add("Face", Move, NodeArity.Leaf, Tr("Turns towards the target."), "`target`", (a, _, _) => new Face(Target(a, "target")));
        r.Add("InRange", Move, NodeArity.Leaf, Tr("Condition: the target is closer than `distance`."), "`target`, `distance` cm ($reach)",
            (a, _, _) => new InRange(Target(a, "target", "enemy"), (float)a.Number("distance", Reach(a))));

        r.Add("Animate", Act, NodeArity.Leaf, Tr("A pose: animation of the start, a loop for some time, the end."), Tr("`enter`, `loop`, `exit` (animation names), `seconds` a number or [min, max] (10)"),
            (a, _, _) =>
            {
                string? enter = a.OptionalText("enter"), loop = a.OptionalText("loop"), exit = a.OptionalText("exit");
                if (enter is null && loop is null) throw a.Error(Tr("give 'enter' or 'loop'."));
                var (min, max) = a.SecondsRange("seconds", (10, 10));
                return new Animate(enter, loop, exit, min, max);
            });
        r.Add("Gesture", Act, NodeArity.Leaf, Tr("A single animation (random from the list)."), Tr("`anim` text or a list, `seconds` (2)"),
            (a, _, _) => new Gesture(a.TextList("anim"), a.Seconds("seconds", 2)));
        r.Add("Say", Act, NodeArity.Leaf, Tr("Words above the head; {player}, {target}, {name}."), Tr("`lines` text or a list, `seconds` (4), `about` the key of a character ({player})"),
            (a, _, _) => new Say(a.TextList("lines"), a.Seconds("seconds", 4), a.OptionalText("about")));
        r.Add("Greeting", Act, NodeArity.One, Tr("Greets a player the character likes and has not seen for long (settings.json, greetings). The player is in the key `greeted`."), Tr("`resting` (false): for those sitting and lying"),
            (a, c, _) => new Greeting(null, c[0], a.Bool("resting", false)));
        r.Add("Rescue", Act, NodeArity.One, Tr("Helps an unconscious player the character likes (settings.json, rescue). The player is in the key `patient`, the place in `patient.place`; when the child succeeds, the player gets up."), "—",
            (_, c, _) => new Rescue(null, c[0]));
        r.Add("Company", Act, NodeArity.Leaf, Tr("Looks for one of its own nearby to chat with (key `company`); the other one answers."), "—", (_, _, _) => new Company());
        r.Add("UsePlace", Act, NodeArity.One, Tr("Reserves a slot of a place (smart object) while the child runs; its position is in `key`."),
            Tr("`kind` or `id`, `key` (spot), `within` cm (no limit)"),
            (a, c, _) =>
            {
                string? kind = a.OptionalText("kind"), id = a.OptionalText("id");
                if (kind is null == id is null) throw a.Error(Tr("give exactly one of: 'kind', 'id'."));
                return new UsePlace(kind, id, a.Text("key", "spot"), (float)a.Number("within", float.MaxValue), c[0]);
            });
        r.Add("Satisfy", Act, NodeArity.One, Tr("Lowers a need as long as the child runs."), Tr("`need`, `rate` per s (0.05), `until` (0.05)"),
            (a, c, _) => new Satisfy(a.Text("need"), a.Number("rate", 0.05), a.Number("until", 0.05), c[0]));
        r.Add("UseMob", Act, NodeArity.Leaf, Tr("Uses the nearest object (npcUseClosestMob); with `seconds` occupies it for that time."), Tr("`scheme` (e.g. BEDHIGH), `state` (1), `timeout` s (8), `seconds` a number or [min, max]"),
            (a, _, _) =>
            {
                if (!a.Has("seconds")) return new UseMob(a.Text("scheme"), a.Int("state", 1), a.Seconds("timeout", 8));
                var (min, max) = a.SecondsRange("seconds");
                return new StayAtMob(a.Text("scheme"), a.Int("state", 1), min, max);
            });
        r.Add("UseItem", Act, NodeArity.Leaf, Tr("Works with a tool held in the hand (the NPC must have it)."), Tr("`item` (e.g. ITMI_RAKE), `state` (1), `seconds` a number or [min, max] (20)"),
            (a, _, _) =>
            {
                var (min, max) = a.SecondsRange("seconds", (20, 20));
                return new UseItem(new ItemInstance(a.Text("item")), a.Int("state", 1), min, max);
            });

        r.Add("DrawWeapon", Fight, NodeArity.Leaf, Tr("Draws a weapon (the character's own way of fighting)."), "`mode` (Fists, OneHandedSword, TwoHandedSword, Bow, Crossbow)",
            (a, _, _) => new DrawWeapon(a.Has("mode") ? a.Enum("mode", WeaponMode.Fists) : null));
        r.Add("Sheathe", Fight, NodeArity.Leaf, Tr("Sheathes the weapon."), "—", (_, _, _) => new Sheathe());
        r.Add("Attack", Fight, NodeArity.Leaf, Tr("A strike or a shot at the target (no host: simulated fight)."), Tr("`target` (enemy), `swing` (Forward, Run, Left, Right, random by default), `timeout` s (3)"),
            (a, _, _) => new Attack(Target(a, "target", "enemy"), a.Seconds("timeout", 3),
                a.Has("swing") ? a.Enum("swing", MeleeAttack.Forward) : null));

        r.Add("SkoloAttack", Fight, NodeArity.Leaf, Tr("The giant centipede chooses an attack by distance or moves closer."), "`target` (enemy)",
            (a, _, _) => new SkoloAttack(Target(a, "target", "enemy")));

        r.Add("HoldGuard", Fight, NodeArity.Leaf, Tr("Between strikes: circles facing the target, and jumps away or parries when it swings."), Tr("`target` (enemy), `seconds` a number or [min, max] (1), `distance` cm, ends further away (350), `reaction` chance in % (from the character's skill)"),
            (a, _, _) =>
            {
                var (min, max) = a.SecondsRange("seconds", (1, 1));
                return new HoldGuard(Target(a, "target", "enemy"), min, max, (float)a.Number("distance", 350), a.Has("reaction") ? a.Int("reaction", 0) : null);
            });
        r.Add("StrikeTurn", Fight, NodeArity.Leaf, Tr("A turn to strike when several beat the same target (settings.json, attackersAtOnce)."), Tr("`target` (enemy), `end` gives the turn back (false)"),
            (a, _, _) => new StrikeTurn(Target(a, "target", "enemy"), a.Bool("end", false)));

        r.Add("RaiseAlarm", World, NodeArity.Leaf, Tr("An alarm on the world's blackboard (global.alarm): the guards come running."), "`about` (threat)",
            (a, _, _) => new RaiseAlarm(Target(a, "about", "threat")));
        r.Add("Hosted", World, NodeArity.Leaf, Tr("Condition: a player nearby simulates the NPC (it has a host)."), "—", (_, _, _) => new Hosted());


        r.AddScoreSource(source =>
        {
            int colon = source.IndexOf(':');
            string prefix = colon < 0 ? source : source[..colon], value = colon < 0 ? "" : source[(colon + 1)..];
            return prefix.ToLowerInvariant() switch
            {
                "need" => context => context.OwnerAs<NpcAgent>().Need(value),
                "activity" => context => context.OwnerAs<NpcAgent>().Activity.Equals(value, StringComparison.OrdinalIgnoreCase) ? 1 : 0,
                "has" => context => context.Read(value) is null or false ? 0 : 1,
                "health" => context => context.Board.Number("health", 1),
                "night" => context => context.Global.Get("night") is true ? 1 : 0,
                "day" => context => context.Global.Get("night") is true ? 0 : 1,
                _ => null,
            };
        });
    }

    private static TargetRef Target(NodeArgs a, string key, string? fallback = null) => TargetRef.Parse(a.Text(key, fallback), a);

    private static double Reach(NodeArgs a) => a.Scope.TryGetValue("reach", out var reach) && reach.ValueKind == System.Text.Json.JsonValueKind.Number ? reach.GetDouble() : 180;

}
