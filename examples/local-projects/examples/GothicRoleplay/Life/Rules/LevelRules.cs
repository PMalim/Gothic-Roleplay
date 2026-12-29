using System.Text.Json.Serialization;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules.levels: how experience turns into levels and learning points.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LevelRules
{
    /// <summary>The first level costs this much, and every next one this much more than the one before.</summary>
    public int Step { get; init; } = 500;
    /// <summary>Learning points for a level.</summary>
    public int Points { get; init; } = 10;
    /// <summary>Health for a level.</summary>
    public int Health { get; init; } = 10;
    public int Highest { get; init; } = 40;
    /// <summary>Experience for one piece of work at a station, e.g. at the anvil.</summary>
    public int Craft { get; init; } = 5;

    /// <summary>All experience needed to be on this level.</summary>
    public int ExperienceFor(int level) => (int)Math.Min(int.MaxValue, Step * (long)level * (level + 1) / 2);

    public int LevelAt(int experience)
    {
        int level = 0;
        while (level < Highest && experience >= ExperienceFor(level + 1))
        {
            level++;
        }

        return level;
    }

    internal void Check() => LifeCheck.Demand(
        Step >= 1 && Points >= 0 && Health >= 0 && Highest >= 1 && Craft >= 0,
        Tr("rules.levels: 'step' and 'highest' must be at least 1, the rest not negative"));
}
