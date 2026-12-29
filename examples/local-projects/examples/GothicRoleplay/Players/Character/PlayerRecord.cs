using GothicRoleplay.Items;
using GothicRoleplay.Players.Diary;
using GothicRoleplay.Players.Looks;

namespace GothicRoleplay.Players;

/// <summary>The saved state of a player: what the database reads and writes.</summary>
public sealed record PlayerRecord
{
    public required string Key { get; init; }
    public required string Nickname { get; init; }
    public required string Guild { get; init; }
    public required string World { get; init; }
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    public float Angle { get; init; }
    /// <summary>Zero: unconscious, or a character that has not entered the world yet.</summary>
    public int Health { get; init; }
    /// <summary>Null: not saved yet, so full.</summary>
    public float? Stamina { get; init; }
    public long PlaySeconds { get; init; }
    public string Description { get; init; } = "";
    /// <summary>Id of the home from prologue.json; null: a new character who has not said it yet, empty: from before the prologue.</summary>
    public string? Home { get; init; }
    public string? Calling { get; init; }
    /// <summary>The account and the look are saved by choosing a character and not by the autosave.</summary>
    public long? AccountId { get; init; }
    public CharacterLook? Look { get; init; }
    /// <summary>Null: not saved yet (when loading) or unknown (when saving; the database then keeps the previous one).</summary>
    public PlayerInventory? Inventory { get; init; }
    public IReadOnlyList<KnownPerson> People { get; init; } = [];
    public IReadOnlyList<NpcBond> Npcs { get; init; } = [];
    public IReadOnlyDictionary<string, int> Communities { get; init; } = new Dictionary<string, int>();
    public IReadOnlyList<string> Vendettas { get; init; } = [];
    public IReadOnlyList<string> Recipes { get; init; } = [];
    /// <summary>Key of a mission → whether it is finished.</summary>
    public IReadOnlyDictionary<string, bool> Missions { get; init; } = new Dictionary<string, bool>();
    public IReadOnlyList<MemoryEntry> Memory { get; init; } = [];
    public IReadOnlyDictionary<PlayerAttribute, int> Raised { get; init; } = new Dictionary<PlayerAttribute, int>();
    public IReadOnlyDictionary<string, double> GrudgeHours { get; init; } = new Dictionary<string, double>();
    /// <summary>Changes to add to the diary; loading does not read them.</summary>
    public IReadOnlyList<DiaryEntry> Diary { get; init; } = [];
    /// <summary>Changed in the panel while the player is away, so it is not a visit.</summary>
    public bool IsAway { get; init; }

    /// <summary>Created in the lobby and never played, so it has no place and no health yet.</summary>
    public bool IsUntouched => Health <= 0 && PlaySeconds == 0;
}
