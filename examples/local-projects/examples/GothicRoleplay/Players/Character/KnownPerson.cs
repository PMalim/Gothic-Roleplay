namespace GothicRoleplay.Players;

/// <summary>Another player as seen by this one: the given name, the relation and a note.</summary>
public sealed record KnownPerson(string Key, string Name, string Relation, string Note);
