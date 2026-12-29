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

/// <summary>Runs a tree with its own clock.</summary>
internal static class TreeBench
{
    private static TimeSpan clock = TimeSpan.Zero;

    public static BehaviorTree Tree(Node root, Blackboard? board = null) =>
        new("test", root, new BtContext(board ?? new Blackboard(), new Blackboard(), new Random(1)));

    public static NodeStatus Tick(BehaviorTree tree, double seconds = 0.1)
    {
        clock += TimeSpan.FromSeconds(seconds);
        return tree.Tick(clock);
    }

    /// <summary>A leaf that runs until told otherwise and counts its lifecycle calls.</summary>
    public static Probe Running(string name) => new(name);
}
