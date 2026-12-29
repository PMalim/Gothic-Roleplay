using System.Globalization;

namespace GothicRoleplay.Nodes;

/// <summary>A condition: the target is closer than <c>distance</c>.</summary>
public sealed class InRange(TargetRef target, float distance) : NpcNode(null)
{
    public override bool IsConditional => true;

    protected override NodeStatus Execute(BtContext context)
    {
        NpcAgent agent = Agent(context);
        float reach = agent.Contact.Extend(target.Character(agent, context), distance, context.Now);
        return target.Position(agent, context) is { } at && at.DistanceTo(agent.Position).Centimeters <= reach ? NodeStatus.Success : NodeStatus.Failure;
    }

    public override string Describe() => $"{target} < {distance.ToString("0", CultureInfo.InvariantCulture)} cm";
}
