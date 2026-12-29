using GothicRoleplay.Nav;

namespace GothicRoleplay.Nodes;

/// <summary>
/// Movement on the walk grid (<see cref="NavRouter"/>). When an NPC gets stuck, that place becomes dear for a while and the
/// leaf looks for another way; only after two tries it may hop over the obstacle, and when it stands still for long the
/// server places it a bit further on the route. In a fight there are no hops and no moving. Off the grid the route over
/// waypoints stays.
/// </summary>
public abstract class RouteNode(TimeSpan timeout) : NpcActionNode(null, timeout)
{
    private const int MaxTries = 3;
    private TimeSpan? limit;
    private Position start, goal;
    private UnseenWalk? unseen;

    protected NavRoute? Route { get; private set; }
    protected int Tries { get; set; }
    /// <summary>A long way may take longer than the author of the tree expected.</summary>
    protected override TimeSpan Limit => limit ?? Timeout;

    protected override void OnEnter(BtContext context)
    {
        base.OnEnter(context);
        Route = null;
        Tries = 0;
        limit = null;
        unseen = null;
    }

    /// <summary>A step of a walk without a host.</summary>
    protected NodeStatus WalkUnseen(NpcAgent agent, BtContext context, Position to, float stop, bool walk) =>
        (unseen ??= new UnseenWalk(context.Now)).Step(agent, context.Now, to, stop, walk);

    protected int Go(NpcAgent agent, Position to, float stop, bool walk, bool waypoints = true)
    {
        AgentDirector director = agent.Director;
        limit = null;
        goal = to;
        NavAnswer answer = director.Nav.Find(agent.Position, goal, agent.OnGrid, director.Now, out NavRoute? route);
        if (answer == NavAnswer.Later) return Later;
        Route = route;
        if (route is null) return director.Commands.Goto(agent, goal, stop, walk, waypoints, Timeout);
        if (director.Nav.Map!.Under(agent.Position) >= 0) agent.OnGrid = agent.Position;
        start = agent.Position;
        TimeSpan expected = director.TravelTime(route.Length, walk) * 1.6 + TimeSpan.FromSeconds(5);
        limit = expected > Timeout ? expected : Timeout;
        Position end = route.Points[^1].At;
        return director.Commands.Follow(agent, route, route.Exact ? stop : Math.Max(40, stop - NavRouter.Flat(end, goal)), walk, Limit);
    }

    protected override NodeStatus Finished(NpcAgent agent, BtContext context, bool success)
    {
        if (success)
        {
            agent.Stuck.Clear();
            if (Route is not { } done) return NodeStatus.Success;
            agent.OnGrid = new Position(done.Points[^1].At.X, agent.Position.Y, done.Points[^1].At.Z);
            return done.Truncated ? Again(agent) : NodeStatus.Success;
        }

        agent.Stuck.Failed(agent.Position, context.Now);
        if (++Tries < MaxTries)
        {
            if (Route is { } route) agent.Director.Nav.Block(NavRouter.Ahead(route, start, agent.Position, 60), agent.Director.Now);
            Note = Tr("looks for a way around");
            return Again(agent);
        }

        return Rescue(agent, context) ? Again(agent) : NodeStatus.Failure;
    }

    /// <summary>Whoever cannot move for long outside a fight is placed a bit further on their way.</summary>
    private bool Rescue(NpcAgent agent, BtContext context)
    {
        TimeSpan patience = TimeSpan.FromSeconds(agent.Director.Content.Settings.UnstickSeconds);
        if (agent.InCombat || !agent.Stuck.IsLongerThan(patience, context.Now)) return false;
        if (agent.Director.Roads.FreeSpot(agent, goal, context.Now) is not { } spot) return false;
        agent.MoveBody(spot);
        agent.Stuck.Clear();
        Tries = 0;
        Note = Tr("stuck: moved");
        return true;
    }

    /// <summary>The leaf keeps running and plans the way anew in the next step.</summary>
    protected static NodeStatus Again(NpcAgent agent)
    {
        agent.Wake = true;
        return NodeStatus.Running;
    }
}
