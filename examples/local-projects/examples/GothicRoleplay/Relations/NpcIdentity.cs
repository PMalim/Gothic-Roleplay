namespace GothicRoleplay.Relations;

/// <summary>Who an NPC is to the relations. No community: an animal or somebody on their own.</summary>
public sealed record NpcIdentity(string Key, string Name, string Label, string Community, string Faction);
