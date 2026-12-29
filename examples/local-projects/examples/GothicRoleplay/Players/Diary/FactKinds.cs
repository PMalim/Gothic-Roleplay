using GothicRoleplay.Life;

namespace GothicRoleplay.Players.Diary;

/// <summary>Everyday life keeps its numbers among remembered facts; in the diary each has a name of its own.</summary>
public static class FactKinds
{
    /// <summary>These change by themselves every second.</summary>
    private static readonly string[] Silent = ["food", "jail", "ailment/", "horse-fed", "prayers"];

    /// <returns>Null: not worth writing down.</returns>
    public static (string Kind, string Subject)? Of(string fact)
    {
        if (!fact.StartsWith(PlayerLife.Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return (DiaryKinds.Fact, fact);
        }

        string name = fact[PlayerLife.Prefix.Length..];
        if (Silent.Any(silent => name.StartsWith(silent, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        // "fine/FAC_LOBART" → "fine" and "FAC_LOBART".
        int slash = name.IndexOf('/');
        return slash < 0 ? (name, "") : (name[..slash], name[(slash + 1)..]);
    }
}
