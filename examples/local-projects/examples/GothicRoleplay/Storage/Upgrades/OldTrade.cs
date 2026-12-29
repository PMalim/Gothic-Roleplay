using System.Text.Json.Nodes;

namespace GothicRoleplay.Storage;

/// <summary>
/// Trade as written when goods belonged to a character. Now a market has them (markets.json) and a dialogue opens it with
/// the action "market".
/// </summary>
public static class OldTrade
{
    /// <summary>
    /// "goods" of a character, "trade" in actions and rewards, the requirements "canTrade" and "hasGoods", fields of trade
    /// rules.
    /// </summary>
    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "goods", "trade", "canTrade", "hasGoods", "minimumScore", "restockHours", "extraGoods",
    };

    public static bool RemoveFrom(JsonNode? node)
    {
        bool hasChanged = false;
        if (node is JsonArray list)
        {
            foreach (JsonNode? item in list)
            {
                hasChanged |= RemoveFrom(item);
            }
        }
        else if (node is JsonObject fields)
        {
            foreach ((string name, JsonNode? value) in fields.ToArray())
            {
                hasChanged |= Names.Contains(name) ? fields.Remove(name) : RemoveFrom(value);
            }
        }

        return hasChanged;
    }
}
