namespace GothicRoleplay.Nodes;

/// <summary>
/// Looks for somebody nearby to talk to and writes them under the key "company". The one spoken to answers by itself after a
/// moment.
/// </summary>
public sealed class Company() : NpcNode(null)
{
    public const string Key = "company";

    protected override NodeStatus Execute(BtContext context)
    {
        NpcAgent agent = Agent(context);
        if (agent.Director.FindCompany(agent) is not { } other)
        {
            return NodeStatus.Failure;
        }

        agent.Director.ExpectAnswer(other, agent);
        context.Write(Key, other.Npc);
        return NodeStatus.Success;
    }
}
