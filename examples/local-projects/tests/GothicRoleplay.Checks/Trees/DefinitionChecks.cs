using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Definitions;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Editor;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Nav;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Relations;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;
using GothicRoleplay;
using System.Text.Json.Nodes;
using System.Text.Json;

/// <summary>Trees in JSON: every mistake points at its node.</summary>
internal static class DefinitionChecks
{
    public static void Run(NodeRegistry registry, CheckThat Check)
    {
        Hours(registry, Check);
        Mistakes(registry, Check);
    }

    private static void Hours(NodeRegistry registry, CheckThat Check)
    {
        Check("Schedule wraps midnight", Schedule.InRange(2 * 60, 22 * 60, 6 * 60) && !Schedule.InRange(12 * 60, 22 * 60, 6 * 60) && Schedule.ParseMinutes("06:30") == 390);
    }

    private static void Mistakes(NodeRegistry registry, CheckThat Check)
    {
        var library = new TreeLibrary();
        using var bad = JsonDocument.Parse("""{ "type": "Sequence", "children": [ { "type": "Wiat", "seconds": 2 } ] }""");
        library.Add("bad", NodeDefinition.Parse(bad.RootElement.Clone(), "test › bad"), "test");
        try
        {
            new TreeBuilder(registry, library).Build(NodeDefinition.Create("Use", null, new { tree = "bad" }));
            Check("Unknown node rejected", false);
        }
        catch (TreeDefinitionException error) { Check("Unknown node suggests", error.Message.Contains("Wait"), error.Message); }

        using var unknownArg = JsonDocument.Parse("""{ "type": "Wait", "secnds": 2, "seconds": 1 }""");
        try
        {
            new TreeBuilder(registry, library).Build(NodeDefinition.Parse(unknownArg.RootElement.Clone(), "test › arg"));
            Check("Unknown parameter rejected", false);
        }
        catch (TreeDefinitionException) { Check("Unknown parameter rejected", true); }

        using var loop = JsonDocument.Parse("""{ "type": "Use", "tree": "loop" }""");
        library.Add("loop", NodeDefinition.Parse(loop.RootElement.Clone(), "test › loop"), "test");
        try
        {
            new TreeBuilder(registry, library).Build(NodeDefinition.Create("Use", null, new { tree = "loop" }));
            Check("Recursive Use rejected", false);
        }
        catch (TreeDefinitionException) { Check("Recursive Use rejected", true); }
    }
}
