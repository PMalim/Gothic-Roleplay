namespace GothicRoleplay.Relations;

/// <summary>How a community or a person sees the player: points from -100 to 100 and what follows from them.</summary>
public readonly record struct Standing(int Score, Attitude Attitude);
