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

/// <summary>Choosing by usefulness, and its curves.</summary>
internal static class UtilityChecks
{
    public static void Run(CheckThat Check)
    {
        Choice(Check);
        Curves(Check);
    }

    private static void Choice(CheckThat Check)
    {
        var board = new Blackboard();
        board.Set("hunger", 0.2);
        Probe eat = Running("eat"), work = Running("work");
        var options = new[]
        {
            new UtilityOption("eat", eat, 1, [new Consideration("hunger", c => c.Board.Number("hunger"), ResponseCurve.Identity)]),
            new UtilityOption("work", work, 0.5, []),
        };
        var tree = Tree(new UtilitySelector(null, options, TimeSpan.FromSeconds(1), 0.1), board);
        Tick(tree);
        Check("Utility picks best", work.IsRunning && !eat.IsRunning);
        board.Set("hunger", 0.55);   // 0.55 vs 0.5: inside the margin -> keeps working (hysteresis)
        Tick(tree, 1.1);
        Check("Utility hysteresis", work.IsRunning && !eat.IsRunning);
        board.Set("hunger", 0.9);
        Tick(tree, 1.1);
        Check("Utility switches", eat.IsRunning && work.Aborted == 1);
    }

    private static void Curves(CheckThat Check)
    {
        var curve = new ResponseCurve(CurveKind.Logistic, Slope: 1.5, Threshold: 0.65);
        Check("Logistic curve", curve.Evaluate(0.05) < 0.01 && curve.Evaluate(0.9) > 0.9);
        Check("Step curve", new ResponseCurve(CurveKind.Step, Threshold: 0.5).Evaluate(0.49) == 0);
    }
}
