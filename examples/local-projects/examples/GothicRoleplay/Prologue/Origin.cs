namespace GothicRoleplay.Prologue;

/// <summary>What the player answered in the prologue.</summary>
public sealed record Origin(string HomeId, HomeDefinition Home, string CallingId, CallingDefinition Calling);
