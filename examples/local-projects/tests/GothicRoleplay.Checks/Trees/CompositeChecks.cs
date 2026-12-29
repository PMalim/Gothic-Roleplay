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

/// <summary>Sequences, selectors and their aborts, like in Unity Behavior.</summary>
internal static class CompositeChecks
{
    public static void Run(CheckThat Check)
    {
        SequenceAndSelector(Check);
        AbortLowerPriority(Check);
        AbortSelf(Check);
        NoAbort(Check);
        Parallel(Check);
    }

    private static void SequenceAndSelector(CheckThat Check)
    {
        var tree = Tree(new Sequence(null, [new ActionLeaf("a", _ => NodeStatus.Success), new ActionLeaf("b", _ => NodeStatus.Failure)]));
        Check("Sequence AND", Tick(tree) == NodeStatus.Failure);
        tree = Tree(new Selector(null, [new ActionLeaf("a", _ => NodeStatus.Failure), new ActionLeaf("b", _ => NodeStatus.Success)]));
        Check("Selector OR", Tick(tree) == NodeStatus.Success);
    }

    private static void AbortLowerPriority(CheckThat Check)
    {
        // Selector LowerPriority: the low branch runs until the high-priority condition starts to hold, then it is aborted.
        var board = new Blackboard();
        Probe low = Running("low");
        var high = new Sequence(null, [new Condition("alarm", c => c.Board.Get("alarm") is true), new ActionLeaf("react", _ => NodeStatus.Running)]);
        var tree = Tree(new Selector(null, [high, low], AbortType.LowerPriority), board);
        Tick(tree); Tick(tree);
        Check("LowerPriority: low runs", low.Entered == 1 && low.IsRunning);
        board.Set("alarm", true);
        Tick(tree);
        Check("LowerPriority: low aborted", low.Aborted == 1 && !low.IsRunning, $"aborted {low.Aborted}");
        Check("LowerPriority: high runs", high.IsRunning);
    }

    private static void AbortSelf(CheckThat Check)
    {
        // Sequence Self: a condition that stops holding aborts the running step.
        var board = new Blackboard();
        board.Set("enemy", "x");
        Probe step = Running("chase");
        var tree = Tree(new Sequence(null, [new Compare(null, "enemy", CompareOp.Exists, null), step], AbortType.Self), board);
        Tick(tree);
        Check("Self: step runs", step.IsRunning);
        board.Remove("enemy");
        Check("Self: fails when condition drops", Tick(tree) == NodeStatus.Failure);
        Check("Self: step aborted", step.Aborted == 1);
    }

    private static void NoAbort(CheckThat Check)
    {
        // Without aborts the running step is not interrupted.
        var board = new Blackboard();
        board.Set("enemy", "x");
        Probe step = Running("chase");
        var tree = Tree(new Sequence(null, [new Compare(null, "enemy", CompareOp.Exists, null), step]), board);
        Tick(tree);
        board.Remove("enemy");
        Check("None: keeps running", Tick(tree) == NodeStatus.Running && step.Aborted == 0);
    }

    private static void Parallel(CheckThat Check)
    {
        var tree = Tree(new ParallelComposite(null, [new ActionLeaf("a", _ => NodeStatus.Success), Running("b")], ParallelPolicy.One));
        Check("Parallel One", Tick(tree) == NodeStatus.Success);
    }
}
