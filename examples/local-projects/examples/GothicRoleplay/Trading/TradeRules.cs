using GothicRoleplay.Prologue;

namespace GothicRoleplay.Trading;

/// <summary>
/// settings.json, trade: how markets count prices from the worth of an item in the game. What is on them is told by
/// markets.json.
/// </summary>
public sealed class TradeRules
{
    public double Buy { get; init; } = 1;
    public double FriendBuy { get; init; } = 0.8;
    public double Sell { get; init; } = 0.15;
    public double FriendSell { get; init; } = 0.25;
    /// <summary>Beginnings of names of items markets do not buy.</summary>
    public List<string> NeverBuys { get; init; } = [];

    /// <summary>How much a player pays for a piece.</summary>
    public int PriceToBuy(int value, bool isFriend, OriginPerks perks) =>
        Math.Max(1, (int)Math.Ceiling(Math.Round(value * (isFriend ? FriendBuy : Buy) * perks.BuyPrice, 6)));

    /// <summary>How much a player gets for a piece, never more than they would pay; 0: not bought.</summary>
    public int PriceToSell(string item, int value, bool isFriend, OriginPerks perks)
    {
        if (value <= 0 || NeverBuys.Exists(prefix => item.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
        {
            return 0;
        }

        int price = (int)Math.Floor(value * (isFriend ? FriendSell : Sell) * perks.SellPrice);
        return Math.Min(price, PriceToBuy(value, isFriend, perks));
    }
}
