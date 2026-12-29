using GothicOnline.Network;
using GothicRoleplay.Players;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;

namespace GothicRoleplay;

/// <summary>
/// A market opened during a talk with an NPC. The server decides about prices, goods and gold, the client only asks.
/// </summary>
public sealed partial class Gamemode
{
    private const string Gold = "ITMI_GOLD";
    private const int TradeLimit = 1000;

    private static readonly PacketLimits TradeLimits = new(maximumBytes: 128, messagesPerSecond: 12);

    private readonly Dictionary<string, MarketStock> stocks = new(StringComparer.OrdinalIgnoreCase);

    private void StartTrade()
    {
        server.Network.Register<TradeMessage>();
        server.Network.On<TradeRequestMessage>(Trade, TradeLimits);
    }

    /// <summary>The action "market" of a dialogue: the player sees that market until the conversation ends.</summary>
    private void OpenMarket(Player player, NpcAgent agent, string market)
    {
        if (conversations.TryGetValue(player.Id, out Conversation? conversation)
            && director.Content.Markets.Find(market) is { } definition
            && IsServed(player, definition))
        {
            conversation.Market = market;
            SendTrade(player, agent, market);
        }
    }

    private MarketStock StockOf(string market)
    {
        if (!stocks.TryGetValue(market, out MarketStock? stock))
        {
            stocks[market] = stock = new MarketStock();
        }

        return stock;
    }

    private void Trade(Player player, TradeRequestMessage request)
    {
        if (!conversations.TryGetValue(player.Id, out Conversation? conversation)
            || director.Content.Markets.Find(conversation.Market) is not { } market
            || request.Amount is <= 0 or > TradeLimit)
        {
            return;
        }

        conversation.ActiveAt = server.Clock.Elapsed;
        if (!ledgers.TryGetValue(player.Id, out ItemLedger? ledger))
        {
            player.SendMessage(Texts.Error, Tr("The server does not know your inventory. Join the game again to trade."));
            return;
        }

        using var _ = causes.Begin("market", conversation.Market);
        MarketStock stock = StockOf(conversation.Market);
        bool isFriend = director.AttitudeOf(conversation.Agent, player.Name) == Attitude.Friend;
        bool isDone = request.Buys
            ? Buy(player, ledger, conversation.Market, market, request, isFriend)
            : Sell(player, ledger, market, stock, request, isFriend);

        if (isDone)
        {
            server.Log($"Trade: {player.Name} {(request.Buys ? "kupuje" : "sprzedaje")}, {market.Name}: {request.Item} x {request.Amount}");
        }

        SendTrade(player, conversation.Agent, conversation.Market);
    }

    private bool Buy(Player player, ItemLedger ledger, string marketId, MarketDefinition market, TradeRequestMessage request, bool isFriend)
    {
        if (ItemInfoOf(request.Item) is not { HasPrice: true } info)
        {
            return false;
        }

        TimeSpan now = server.Clock.Elapsed;
        int cost = BuyingPrice(player, info, request.Item, marketId, market, isFriend) * request.Amount;
        if (AvailableOf(request.Item, marketId, market) < request.Amount || !ledger.TryTake(Gold, cost))
        {
            return false;
        }

        StockOf(marketId).TryTake(request.Item, request.Amount, market, now);
        ledger.Add(request.Item, request.Amount);
        player.Inventory.Remove(new ItemInstance(Gold), cost);
        player.Inventory.Give(new ItemInstance(request.Item), request.Amount);
        return true;
    }

    private bool Sell(Player player, ItemLedger ledger, MarketDefinition market, MarketStock stock, TradeRequestMessage request, bool isFriend)
    {
        int price = SellingPrice(player, request.Item, isFriend, market);
        if (!market.Buys || price <= 0 || !ledger.TryTake(request.Item, request.Amount))
        {
            return false;
        }

        int earned = price * request.Amount;
        stock.Add(request.Item, request.Amount, market, server.Clock.Elapsed);
        ledger.Add(Gold, earned);
        player.Inventory.Remove(new ItemInstance(request.Item), request.Amount);
        player.Inventory.Give(new ItemInstance(Gold), earned);
        return true;
    }

    private ItemInfo? ItemInfoOf(string item) => director.Content.Goods.GetValueOrDefault(item);

    private int SellingPrice(Player player, string item, bool isFriend, MarketDefinition market) =>
        ItemInfoOf(item) is { } info ? director.Content.Settings.Trade.PriceToSell(item, (int)(info.Value * market.Pays), isFriend, PerksOf(player)) : 0;

    private void SendTrade(Player player, NpcAgent agent, string id)
    {
        if (director.Content.Markets.Find(id) is not { } market)
        {
            return;
        }

        bool isFriend = director.AttitudeOf(agent, player.Name) == Attitude.Friend;
        ItemLedger ledger = ledgers.GetValueOrDefault(player.Id) ?? new ItemLedger();

        (string Item, int Amount, ItemInfo Info)[] goods =
        [
            .. StockOf(id).Goods(market, server.Clock.Elapsed)
                .Where(item => ItemInfoOf(item.Key) is { HasPrice: true })
                .Select(item => (item.Key, AvailableOf(item.Key, id, market), ItemInfoOf(item.Key)!)),
        ];
        (string Item, int Price)[] wanted =
        [
            .. ledger.Items.Where(_ => market.Buys).Select(item => (item, SellingPrice(player, item, isFriend, market))).Where(item => item.Item2 > 0),
        ];

        server.Network.Send(player, new TradeMessage(
            agent.Npc!.Id.Value,
            market.Name,
            ledger.AmountOf(Gold),
            [.. goods.Select(item => item.Item)],
            [.. goods.Select(item => TitleOf(item.Item))],
            [.. goods.Select(item => item.Amount)],
            [.. goods.Select(item => BuyingPrice(player, item.Info, item.Item, id, market, isFriend))],
            [.. wanted.Select(item => item.Item)],
            [.. wanted.Select(item => ledger.AmountOf(item.Item))],
            [.. wanted.Select(item => item.Price)]));
    }
}
