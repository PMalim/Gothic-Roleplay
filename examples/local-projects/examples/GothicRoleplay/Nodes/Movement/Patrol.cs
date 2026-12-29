namespace GothicRoleplay.Nodes;

/// <summary>A patrol: the next points of a kind (sorted by id), the index is kept on the blackboard.</summary>
public sealed class Patrol(string kind, bool walk, TimeSpan timeout) : RouteNode(timeout)
{
    private Position? goal;
    private string label = "";

    private string Key => "patrol." + kind;

    protected override void OnEnter(BtContext context)
    {
        base.OnEnter(context);
        NpcAgent agent = Agent(context);
        Place[] points = [.. agent.Director.Content.Places.OfKind(kind).OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase)];
        if (points.Length == 0) { goal = null; return; }
        int index = (int)context.Board.Number(Key, -1);
        if (index < 0)
        {
            // Start at the nearest point.
            index = Array.IndexOf(points, points.MinBy(p => p.Center.DistanceSquared(agent.Position)));
        }
        index = (index + 1) % points.Length;
        context.Board.Set(Key, (double)index);
        goal = points[index].Center;
        label = points[index].Id;
    }

    protected override bool AlreadyDone(NpcAgent agent, BtContext context) => goal is { } g && g.DistanceTo(agent.Position).Centimeters <= 120;
    protected override int Start(NpcAgent agent, BtContext context) => goal is { } g ? Go(agent, g, 120, walk) : -1;
    protected override TimeSpan? Simulate(NpcAgent agent, BtContext context) => goal is null ? null : TimeSpan.Zero;

    protected override NodeStatus? SimulateStep(NpcAgent agent, BtContext context) =>
        goal is { } g ? WalkUnseen(agent, context, g, 120, walk) : NodeStatus.Failure;

    public override string Describe() => $"{kind} → {label}" + (Note.Length > 0 ? ", " + Note : "");
}
