using GothicOnline;
using GothicOnline.Api;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Characters.Day;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;

/// <summary>Greetings once in a while, neighbours found without looking at the whole world, and work resumed after a break.</summary>
static class CompanyChecks
{
    public static void Run(BehaviorContent content, NodeRegistry registry, Action<string, bool> check)
    {
        OnceInAWhile(check);
        Shipped(content, registry, check);
        Resting(check);
        Near(check);
        Resumed(check);
    }

    private static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);

    private static void OnceInAWhile(Action<string, bool> check)
    {
        var rules = new GreetingRules { Minutes = 10, PauseSeconds = 5 };
        var greetings = new Greetings();
        check("Greeting: a first meeting", greetings.MayGreet("vino", "Jan", At(0), rules));
        greetings.Greeted("vino", "Jan", At(0));
        check("Greeting: not again soon", !greetings.MayGreet("vino", "jan", At(599), rules));
        check("Greeting: again after a while", greetings.MayGreet("vino", "Jan", At(600), rules));
        check("Greeting: a crowd takes turns", !greetings.MayGreet("hilda", "Jan", At(4), rules) && greetings.MayGreet("hilda", "Jan", At(5), rules));
        check("Greeting: others are greeted on their own", greetings.MayGreet("vino", "Ola", At(1), rules));
        greetings.Met("maleth", "Jan", At(100));
        check("Greeting: a talk counts, but silences nobody else", !greetings.MayGreet("maleth", "Jan", At(200), rules) && greetings.MayGreet("hilda", "Jan", At(100), rules));
    }

    private static void Shipped(BehaviorContent content, NodeRegistry registry, Action<string, bool> check)
    {
        foreach (BehaviorBlock block in content.Blocks.Blocks.Values.Where(block => block.Kind == BehaviorKind.Greeting))
        {
            var tree = new TreeBuilder(registry, content.Trees).Build(NodeDefinition.Create("Use", block.Name!, new { tree = block.Tree, with = content.Blocks.Professions["VLK"].With }));
            Node[] nodes = [.. BehaviorTree.Walk(tree)];
            check($"Greeting: {block.Name} turns, speaks and gestures", nodes.Count(node => node.Type == "Greeting") == 2 && nodes.Any(node => node.Type == "Face")
                && nodes.Count(node => node.Type == "Say") == 2 && nodes.Count(node => node.Type == "Gesture") == 1);
        }

        check("Greeting: townspeople have it too", content.Khorinis.Residents.Where(resident => resident.Profession == "VLK")
            .All(resident => resident.Behaviors.Exists(behavior => behavior.Block == "NPC_AI_GREET")));
        check("Small talk: somebody answers", content.Settings.SmallTalk.Count > 0);
    }

    private static void Resting(Action<string, bool> check)
    {
        check("Resting: sits, lies or kneels", DayThings.IsResting("chair", null) && DayThings.IsResting(null, "T_SIT_2_STAND") && DayThings.IsResting(null, "T_SLEEPGROUND_2_STAND"));
        check("Resting: not at work", !DayThings.IsResting("STOVE", null) && !DayThings.IsResting(null, "T_WASH_2_STAND") && !DayThings.IsResting(null, null));
    }

    private static void Near(Action<string, bool> check)
    {
        var random = new Random(7);
        Position[] all = [.. Enumerable.Range(0, 500).Select(_ => new Position(random.Next(-20000, 20000), 0, random.Next(-20000, 20000)))];
        var neighbours = new Neighbours<Position>();
        foreach (Position position in all)
        {
            neighbours.Add(position, position);
        }

        var found = new List<Position>();
        bool isComplete = all.Take(50).All(center =>
        {
            neighbours.Collect(center, 1500, found);
            return all.Where(position => position.DistanceTo(center).Centimeters <= 1500).All(found.Contains);
        });
        check("Neighbours: nobody near is missed", isComplete);
        check("Neighbours: most of the world is skipped", found.Count < 50);
        neighbours.Clear();
        neighbours.Collect(all[0], 1500, found);
        check("Neighbours: a new look forgets the old one", found.Count == 0);
    }

    private static void Resumed(Action<string, bool> check)
    {
        check("Resume: the same step after a short break", FirstStepAfter(60, true) == "second");
        check("Resume: from the start after a long one", FirstStepAfter(400, true) == "first");
        check("Resume: not when the task is over", FirstStepAfter(60, false) == "");
    }

    /// <summary>Breaks off a sequence at its second step and tells which one it starts with later.</summary>
    private static string FirstStepAfter(double pause, bool isStillTrue)
    {
        string did = "";
        bool holds = true, waits = true;
        var root = new Sequence(null, [
            new Condition("hour", _ => holds),
            new ActionLeaf("first", _ => Do("first", NodeStatus.Success)),
            new ActionLeaf("second", _ => Do("second", waits ? NodeStatus.Running : NodeStatus.Success)),
        ], AbortType.Self, TimeSpan.FromSeconds(300));
        var context = new BtContext(new Blackboard(), new Blackboard(), new Random(1), null);
        var tree = new BehaviorTree("resume", root, context);
        tree.Tick(At(0));
        tree.Abort();
        did = "";
        holds = isStillTrue;
        waits = false;
        tree.Tick(At(pause));
        return did;

        NodeStatus Do(string step, NodeStatus status)
        {
            did = did.Length == 0 ? step : did;
            return status;
        }
    }
}
