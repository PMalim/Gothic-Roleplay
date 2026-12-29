using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;

namespace GothicRoleplay;

/// <summary>Prices and goods of markets after a raid, on good soil and with half-empty shelves.</summary>
public sealed partial class Gamemode
{
    private int AvailableOf(string item, string marketId, MarketDefinition market)
    {
        int amount = StockOf(marketId).AmountOf(item, market, server.Clock.Elapsed);
        return ShortageOf(market.Community) is { } shortage ? (int)Math.Ceiling(amount * shortage.GoodsLeft) : amount;
    }

    private int BuyingPrice(Player player, ItemInfo info, string item, string marketId, MarketDefinition market, bool isFriend)
    {
        int usual = market.Items.GetValueOrDefault(item)?.Amount ?? 0;
        double factor = MarketPrices.OfShelf(StockOf(marketId).AmountOf(item, market, server.Clock.Elapsed), usual);
        if (market.Field.Length > 0 && MarketPrices.IsFood(item) && Book.Fields.GetValueOrDefault(market.Field)?.Work is not null)
        {
            factor *= MarketPrices.OfSoil(SoilOf(market.Field).Value);
        }

        factor *= ShortageOf(market.Community)?.Prices ?? 1;
        factor *= EventPrices(market.Community);
        int value = Math.Max(1, (int)Math.Round(info.Value * factor));
        int price = director.Content.Settings.Trade.PriceToBuy(value, isFriend, PerksOf(player));
        // Nobody earns by carrying the same thing back.
        return Math.Max(price, SellingPrice(player, item, isFriend, market) + 1);
    }

    /// <summary>Whoever owes the community a fine does not shop there.</summary>
    private bool IsServed(Player player, MarketDefinition market)
    {
        if (market.Community.Length == 0 || LifeOf(player)?.FineIn(market.Community) is not > 0)
        {
            return true;
        }

        Notify(player, Tr("Nobody here trades with you until you pay your fine."));
        return false;
    }
}
