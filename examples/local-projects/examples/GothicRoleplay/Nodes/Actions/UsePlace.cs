namespace GothicRoleplay.Nodes;

/// <summary>
/// Smart object: reserves a free slot of a place (of a kind, e.g. "campfire", or with a given id), writes it to the
/// blackboard under <c>key</c> (position of the slot; <c>key.center</c>: the middle of the place) and keeps it while its
/// child runs. No free slot means Failure (e.g. a full campfire: the utility picks something else).
/// </summary>
public sealed class UsePlace(string? kind, string? id, string key, float within, Node child) : Decorator(null, child)
{
    private Place? place;
    private int slot;

    protected override void OnEnter(BtContext context)
    {
        NpcAgent agent = context.OwnerAs<NpcAgent>();
        PlaceBook places = agent.Director.Content.Places;
        Place? exact = id is not null ? places.Find(id) : null;
        place = null;
        if (kind is null && exact is null) return;
        if (places.Reserve(agent, agent.Position, kind, exact, within) is not { } reserved) return;
        (place, slot) = reserved;
        context.Board.Set(key, place.SlotPosition(slot));
        context.Board.Set(key + ".center", place.Center);
        context.Board.Set(key + ".id", place.Id);
    }

    protected override NodeStatus Execute(BtContext context) => place is null ? NodeStatus.Failure : Child.Tick(context);

    protected override void OnExit(BtContext context, NodeStatus status) => Free(context);
    protected override void OnAbort(BtContext context) => Free(context);

    private void Free(BtContext context)
    {
        if (place is null) return;
        context.OwnerAs<NpcAgent>().Director.Content.Places.Release(context.Owner!);
        context.Board.Remove(key);
        context.Board.Remove(key + ".center");
        context.Board.Remove(key + ".id");
        place = null;
    }

    public override string Describe() => (kind ?? id) + (place is null ? "" : $" → {place.Id} slot {slot + 1}/{place.Slots}");
}
