namespace GothicRoleplay.Nodes;

/// <summary>
/// Runs its child when there is a player nearby whom the character likes and has not seen for long (settings.json,
/// greetings). The player goes under the key "greeted".
/// </summary>
public sealed class Greeting(string? name, Node child, bool isResting) : Decorator(name, child)
{
    public const string Key = "greeted";

    protected override NodeStatus Execute(BtContext context)
    {
        if (!Child.IsRunning)
        {
            NpcAgent agent = context.OwnerAs<NpcAgent>();
            if (agent.Director.SomeoneToGreet(agent, isResting) is not { } player)
            {
                return NodeStatus.Failure;
            }

            agent.Director.Greeted(agent, player);
            context.Write(Key, player);
        }

        return Child.Tick(context);
    }

    public override string Describe() => isResting ? Tr("sits or lies") : Tr("stands");
}
