namespace GothicRoleplay.Nodes;

/// <summary>
/// Takes a turn to strike (<c>end</c>: gives it away). Failure: as many as may at once already beat this target
/// (settings.json, attackersAtOnce).
/// </summary>
public sealed class StrikeTurn(TargetRef target, bool isEnd) : NpcNode(null)
{
    protected override NodeStatus Execute(BtContext context)
    {
        NpcAgent agent = Agent(context);
        if (target.Character(agent, context) is not { } enemy)
        {
            return NodeStatus.Failure;
        }

        if (isEnd)
        {
            agent.Director.EndStrike(agent, enemy);
            return NodeStatus.Success;
        }

        return agent.Director.TakeStrike(agent, enemy) ? NodeStatus.Success : NodeStatus.Failure;
    }

    public override string Describe() => isEnd ? Tr("gives the turn back") : target.ToString();
}
