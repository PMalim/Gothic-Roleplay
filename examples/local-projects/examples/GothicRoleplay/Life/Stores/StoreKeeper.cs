namespace GothicRoleplay.Life;

/// <summary>Refills chests and remembers which locks are open. Logic only, without the server.</summary>
public sealed class StoreKeeper(ChestBook chests)
{
    private readonly Dictionary<string, TimeSpan> filledAt = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, LockWork> locks = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> opened = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>When its time comes, the chest is locked again and gets what is missing. Things players put in stay.</summary>
    /// <param name="roll">From 0 to 1, for every kind of thing anew.</param>
    /// <returns>What has changed, to be saved.</returns>
    public IReadOnlyList<(string Item, int Amount)> Refill(Store store, TimeSpan now, Func<double> roll)
    {
        if (filledAt.TryGetValue(store.Id, out TimeSpan filled) && now - filled < TimeSpan.FromMinutes(store.Contents.RefillMinutes))
        {
            return [];
        }

        filledAt[store.Id] = now;
        opened.Remove(store.Id);
        locks.Remove(store.Id);
        string chest = ChestBook.Store(store.Id);
        var changed = new List<(string, int)>();
        foreach (LootItem item in store.Contents.Loot.Where(item => item.Falls(_ => false, roll())))
        {
            int missing = item.Amount - chests.AmountOf(chest, item.Item);
            if (missing > 0 && chests.HasRoom(chest, item.Item))
            {
                changed.Add((item.Item, chests.Change(chest, item.Item, missing)));
            }
        }

        return changed;
    }

    public bool IsLocked(Store store) => store.Pins > 0 && !opened.Contains(store.Id);

    /// <returns>False: somebody has opened it since the last refill, so there is no experience for it.</returns>
    public bool Open(Store store)
    {
        locks.Remove(store.Id);
        return opened.Add(store.Id);
    }

    /// <summary>The lock keeps its order of turns until somebody opens it.</summary>
    public LockWork LockOf(Store store, Random random)
    {
        if (!locks.TryGetValue(store.Id, out LockWork? work) || work.Pins != store.Pins)
        {
            locks[store.Id] = work = new LockWork(store.Pins, random);
        }

        return work;
    }
}
