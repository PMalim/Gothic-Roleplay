namespace GothicRoleplay.Agents;

/// <summary>
/// Things an NPC still has to put on. G2O does not equip them at once: these are queued actions the hosting client runs, and
/// clearing the queue drops them. So every thing waits here until the host reports it equipped. In the game equipping works
/// like a switch: a second order takes off what is already on. So we repeat only when nothing waits in the queue of the NPC.
/// </summary>
public sealed class NpcGear
{
    public const int MaxAttempts = 5;
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(30);

    private readonly List<ItemInstance> waiting = [];
    private readonly Dictionary<int, ItemInstance> asked = [];
    private readonly HashSet<int> unanswered = [];
    private TimeSpan queuedAt;

    public IReadOnlyList<ItemInstance> Waiting => waiting;
    public int Attempts { get; private set; }
    public bool IsWaiting => waiting.Count > 0 && Attempts <= MaxAttempts;

    public void Expect(IEnumerable<ItemInstance> items)
    {
        waiting.Clear();
        waiting.AddRange(items);
        asked.Clear();
        unanswered.Clear();
        Attempts = 0;
    }

    /// <summary>The orders have been sent and the host may still run them, so they must not be repeated.</summary>
    public bool IsInProgress(TimeSpan now, int pendingActions) =>
        unanswered.Count > 0 && now - queuedAt < (pendingActions > 0 ? LongestWait : Patience);

    /// <summary>
    /// The host is silent and the orders still wait: repeating them could undress the character, so it stays as it looks.
    /// </summary>
    public bool IsStuck(int pendingActions) => unanswered.Count > 0 && pendingActions > 0;

    public void GiveUp() => Attempts = MaxAttempts + 1;

    public void BeginAttempt(TimeSpan now)
    {
        unanswered.Clear();
        queuedAt = now;
        Attempts++;
    }

    public void Queued(int action, ItemInstance item)
    {
        asked[action] = item;
        unanswered.Add(action);
    }

    public void Worn(ItemInstance item) => waiting.Remove(item);

    /// <summary>The host finished an action, also a late one from an earlier try. Equipping that failed is repeated.</summary>
    public void ActionFinished(int action, bool success)
    {
        unanswered.Remove(action);
        if (asked.Remove(action, out ItemInstance item) && success)
        {
            waiting.Remove(item);
        }
    }
}
