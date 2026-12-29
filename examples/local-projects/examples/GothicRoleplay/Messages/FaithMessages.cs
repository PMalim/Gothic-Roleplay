using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>Client → server: the player kneels at a statue of the world.</summary>
[Message(74)]
public sealed record ShrineMessage();

/// <summary>
/// The window at a shrine. Follows: the name of the god the player follows, empty: none. PrayerMillis: longer than zero while
/// the player prays. An empty Name closes the window.
/// </summary>
[Message(75)]
public sealed record FaithMessage(
    string Name,
    string Title,
    string Text,
    string Style,
    string Follows,
    bool IsFollower,
    int Faith,
    int Most,
    int PrayersLeft,
    int Stamina,
    int PrayerMillis,
    string Blessing,
    string[] PerkNames,
    string[] PerkEffects,
    int[] PerkFaith);

/// <summary>Client → server: "pray", "follow", "abandon", "stop" or "close".</summary>
[Message(76)]
public sealed record FaithActionMessage(string Action);
