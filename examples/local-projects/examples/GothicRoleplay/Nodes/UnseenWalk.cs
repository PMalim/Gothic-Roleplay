using GothicRoleplay.Agents.Walking;
using GothicRoleplay.Nav;

namespace GothicRoleplay.Nodes;

/// <summary>
/// A walk of an NPC without a host: the server moves it along the road by as much as it would have walked since the last
/// thought. A player who comes near meets it on the way, and not suddenly beside them.
/// </summary>
internal sealed class UnseenWalk(TimeSpan started)
{
    private const float GoalMoved = 300;
    private static readonly TimeSpan LongestStep = TimeSpan.FromSeconds(5);
    private TimeSpan last = started;
    private WalkPath? path;
    private Position leadsTo;

    /// <summary>
    /// Running: on the way. Success: within <paramref name="stop"/> or at the end of the road. Failure: there is no road.
    /// </summary>
    public NodeStatus Step(NpcAgent agent, TimeSpan now, Position goal, float stop, bool walk)
    {
        // Between two scans a client may have just taken this NPC over: from now on only that client moves it.
        if (agent.Npc is { IsValid: true, Host: not null }) return NodeStatus.Running;
        TimeSpan elapsed = now - last < LongestStep ? now - last : LongestStep;
        last = now;
        if (path is null || NavRouter.Flat(leadsTo, goal) > GoalMoved)
        {
            NavAnswer answer = agent.Director.Roads.Find(agent, goal, now, out path);
            if (answer == NavAnswer.Later) return NodeStatus.Running;
            if (path is null) return NodeStatus.Failure;
            leadsTo = goal;
        }

        agent.MoveBody(path.Advance((float)elapsed.TotalSeconds * agent.Director.SpeedOf(walk)));
        return path.IsDone || goal.DistanceTo(agent.Position).Centimeters <= stop ? NodeStatus.Success : NodeStatus.Running;
    }
}
