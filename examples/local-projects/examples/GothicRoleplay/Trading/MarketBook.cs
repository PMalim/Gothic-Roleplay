using System.Text.Json.Serialization;
using GothicRoleplay.Rules;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Trading;

/// <summary>behaviors/markets.json: all markets. The key is the id used by the action "market" of a dialogue.</summary>
public sealed class MarketBook
{
    public const string FileName = "markets.json";

    // Filled in place, because a dictionary made by the reader would be case-sensitive.
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, MarketDefinition> Markets { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public MarketDefinition? Find(string market) => Markets.GetValueOrDefault(market);

    /// <param name="priced">Items from the game and their worth; empty: the world is not mapped, so names cannot be checked.</param>
    public void Check(IReadOnlyDictionary<string, ItemInfo> priced)
    {
        foreach ((string id, MarketDefinition market) in Markets)
        {
            void Demand(bool isMet, string problem)
            {
                if (!isMet)
                {
                    throw new InvalidDataException(Tr($"market '{id}': {problem}."));
                }
            }

            Demand(market.Name.Length > 0, Tr("the name ('name') is missing"));
            Demand(market.RestockMinutes >= 1, Tr("'restockMinutes' must be at least 1"));
            foreach ((string item, MarketItem goods) in market.Items)
            {
                Demand(goods.Amount >= 1, Tr($"'{item}' needs at least one piece"));
                Demand(goods.Minutes is null or >= 1, Tr($"'{item}' must come back after at least one minute"));
                Demand(priced.Count == 0 || priced.ContainsKey(item), Tr($"there is no item '{item}'{RuleCatalog.Hint(item, priced.Keys)}"));
                Demand(priced.Count == 0 || priced[item].HasPrice, Tr($"'{item}' has no price in the game, so it cannot be traded"));
            }
        }
    }

    public void CheckLinks(IReadOnlyCollection<string> fields, IReadOnlyCollection<string> communities)
    {
        foreach (MarketDefinition market in Markets.Values)
        {
            RuleCatalog.Demand(market.Field.Length > 0 ? [market.Field] : [], fields, Tr("field"));
            RuleCatalog.Demand(market.Community.Length > 0 ? [market.Community] : [], communities, Tr("community"));
        }
    }

    /// <summary>Markets a player has no way to reach. Not an error: the dialogue is often made after the market.</summary>
    public IEnumerable<string> Warnings(IReadOnlyCollection<StoryActions> actions) => Markets
        .Where(market => !actions.Any(action => action.Opens(market.Key)))
        .Select(market => Tr($"Nobody opens '{market.Value.Name}': add the action 'market' to a dialogue."));
}
