using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Life;

/// <summary>Friendly characters who heal the unconscious: who goes, when, and the shipped behaviour.</summary>
static class NpcRescueChecks
{
    private static readonly RescueRules Rules = new() { Radius = 2000, AfterSeconds = 8 };

    public static void Run(BehaviorContent content, NodeRegistry registry, Action<string, bool> check)
    {
        Noticing(check);
        TakingTurns(check);
        Shipped(content, registry, check);
        check("NPC help: health in percent of the maximum", FirstAid.HealthAfter(0.25, 1000) == 250);
        check("NPC help: at least a tenth, at most everything", FirstAid.HealthAfter(0.01, 1000) == 100 && FirstAid.HealthAfter(3.0, 1000) == 1000);
        check("NPC help: wrong rules are refused", IsRefused(new RescueRules { Attitude = Attitude.Hostile }) && IsRefused(new RescueRules { HealthPercent = 0 }) && !IsRefused(Rules));
    }

    private static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);

    private static Rescues Fallen(string player)
    {
        var rescues = new Rescues();
        rescues.Update([player], At(0));
        return rescues;
    }

    private static void Noticing(Action<string, bool> check)
    {
        Rescues rescues = Fallen("Jan");
        check("NPC help: players can be first", !rescues.MayHelp("vino", "Jan", 0, At(7), Rules));
        check("NPC help: the nearest notice first", rescues.MayHelp("vino", "Jan", 500, At(10), Rules) && !rescues.MayHelp("maleth", "Jan", 1900, At(10), Rules));
        check("NPC help: then everybody in the radius", rescues.MayHelp("maleth", "jan", 1900, At(12), Rules) && !rescues.MayHelp("maleth", "Jan", 2100, At(100), Rules));
        check("NPC help: nobody helps the healthy", !rescues.MayHelp("vino", "Ola", 0, At(100), Rules));
        rescues.Update(["Jan"], At(50));
        check("NPC help: lying longer is not a new fall", rescues.MayHelp("vino", "Jan", 1900, At(51), Rules));
        rescues.Update([], At(60));
        check("NPC help: whoever got up is forgotten", !rescues.IsAnybodyDown && !rescues.IsDown("Jan"));
        rescues.Update(["Jan"], At(70));
        check("NPC help: a new fall starts from the beginning", !rescues.MayHelp("vino", "Jan", 0, At(71), Rules));
    }

    private static void TakingTurns(Action<string, bool> check)
    {
        Rescues rescues = Fallen("Jan");
        rescues.Begin("vino", "Jan", At(20));
        check("NPC help: one helper is enough", !rescues.MayHelp("maleth", "Jan", 100, At(21), Rules));
        rescues.GiveUp("vino", "Jan", At(30));
        check("NPC help: after a failure somebody else goes", rescues.MayHelp("maleth", "Jan", 100, At(31), Rules) && !rescues.MayHelp("vino", "Jan", 100, At(31), Rules));
        check("NPC help: and the first one tries again later", rescues.MayHelp("vino", "Jan", 100, At(91), Rules));
        rescues.Begin("maleth", "Jan", At(100));
        check("NPC help: a lost helper is not waited for forever", rescues.MayHelp("vino", "Jan", 100, At(191), Rules));
    }

    private static void Shipped(BehaviorContent content, NodeRegistry registry, Action<string, bool> check)
    {
        string tree = content.Blocks.Blocks["NPC_AI_RESCUE"].Tree!;
        Node root = new TreeBuilder(registry, content.Trees).Build(NodeDefinition.Create("Use", "rescue", new { tree }));
        string[] steps = [.. BehaviorTree.Walk(root).Select(node => node.Type)];
        check("NPC help: runs there, turns and kneels", steps.Contains("Rescue") && steps.Contains("MoveTo") && steps.Contains("Face") && steps.Contains("Gesture"));

        string[] without = [.. content.Khorinis.Residents
            .Where(resident => !resident.IsBeast && resident.Behaviors.Exists(behavior => behavior.Block == "NPC_AI_TALK") && !resident.Behaviors.Exists(behavior => behavior.Block == "NPC_AI_RESCUE"))
            .Select(resident => resident.Key)];
        check($"NPC help: everybody who talks also helps ({string.Join(", ", without)})", without.Length == 0);
        check("NPC help: only friends in the shipped rules", content.Settings.Rescue.Attitude == Attitude.Friend);
    }

    private static bool IsRefused(RescueRules rules)
    {
        try
        {
            rules.Check();
            return false;
        }
        catch (InvalidDataException)
        {
            return true;
        }
    }
}
