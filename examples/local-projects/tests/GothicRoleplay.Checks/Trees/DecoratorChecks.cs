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
using static TreeBench;

/// <summary>Decorators and waiting.</summary>
internal static class DecoratorChecks
{
    public static void Run(CheckThat Check)
    {
        Cooldowns(Check);
        Repeats(Check);
        TimeLimits(Check);
        Guards(Check);
        Waits(Check);
    }

    private static void Cooldowns(CheckThat Check)
    {
        int runs = 0;
        var tree = Tree(new Cooldown(null, new ActionLeaf("x", _ => { runs++; return NodeStatus.Success; }), TimeSpan.FromSeconds(5), false));
        Tick(tree); Tick(tree, 1); Tick(tree, 1);
        Check("Cooldown blocks", runs == 1, $"runs {runs}");
        Tick(tree, 5);
        Check("Cooldown releases", runs == 2, $"runs {runs}");
    }

    private static void Repeats(CheckThat Check)
    {
        int runs = 0;
        var tree = Tree(new Repeat(null, new ActionLeaf("x", _ => { runs++; return NodeStatus.Success; }), 3, false));
        NodeStatus last = NodeStatus.Running;
        for (int i = 0; i < 5 && last == NodeStatus.Running; i++) last = Tick(tree);
        Check("Repeat count", runs == 3 && last == NodeStatus.Success, $"runs {runs}");
    }

    private static void TimeLimits(CheckThat Check)
    {
        Probe inner = Running("inner");
        var tree = Tree(new TimeLimit(null, inner, TimeSpan.FromSeconds(2)));
        Tick(tree);
        Check("TimeLimit fails late", Tick(tree, 3) == NodeStatus.Failure && inner.Aborted == 1);
    }

    private static void Guards(CheckThat Check)
    {
        var board = new Blackboard();
        board.Set("ok", true);
        Probe inner = Running("inner");
        var tree = Tree(new Guard(null, inner, new Compare(null, "ok", CompareOp.Equal, true)), board);
        Tick(tree);
        board.Set("ok", false);
        Check("Guard aborts", Tick(tree) == NodeStatus.Failure && inner.Aborted == 1);
    }

    private static void Waits(CheckThat Check)
    {
        var tree = Tree(new Wait(null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2)));
        Check("Wait runs", Tick(tree) == NodeStatus.Running);
        Check("Wait ends", Tick(tree, 2.5) == NodeStatus.Success);
    }
}
