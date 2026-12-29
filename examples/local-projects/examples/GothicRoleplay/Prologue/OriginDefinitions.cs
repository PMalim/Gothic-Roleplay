using GothicRoleplay.Generation;
using GothicRoleplay.Items;

namespace GothicRoleplay.Prologue;

/// <summary>An answer to "where are you from?": the group a character starts with and what they gain from it for good.</summary>
public sealed class HomeDefinition
{
    /// <summary>Shown in the character window, e.g. "Farm near the city".</summary>
    public string Name { get; init; } = "";
    /// <summary>What the player answers.</summary>
    public string Player { get; init; } = "";
    /// <summary>What the paladin says to that.</summary>
    public string Reply { get; init; } = "";
    /// <summary>Guild at the start; empty: the default one.</summary>
    public string Guild { get; init; } = "";
    /// <summary>Community → reputation at the start.</summary>
    public Dictionary<string, int> Reputation { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Attributes raised for good.</summary>
    public Dictionary<PlayerAttribute, int> Raise { get; init; } = [];
    public OriginPerks Perks { get; init; } = new();
    /// <summary>Where the paladins take the character; null: where every player appears.</summary>
    public PointDef? Arrival { get; init; }
}

/// <summary>An answer to "who are you?": the items and skills a character starts with.</summary>
public sealed class CallingDefinition
{
    public string Name { get; init; } = "";
    public string Player { get; init; } = "";
    public string Reply { get; init; } = "";
    public List<StartItem> Items { get; init; } = [];
    public Dictionary<PlayerAttribute, int> Raise { get; init; } = [];
    /// <summary>Recipes known from the start.</summary>
    public List<string> Recipes { get; init; } = [];
}

/// <summary>What is said during the prologue apart from the answers.</summary>
public sealed class PrologueScene
{
    /// <summary>No: a new character enters the world at once, with the items from settings.json.</summary>
    public bool Enabled { get; init; } = true;
    /// <summary>Name of the paladin who asks.</summary>
    public string Captain { get; init; } = "";
    /// <summary>What the paladin says before the questions, line by line.</summary>
    public List<string> Greeting { get; init; } = [];
    public string AskHome { get; init; } = "";
    public string AskCalling { get; init; } = "";
    public List<string> Farewell { get; init; } = [];
    /// <summary>What the character wears during the prologue. It disappears afterwards.</summary>
    public StartItem Clothes { get; init; } = new();
}
