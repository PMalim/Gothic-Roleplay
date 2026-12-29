namespace GothicRoleplay.Nodes;

/// <summary>A single gesture (e.g. T_GREETNOV, T_DIALOGGESTURE_05), then waiting <c>seconds</c>.</summary>
public sealed class Gesture(IReadOnlyList<string> animations, TimeSpan seconds) : NpcNode(null)
{
    private TimeSpan until;
    private string played = "";

    protected override void OnEnter(BtContext context)
    {
        NpcAgent agent = Agent(context);
        until = context.Now + seconds;
        played = animations[agent.Random.Next(animations.Count)];
        if (!agent.IsAlive || !agent.Hosted) return;
        agent.Director.Commands.Prepare(agent);
        agent.Director.Commands.Animate(agent, played);
    }

    protected override NodeStatus Execute(BtContext context) =>
        !Agent(context).IsAlive ? NodeStatus.Failure : context.Now >= until ? NodeStatus.Success : NodeStatus.Running;

    public override string Describe() => played;
}
