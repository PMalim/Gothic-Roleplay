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

/// <summary>The shipped content loads, and every tree in it builds.</summary>
internal static class ContentChecks
{
    public static void Run(BehaviorContent content, NodeRegistry registry, CheckThat Check)
    {
        Check("Start items are loaded", content.Settings.StartItems.Count > 0 && content.Settings.StartItems.All(i => i.Item.Length > 0 && i.Amount > 0));
        long validationStart = System.Diagnostics.Stopwatch.GetTimestamp();
        int moduleNodes = AgentDirector.Validate(content, registry);
        TimeSpan validation = System.Diagnostics.Stopwatch.GetElapsedTime(validationStart);
        Check("Content validates quickly", validation < TimeSpan.FromSeconds(2), $"{validation.TotalMilliseconds:0} ms");
        Console.WriteLine($"Validation: {validation.TotalMilliseconds:0} ms");
        Check("Content validates", moduleNodes > 0);
    }
}
