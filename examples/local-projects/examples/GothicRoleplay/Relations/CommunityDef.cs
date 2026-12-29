namespace GothicRoleplay.Relations;

/// <summary>settings.json → communities: a farm, a town or a camp. The player has one reputation with all of it.</summary>
public sealed class CommunityDef
{
    public string Label { get; init; } = "";
    /// <summary>Code of the kind, e.g. "farm" or "city". The word shown to players comes from the translation.</summary>
    public string Kind { get; init; } = "";
    /// <summary>Key of the character who leads it and takes its fines. Empty: everybody of the community does.</summary>
    public string Leader { get; init; } = "";
    /// <summary>Factions living there. Missing: the one named like the community.</summary>
    public List<string> Factions { get; init; } = [];
    /// <summary>Another community → the share of a reputation change that reaches it too (0..1).</summary>
    public Dictionary<string, double> Allies { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>False: enemies are attacked once they draw a weapon. True: as soon as they are seen.</summary>
    public bool AttackOnSight { get; init; }
    /// <summary>Where a player is told whose land this is. Empty: the community has no land of its own.</summary>
    public List<TerritoryArea> Territory { get; init; } = [];
}
