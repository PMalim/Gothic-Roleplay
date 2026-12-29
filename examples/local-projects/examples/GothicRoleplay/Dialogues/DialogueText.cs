using System.Text.RegularExpressions;

namespace GothicRoleplay.Dialogues;

/// <summary>
/// Puts names into a line: {player}, {name}, {label}, {place}, {leader} and {left:mission-id}, which is what the mission still needs.
/// </summary>
public static partial class DialogueText
{
    public static string Fill(string text, DialogueSpeaker speaker, string player, Func<string, string>? leftOf = null)
    {
        string filled = text
            .Replace("{name}", speaker.Name)
            .Replace("{label}", speaker.Label)
            .Replace("{place}", speaker.Place)
            .Replace("{leader}", speaker.Leader)
            .Replace("{player}", player);
        return Left().Replace(filled, match => leftOf?.Invoke(match.Groups[1].Value) ?? "");
    }

    /// <summary>Missions whose missing things this line tells.</summary>
    public static IEnumerable<string> MissionsIn(string text) => Left().Matches(text).Select(match => match.Groups[1].Value);

    [GeneratedRegex(@"\{left:([^}]+)\}")]
    private static partial Regex Left();
}
