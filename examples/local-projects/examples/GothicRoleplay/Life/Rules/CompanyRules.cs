using System.Text.Json.Serialization;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules.guilds: guilds made by players.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CompanyRules
{
    public int Price { get; init; } = 300;
    public int Level { get; init; } = 2;
    public int Members { get; init; } = 20;
    /// <summary>Which part (0-1) of the reputation a member earns also counts for the guild.</summary>
    public double Share { get; init; } = 0.25;
    /// <summary>The good name of a guild never gives a member more than this.</summary>
    public int Most { get; init; } = 20;

    internal void Check() => LifeCheck.Demand(
        Price >= 0 && Level >= 0 && Members >= 1 && Share is >= 0 and <= 1 && Most >= 0,
        Tr("rules.guilds: 'members' at least 1, 'share' from 0 to 1, the rest not negative"));
}

/// <summary>life.json, rules.board: notices and letters.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record NoticeRules
{
    /// <summary>Notices of one player at a time.</summary>
    public int Most { get; init; } = 3;
    /// <summary>After this many days a notice falls off and the gold returns.</summary>
    public int Days { get; init; } = 7;
    /// <summary>Gold for sending a letter.</summary>
    public int Stamp { get; init; } = 2;

    internal void Check() => LifeCheck.Demand(Most >= 1 && Days >= 1 && Stamp >= 0, Tr("rules.board: 'most' and 'days' must be at least 1, 'stamp' not negative"));
}

/// <summary>life.json, rules.stable: horses of players.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record StableRules
{
    /// <summary>What a horse eats.</summary>
    public List<string> Food { get; init; } = [];
    /// <summary>A horse not fed for this many real hours stays in the stable until it eats.</summary>
    public double HungryAfterHours { get; init; } = 24;

    internal void Check() => LifeCheck.Demand(HungryAfterHours > 0, Tr("rules.stable: 'hungryAfterHours' must be greater than zero"));
}
