namespace GothicRoleplay.Items;

/// <summary>State of a player for items: attributes without extras, bonuses, the item in use and cooldowns.</summary>
internal sealed class PlayerSheet(IReadOnlyDictionary<PlayerAttribute, int> basis)
{
    private readonly Dictionary<string, TimeSpan> readyAt = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Attributes from joining the game. Permanent raises and bonuses are added on top, so taking them off is never wrong.
    /// </summary>
    public IReadOnlyDictionary<PlayerAttribute, int> Basis { get; } = basis;
    public BonusSet Bonuses { get; } = new();
    public ItemUse? Use { get; set; }
    public Position UsedAt { get; set; }
    public HashSet<string> Overlays { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Visuals { get; } = new(StringComparer.OrdinalIgnoreCase);

    public int ValueOf(PlayerAttribute attribute, IReadOnlyDictionary<PlayerAttribute, int> raised) =>
        PlayerAttributes.Limit(
            attribute,
            Basis[attribute] + raised.GetValueOrDefault(attribute) + Bonuses.SumOf(attribute));

    public TimeSpan WaitFor(string cooldown, TimeSpan now) =>
        readyAt.TryGetValue(cooldown, out TimeSpan at) && at > now ? at - now : TimeSpan.Zero;

    public void StartCooldown(string cooldown, double seconds, TimeSpan now)
    {
        if (seconds > 0)
        {
            readyAt[cooldown] = now + TimeSpan.FromSeconds(seconds);
        }
    }
}
