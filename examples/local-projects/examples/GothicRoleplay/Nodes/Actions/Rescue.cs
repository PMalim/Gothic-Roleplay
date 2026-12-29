namespace GothicRoleplay.Nodes;

/// <summary>
/// Runs its child when an unconscious player the character likes lies nearby (settings.json, rescue). The player goes under
/// the key "patient", the place under "patient.place". When the child succeeds, the player gets up.
/// </summary>
public sealed class Rescue(string? name, Node child) : Decorator(name, child)
{
    public const string PatientKey = "patient";
    public const string PlaceKey = "patient.place";

    private Player? patient;

    protected override NodeStatus Execute(BtContext context)
    {
        NpcAgent agent = context.OwnerAs<NpcAgent>();
        if (patient is null && !Start(agent, context))
        {
            return NodeStatus.Failure;
        }

        if (!agent.Director.NeedsRescue(patient!))
        {
            Child.Abort(context);
            return NodeStatus.Failure;
        }

        NodeStatus status = Child.Tick(context);
        if (status == NodeStatus.Success)
        {
            agent.Director.FinishRescue(agent, patient!);
        }

        return status;
    }

    protected override void OnExit(BtContext context, NodeStatus status)
    {
        if (status == NodeStatus.Failure)
        {
            GiveUp(context);
        }

        patient = null;
    }

    protected override void OnAbort(BtContext context)
    {
        GiveUp(context);
        patient = null;
    }

    private bool Start(NpcAgent agent, BtContext context)
    {
        if (agent.Director.SomeoneToRescue(agent) is not { } found)
        {
            return false;
        }

        patient = found.Player;
        agent.Director.StartRescue(agent, found.Player);
        context.Write(PatientKey, found.Player);
        context.Write(PlaceKey, found.Place);
        return true;
    }

    private void GiveUp(BtContext context)
    {
        if (patient is { } left)
        {
            NpcAgent agent = context.OwnerAs<NpcAgent>();
            agent.Director.GiveUpRescue(agent, left);
        }
    }
}
