using System.Text.Json;
using GothicRoleplay.Characters;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Generation;

/// <summary>
/// The whole content of the world: settings, places, behaviours, characters, missions, crafting and trees. Loaded from the
/// database at the start and after every change; a broken version is rejected as a whole (the old one goes on) and the error
/// goes to the log and the chat of administrators.
/// </summary>
public sealed partial class BehaviorContent
{
    /// <summary>The texts it was made from.</summary>
    public required ContentSet Source { get; init; }
    public required Settings Settings { get; init; }
    /// <summary>Ready blocks of behaviours.</summary>
    public required BlockBook Blocks { get; init; }
    /// <summary>Ready plans of a day.</summary>
    public required RoutineBook Routines { get; init; }
    public required PlaceBook Places { get; init; }
    public required TreeLibrary Trees { get; init; }
    public required WorldData.KhorinisMap Khorinis { get; init; }
    public required WorldData.GroupRules Groups { get; init; }
    public required Dialogues.DialogueBook Dialogues { get; init; }
    public required Missions.MissionBook Missions { get; init; }
    public required Trading.MarketBook Markets { get; init; }
    /// <summary>Work, hunting, crime, rooms, horses and raids.</summary>
    public required Life.LifeBook Life { get; init; }
    /// <summary>Borders of farms and fields drawn on the map.</summary>
    public required Areas.AreaBook Areas { get; init; }
    /// <summary>Objects placed with the F4 editor.</summary>
    public required Building.BuiltBook Built { get; init; }
    /// <summary>The first scene of a new character and where characters come from.</summary>
    public required Prologue.PrologueBook Prologue { get; init; }
    public required Items.ItemBook Items { get; init; }
    /// <summary>All items of the game, with our prices.</summary>
    public required IReadOnlyDictionary<string, WorldData.ItemInfo> Goods { get; init; }
    /// <summary>Weapons, armour and runes whose numbers we changed.</summary>
    public required Items.Gear.GearBook Gear { get; init; }
    public required Items.StationMap Stations { get; init; }
    public required Life.StoreBook Stores { get; init; }
    /// <summary>Own characters from npcs/.</summary>
    public required Npcs.NpcBook Npcs { get; init; }
    /// <summary>Names known to this content, e.g. to check requirements.</summary>
    public required Rules.RuleCatalog Catalog { get; init; }

    /// <summary>Things that loaded but lack something.</summary>
    public IReadOnlyList<string> Warnings =>
    [
        .. GothicRoleplay.Dialogues.DialogueCheck.Warnings(Dialogues),
        .. GothicRoleplay.Missions.MissionCheck.Warnings(Missions, [.. Dialogues.AllActions]),
        .. Markets.Warnings([.. Dialogues.AllActions]),
        .. GothicRoleplay.Missions.FieldCheck.Warnings(Missions, Khorinis.Residents),
    ];

    /// <summary>A profession, a faction or a community, and not the key of one character.</summary>
    public bool IsGroup(string who) => NameOfGroup(who) is not null;

    public string? NameOfGroup(string who) =>
        Settings.Communities.FirstOrDefault(community => community.Key.Equals(who, StringComparison.OrdinalIgnoreCase)).Value?.Label
        ?? Blocks.Professions.GetValueOrDefault(who)?.Name
        ?? Settings.Factions.Keys.FirstOrDefault(faction => faction.Equals(who, StringComparison.OrdinalIgnoreCase));
}
