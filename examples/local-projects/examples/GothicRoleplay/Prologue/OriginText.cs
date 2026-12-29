using GothicRoleplay.Items;
using GothicRoleplay.Players;

namespace GothicRoleplay.Prologue;

/// <summary>Short lines telling the player what an answer gives, before it is chosen.</summary>
public static class OriginText
{
    /// <param name="guild">Name of the guild; empty: none.</param>
    /// <param name="nameOf">Community → its name.</param>
    public static string Of(HomeDefinition home, string guild, Func<string, string> nameOf)
    {
        var lines = new List<string>();
        if (guild.Length > 0)
        {
            lines.Add(Tr($"You belong to: {guild}"));
        }

        if (home.Reputation.Count > 0)
        {
            lines.Add(Tr($"Reputation: {string.Join(", ", home.Reputation.Select(group => $"{nameOf(group.Key)} {ItemText.Signed(group.Value)}"))}"));
        }

        lines.AddRange(Raised(home.Raise));
        lines.AddRange(home.Perks.Lines());
        return string.Join('\n', lines);
    }

    /// <param name="titleOf">Item → its name.</param>
    /// <param name="recipeOf">Recipe → its name.</param>
    public static string Of(CallingDefinition calling, bool isFemale, Func<string, string> titleOf, Func<string, string> recipeOf)
    {
        var lines = new List<string>();
        if (calling.Items.Count > 0)
        {
            lines.Add(Tr($"You have: {string.Join(", ", calling.Items.Select(item => Amount(titleOf(StartKit.For(item, isFemale)), item.Amount)))}"));
        }

        lines.AddRange(Raised(calling.Raise));
        if (calling.Recipes.Count > 0)
        {
            lines.Add(Tr($"You can make: {string.Join(", ", calling.Recipes.Select(recipeOf))}"));
        }

        return string.Join('\n', lines);
    }

    private static string Amount(string name, int amount) => amount > 1 ? $"{name} x{amount}" : name;

    private static IEnumerable<string> Raised(Dictionary<PlayerAttribute, int> raise) => raise.Count == 0
        ? []
        : [string.Join(", ", raise.Select(item => $"{PlayerAttributes.NameOf(item.Key)} {ItemText.Signed(item.Value)}"))];
}
