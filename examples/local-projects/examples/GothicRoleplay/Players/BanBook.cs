using System.Text.Json;

namespace GothicRoleplay.Players;

/// <summary>
/// A ban: the identity of the character (account and nick) and, once the player was met, also the G2O account, the computer
/// and on request the address.
/// </summary>
public sealed record Ban
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];
    public string Nickname { get; init; } = "";
    public string Key { get; init; } = "";
    public string Uid { get; init; } = "";
    public string Serial { get; init; } = "";
    public string Address { get; init; } = "";
    public string Reason { get; init; } = "";
    public DateTimeOffset CreatedAt { get; init; }
    /// <summary>Missing: for good.</summary>
    public DateTimeOffset? Until { get; init; }

    public bool IsActive(DateTimeOffset now) => Until is not { } end || end > now;

    public bool Concerns(PlayerTrace player) =>
        Same(Key, player.Key) || Same(Uid, player.Uid) || Same(Serial, player.Serial) || Same(Address, player.Address);

    private static bool Same(string banned, string seen) => banned.Length > 0 && banned.Equals(seen, StringComparison.OrdinalIgnoreCase);
}

/// <summary>What a joining player is recognised by.</summary>
public sealed record PlayerTrace(string Key, string Uid, string Serial, string Address);

/// <summary>Bans in a JSON file, so they work without a database too. Used only on the game thread.</summary>
public sealed class BanBook
{
    private readonly string file;
    private readonly List<Ban> bans;

    private BanBook(string file, List<Ban> bans)
    {
        this.file = file;
        this.bans = bans;
    }

    public IReadOnlyList<Ban> All => bans;

    /// <summary>A broken file stops the start: bans skipped silently would let everybody in.</summary>
    public static BanBook Load(string file)
    {
        try
        {
            return new BanBook(file, File.Exists(file) ? JsonSerializer.Deserialize<List<Ban>>(File.ReadAllText(file), Json.Options) ?? [] : []);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"{file}: {error.Message}", error);
        }
    }

    /// <summary>The ban of this player. Also remembers their account and computer, so changing the nick is not enough.</summary>
    public Ban? Find(PlayerTrace player, DateTimeOffset now)
    {
        int index = bans.FindIndex(ban => ban.IsActive(now) && ban.Concerns(player));
        if (index < 0)
        {
            return null;
        }

        Ban ban = bans[index];
        if (ban.Key != player.Key)
        {
            // Someone else behind the same address or computer: learn nothing from them.
            return ban;
        }

        Ban known = ban with
        {
            Uid = ban.Uid.Length > 0 ? ban.Uid : player.Uid,
            Serial = ban.Serial.Length > 0 ? ban.Serial : player.Serial,
        };
        if (known != ban)
        {
            bans[index] = known;
            Save();
        }

        return known;
    }

    public void Add(Ban ban)
    {
        bans.Add(ban);
        Save();
    }

    public Ban? Remove(string id)
    {
        Ban? ban = bans.Find(item => item.Id == id);
        if (ban is not null)
        {
            bans.Remove(ban);
            Save();
        }

        return ban;
    }

    private void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(bans, Json.Options));
        File.Move(file + ".tmp", file, overwrite: true);
    }
}
