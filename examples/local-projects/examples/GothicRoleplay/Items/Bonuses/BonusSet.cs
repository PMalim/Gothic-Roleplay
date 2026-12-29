namespace GothicRoleplay.Items;

public sealed class ActiveBonus
{
    public required string Key { get; init; }
    public required BonusDefinition Definition { get; init; }
    /// <summary>The item it started from (the icon on the screen).</summary>
    public required string Item { get; init; }
    public TimeSpan EndsAt { get; internal set; }
    public int Stacks { get; internal set; } = 1;
}

/// <summary>Bonuses working on one player.</summary>
public sealed class BonusSet
{
    private readonly List<ActiveBonus> active = [];
    private double health;
    private double mana;

    public IReadOnlyList<ActiveBonus> Active => active;

    /// <summary>Bonuses without an end, e.g. gifts of a god. Death does not take them.</summary>
    public IReadOnlyList<BonusDefinition> Lasting { get; set; } = [];

    public void Add(string key, BonusDefinition definition, string item, double seconds, TimeSpan now)
    {
        TimeSpan duration = TimeSpan.FromSeconds(seconds);
        ActiveBonus? known = active.Find(bonus => bonus.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (known is null)
        {
            active.Add(new ActiveBonus { Key = key, Definition = definition, Item = item, EndsAt = now + duration });
            return;
        }

        if (definition.Stacking == BonusStacking.Extend)
        {
            TimeSpan longest = now + TimeSpan.FromSeconds(BonusDefinition.LongestSeconds);
            TimeSpan extended = known.EndsAt + duration;
            known.EndsAt = extended < longest ? extended : longest;
            return;
        }

        if (definition.Stacking == BonusStacking.Stack)
        {
            known.Stacks = Math.Min(definition.MaxStacks, known.Stacks + 1);
        }

        // A short dose must not cut a long one.
        known.EndsAt = now + duration > known.EndsAt ? now + duration : known.EndsAt;
    }

    public bool Expire(TimeSpan now) => active.RemoveAll(bonus => now >= bonus.EndsAt) > 0;

    public bool End(string? key) => active.RemoveAll(bonus =>
        key is null ? bonus.Definition.Harmful : bonus.Key.Equals(key, StringComparison.OrdinalIgnoreCase)) > 0;

    public bool Clear()
    {
        bool any = active.Count > 0;
        active.Clear();
        health = 0;
        mana = 0;
        return any;
    }

    public int SumOf(PlayerAttribute attribute) =>
        (int)Sum(bonus => bonus.Attributes.GetValueOrDefault(attribute));

    public IReadOnlySet<string> Overlays => Distinct(bonus => bonus.Definition.Overlay);

    public IReadOnlySet<string> Visuals => Distinct(bonus => bonus.Definition.Visual);

    /// <summary>Damage after bonuses; never negative.</summary>
    public int Dealt(int damage) => Change(damage, (int)Sum(bonus => bonus.DamageDealt));

    public int Taken(int damage) => Change(damage, (int)Sum(bonus => bonus.DamageTaken));

    public double StaminaPerSecond => Sum(bonus => bonus.StaminaPerSecond);

    /// <summary>Whole points of health and mana gained since the last time.</summary>
    public (int Health, int Mana) Regenerate(TimeSpan elapsed)
    {
        health += Sum(bonus => bonus.HealthPerSecond) * elapsed.TotalSeconds;
        mana += Sum(bonus => bonus.ManaPerSecond) * elapsed.TotalSeconds;
        var whole = ((int)health, (int)mana);
        health -= whole.Item1;
        mana -= whole.Item2;
        return whole;
    }

    private double Sum(Func<BonusDefinition, double> part) => active.Sum(bonus => part(bonus.Definition) * bonus.Stacks) + Lasting.Sum(part);

    private static int Change(int damage, int percent) =>
        (int)Math.Round(damage * Math.Max(0, 100 + percent) / 100.0, MidpointRounding.AwayFromZero);

    private HashSet<string> Distinct(Func<ActiveBonus, string?> name) =>
        [.. active.Select(name).OfType<string>().Select(value => value.ToUpperInvariant())];
}
