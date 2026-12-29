using GothicOnline.Network;

namespace GothicRoleplay;

// Typed client protocol (tools/ProtocolGen -> gamemodes/GothicRoleplay/protocol.g.nut, read by npc/overlay).

/// <summary>Turns the preview of trees above the heads of NPCs on or off (/bt view).</summary>
[Message(1)]
public sealed record NpcDebugModeMessage(bool Enabled);

/// <summary>State of one NPC for the 3D preview: who it is, the active branch of its tree, activity and needs.</summary>
[Message(2)]
public sealed record NpcDebugMessage(int Npc, string Title, string Path, string State, string Needs, ColorRgb Color);

/// <summary>A line above the head of an NPC for <c>Millis</c> ms.</summary>
[Message(3)]
public sealed record NpcSayMessage(int Npc, string Text, int Millis);

/// <summary>Server → the client leading this NPC: what it wears (empty: nothing), once the orders to put it on are done (npc/movement/body/outfit.nut).</summary>
[Message(63)]
public sealed record NpcOutfitMessage(int Npc, string Armor, string Weapon);

/// <summary>Opens (true) or closes the CEF tree editor of the client (/editor; client: npc/editor, key F4).</summary>
[Message(4)]
public sealed record NpcEditorMessage(bool Open);

/// <summary>Client → server: the player addresses the NPC they look at (left Ctrl; npc/overlay).</summary>
[Message(5)]
public sealed record NpcTalkMessage(bool Hello);
