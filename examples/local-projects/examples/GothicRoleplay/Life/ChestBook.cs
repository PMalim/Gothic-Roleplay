namespace GothicRoleplay.Life;

/// <summary>What lies in chests of players and brotherhoods. Logic only, without the server and the database.</summary>
public sealed class ChestBook
{
    /// <summary>Different things in one chest.</summary>
    public const int Kinds = 60;

    private readonly Dictionary<string, Dictionary<string, int>> chests = new(StringComparer.OrdinalIgnoreCase);

    public static string Rented(string room, string player) => $"room/{room}/{player}";

    /// <summary>A chest of a community or a hoard.</summary>
    public static string Store(string store) => $"store/{store}";

    public static string Common(long company) => $"company/{company}";

    public IReadOnlyDictionary<string, int> In(string chest) => chests.GetValueOrDefault(chest) ?? [];

    public int AmountOf(string chest, string item) => In(chest).GetValueOrDefault(item);

    public bool HasRoom(string chest, string item) => In(chest).Count < Kinds || AmountOf(chest, item) > 0;

    /// <param name="amount">Negative: taken out. There is never less than nothing.</param>
    public int Change(string chest, string item, int amount)
    {
        if (!chests.TryGetValue(chest, out Dictionary<string, int>? items))
        {
            chests[chest] = items = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        int left = Math.Max(0, items.GetValueOrDefault(item) + amount);
        if (left == 0)
        {
            items.Remove(item);
        }
        else
        {
            items[item] = left;
        }

        return left;
    }

    public void Empty(string chest) => chests.Remove(chest);
}
