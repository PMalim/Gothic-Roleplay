using System.Text.Json.Serialization;

namespace GothicRoleplay.Items;

/// <summary>What is made, from what, at which station and how long.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RecipeDefinition
{
    public string Name { get; init; } = "";
    public string Station { get; init; } = "";
    public string Item { get; init; } = "";
    public int Amount { get; init; } = 1;
    /// <summary>Items used up by one making and their amounts.</summary>
    public Dictionary<string, int> Needs { get; init; } = [];
    public double Seconds { get; init; } = 5;
    public Dictionary<PlayerAttribute, int> Requires { get; init; } = [];

    internal void Check(string where, ItemBook book)
    {
        if (Name.Length == 0 || Item.Length == 0 || Amount is < 1 or > 1000 || Seconds is < 1 or > 600)
        {
            throw new InvalidDataException(Tr($"{where}: needs 'name', 'item', 'amount' from 1 to 1000 and 'seconds' from 1 to 600."));
        }

        if (!book.Stations.ContainsKey(Station))
        {
            throw new InvalidDataException(Tr($"{where}: there is no station '{Station}'."));
        }

        if (Needs.Count == 0 || Needs.Any(need => need.Key.Length == 0 || need.Value is < 1 or > 1000))
        {
            throw new InvalidDataException(Tr($"{where}: 'needs' must have at least one item, each from 1 to 1000 pieces."));
        }
    }
}
