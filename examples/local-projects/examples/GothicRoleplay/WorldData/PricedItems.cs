using GothicRoleplay.Items;

namespace GothicRoleplay.WorldData;

/// <summary>Items of the game with the values changed in items.json.</summary>
public static class PricedItems
{
    public static IReadOnlyDictionary<string, ItemInfo> Of(IReadOnlyDictionary<string, ItemInfo> game, IReadOnlyDictionary<string, ItemDefinition> ours)
    {
        var goods = new Dictionary<string, ItemInfo>(game, StringComparer.OrdinalIgnoreCase);
        foreach ((string item, ItemDefinition definition) in ours)
        {
            if (definition.Value is { } value && goods.TryGetValue(item, out ItemInfo? info))
            {
                goods[item] = info with { Value = value };
            }
        }

        return goods;
    }
}
