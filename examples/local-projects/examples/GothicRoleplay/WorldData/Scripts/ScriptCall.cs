namespace GothicRoleplay.WorldData;

/// <summary>
/// One function call in a script with its constant arguments (int or string; null: a value counted in the game). Block: how
/// many conditions stand in the code before it, so which "if" block it is.
/// </summary>
internal sealed record ScriptCall(string Function, IReadOnlyList<object?> Arguments, int Block);

/// <summary>A value assigned in the body of an instance, e.g. "C_NPC.GUILD" = 4.</summary>
/// <param name="From">The variable it was copied from, e.g. "C_ITEM.VALUE"; null: a number or text given directly.</param>
internal sealed record ScriptAssignment(string Field, int Index, object? Value, string? From = null, int FromIndex = 0);
