namespace GothicRoleplay.Nodes;

/// <summary>
/// Turns the NPC to the target. Outside a fight with a turning step, in a fight at once. Success when the target exists.
/// </summary>
public sealed class Face(TargetRef target) : NpcActionNode(null, TimeSpan.FromSeconds(2.5))
{
    private const float NearlyFacing = 15;
    private Position? goal;

    protected override bool AlreadyDone(NpcAgent agent, BtContext context)
    {
        goal = target.Position(agent, context);
        if (goal is not { } at)
        {
            return false;
        }

        if (agent.Hosted && !agent.InCombat)
        {
            return agent.Director.Commands.AngleTo(agent, at) is not { } turn || turn <= NearlyFacing;
        }

        agent.Director.Commands.Face(agent, at);
        return true;
    }

    protected override int Start(NpcAgent agent, BtContext context) => goal is { } at ? agent.Director.Commands.Turn(agent, at) : -1;

    // Whoever could not turn can still speak.
    protected override NodeStatus Finished(NpcAgent agent, BtContext context, bool success) => NodeStatus.Success;

    public override string Describe() => target.ToString();
}
