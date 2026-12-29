namespace GothicRoleplay.Rules;

/// <summary>
/// The key of a character can be given whole or by its beginning: "bau_950" is "bau_950_lobart", but "npc:jan" is not
/// "npc:janek".
/// </summary>
public static class NpcKey
{
    public static bool Matches(string key, string start) =>
        start.Length > 0
        && key.StartsWith(start, StringComparison.OrdinalIgnoreCase)
        && (key.Length == start.Length || !char.IsLetterOrDigit(key[start.Length]) || !char.IsLetterOrDigit(start[^1]));
}
