using GothicRoleplay.WorldData;

namespace GothicRoleplay.Items.Gear;

/// <summary>An item whose numbers we changed.</summary>
public sealed record ChangedGear(string Item, GearStats Game, GearStats Ours);

/// <summary>Equipped items from items.json: what the game says about them and what we do.</summary>
public sealed class GearBook
{
    private readonly Dictionary<string, ChangedGear> changed = new(StringComparer.OrdinalIgnoreCase);

    public GearBook(IReadOnlyDictionary<string, ItemInfo> game, IReadOnlyDictionary<string, ItemDefinition> ours)
    {
        foreach ((string item, ItemDefinition definition) in ours)
        {
            if (definition.HasStats && game.GetValueOrDefault(item) is { IsWorn: true } info)
            {
                GearStats stats = info.Gear ?? new GearStats();
                changed[item] = new ChangedGear(item, stats, stats.With(definition));
            }
        }
    }

    public IReadOnlyCollection<ChangedGear> All => changed.Values;

    public bool IsEmpty => changed.Count == 0;

    public ChangedGear? Find(string? item) => item is null ? null : changed.GetValueOrDefault(item);

    /// <summary>The rune or scroll of this spell; first among those somebody has at hand.</summary>
    public ChangedGear? OfSpell(int spell, IEnumerable<string> ready) =>
        ready.Select(Find).FirstOrDefault(gear => gear?.Game.Spell == spell)
        ?? changed.Values.FirstOrDefault(gear => gear.Game.Spell == spell);

    /// <summary>How much more than in the game the worn things protect.</summary>
    public int ExtraProtection(IEnumerable<string> worn, DamageKind kind) =>
        worn.Select(Find).OfType<ChangedGear>().Sum(gear => gear.Ours.Against(kind) - gear.Game.Against(kind));
}
