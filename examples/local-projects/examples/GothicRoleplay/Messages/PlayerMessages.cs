using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>
/// Who the player is, with the head and the face for the portrait: a client does not know the look of players it does not stream.
/// </summary>
[Message(12)]
public sealed record PlayerIdentityMessage(int Player, string Key, string Head, int Face);

/// <summary>Client → server: an utterance. The server counts the range (settings.json, speech).</summary>
[Message(13)]
public sealed record SpeechMessage(byte Mode, string Text);

[Message(14)]
public sealed record SpeechHeardMessage(int Player, byte Mode, string Text);

/// <summary>
/// Both ways: a name, a relation and a note given to another player. The client sends a change, the server returns the entry
/// from the database.
/// </summary>
[Message(15)]
public sealed record PersonMemoryMessage(string Key, string Name, string Relation, string Note);

[Message(16)]
public sealed record RelationsRequestMessage(bool Open);

/// <summary>
/// Answer for the relations window: places and NPCs met; arrays with the same beginning of the name have the same length.
/// </summary>
[Message(17)]
public sealed record RelationsMessage(
    string Guild,
    string[] PlaceNames,
    string[] PlaceKinds,
    short[] PlaceScores,
    string[] PlaceAttitudes,
    string[] NpcNames,
    string[] NpcLabels,
    string[] NpcPlaces,
    short[] NpcScores,
    string[] NpcAttitudes,
    string[] PersonNames,
    string[] PersonRelations,
    string[] PersonNotes);

/// <summary>The player has entered somebody's land. Kind and attitude are codes the client translates.</summary>
[Message(54)]
public sealed record TerritoryMessage(string Name, string Kind, string Attitude, short Score);

/// <summary>A short message on the player's screen (a bubble of the interface, not the chat).</summary>
[Message(29)]
public sealed record NoticeMessage(string Text);

/// <summary>Client → server: the player has lain down in a bed or is getting up.</summary>
[Message(66)]
public sealed record BedMessage(bool IsLying);

/// <summary>Stamina of the player, after every change by a whole point.</summary>
[Message(48)]
public sealed record StaminaMessage(int Value, int Maximum);
