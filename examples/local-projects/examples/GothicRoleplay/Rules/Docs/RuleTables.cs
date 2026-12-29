using System.Text;
using GothicRoleplay.Characters.Day;

namespace GothicRoleplay.Rules.Docs;

/// <summary>
/// Tables of requirements, actions and routine objects for docs/dialogi-i-npc.md. Made from the code, so they always agree
/// with it.
/// </summary>
public static class RuleTables
{
    public static IReadOnlyDictionary<string, string> All => new Dictionary<string, string>
    {
        ["requirements"] = Table(Tr("requirement"), Requirement.Kinds),
        ["actions"] = Table(Tr("action"), StoryActions.Kinds),
        ["objects"] = Objects(),
    };

    /// <summary>Puts tables between the markers &lt;!-- name --&gt; and &lt;!-- /name --&gt;.</summary>
    public static string Fill(string document)
    {
        foreach ((string name, string table) in All)
        {
            string open = $"<!-- {name} -->";
            string close = $"<!-- /{name} -->";
            int start = document.IndexOf(open, StringComparison.Ordinal);
            int end = document.IndexOf(close, StringComparison.Ordinal);
            if (start < 0 || end < start)
            {
                throw new InvalidDataException($"The markers {open} and {close} are missing.");
            }

            document = $"{document[..(start + open.Length)]}\n{table}{document[end..]}";
        }

        return document;
    }

    private static string Table<T>(string title, IEnumerable<RuleKind<T>> kinds)
    {
        var text = new StringBuilder(Tr($"| {title} | meaning | example |\n|---|---|---|\n"));
        foreach (RuleKind<T> kind in kinds)
        {
            text.Append($"| `{kind.Name}` | {kind.Help} | `\"{kind.Name}\": {kind.Example}` |\n");
        }

        return text.ToString();
    }

    private static string Objects()
    {
        var text = new StringBuilder(Tr("| `mob` | object in the game | what the character gets in the hand |\n|---|---|---|\n"));
        foreach ((string scheme, DayObject thing) in DayThings.Objects)
        {
            text.Append($"| `{scheme}` | {thing.Name} | {string.Join(", ", thing.Items)} |\n");
        }

        return text.ToString();
    }
}
