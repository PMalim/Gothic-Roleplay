namespace GothicRoleplay.Life;

/// <summary>A rented room and a horse.</summary>
public sealed partial class PlayerLife
{
    private const string HorsePrefix = Prefix + "horse/";
    private const string FedFact = Prefix + "horse-fed";

    /// <summary>Until when the room is paid for; null: it is not rented.</summary>
    public DateTimeOffset? RentedUntil(string room, DateTimeOffset now)
    {
        int minutes = memory.Recall(RoomFact(room));
        DateTimeOffset until = DateTimeOffset.UnixEpoch.AddMinutes(minutes);
        return minutes > 0 && until > now ? until : null;
    }

    public void Rent(string room, double hours, DateTimeOffset now)
    {
        DateTimeOffset from = RentedUntil(room, now) ?? now;
        memory.Remember(RoomFact(room), (int)(from.AddHours(hours) - DateTimeOffset.UnixEpoch).TotalMinutes, now);
    }

    /// <summary>The key of the character that is the player's horse; empty: none. A player has one.</summary>
    public string Horse => memory.Entries
        .FirstOrDefault(entry => entry.Value > 0 && entry.Fact.StartsWith(HorsePrefix, StringComparison.OrdinalIgnoreCase))?.Fact[HorsePrefix.Length..] ?? "";

    public void TakeHorse(string npc, DateTimeOffset now)
    {
        LoseHorse();
        memory.Remember(HorsePrefix + npc, 1, now);
        FeedHorse(now);
    }

    public void LoseHorse()
    {
        memory.ForgetAll(HorsePrefix);
        memory.Forget(FedFact);
    }

    public void FeedHorse(DateTimeOffset now) => memory.Remember(FedFact, 1, now);

    public bool IsHorseHungry(DateTimeOffset now) =>
        Horse.Length > 0 && (memory.ChangedAt(FedFact) is not { } fed || (now - fed).TotalHours >= rules.Stable.HungryAfterHours);

    private static string RoomFact(string room) => $"{Prefix}room/{room}";
}
