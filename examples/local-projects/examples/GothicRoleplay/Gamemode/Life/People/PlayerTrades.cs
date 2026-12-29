using System.Diagnostics.CodeAnalysis;
using GothicOnline.Network;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Trade between two players: an invitation, the answer, and offers both sides have to agree to.</summary>
public sealed partial class Gamemode
{
    private const int OfferedKinds = 24;

    private static readonly TimeSpan TradeWatchPeriod = TimeSpan.FromMilliseconds(500);

    private readonly TradeInvites tradeInvites = new();
    private readonly List<PlayerTrade> playerTrades = [];
    private TimeSpan tradesWatchedAt;

    private void StartPlayerTrades()
    {
        server.Network.Register<ExchangeInviteMessage>();
        server.Network.Register<ExchangeMessage>();
        server.Network.On<ExchangeAskMessage>((player, message) => AskToTrade(player, message.Player), RequestLimits);
        server.Network.On<ExchangeReplyMessage>((player, message) => AnswerTrade(player, message.IsAccepted), RequestLimits);
        server.Network.On<ExchangeOfferMessage>(ChangeOffer, TradeLimits);
        server.Network.On<ExchangeAgreeMessage>(AgreeToTrade, RequestLimits);
        server.Network.On<ExchangeLeaveMessage>((player, _) => LeaveTrade(player), RequestLimits);
        server.Events.Tick.Subscribe(e => WatchTrades(e.Elapsed));
        server.Events.PlayerDisconnected.Subscribe(e => ForgetTrades(e.Player));
    }

    private PlayerTrade? TradeOf(Player player) => playerTrades.Find(trade => trade.Has(player));

    private bool CanTrade(Player player, [NotNullWhen(true)] out PlayerCharacter? character) =>
        TryCharacter(player, out character)
        && CanWork(player, out _)
        && ledgers.ContainsKey(player.Id)
        && !conversations.ContainsKey(player.Id)
        && TradeOf(player) is null;

    private void AskToTrade(Player player, int id)
    {
        Player? other = server.Players.FirstOrDefault(candidate => candidate.Id.Value == id);
        if (other is null || other.Id == player.Id || !CanTrade(player, out PlayerCharacter? me))
        {
            return;
        }

        if (!AreClose(player, other))
        {
            Notify(player, Tr("Come closer."));
            return;
        }

        if (!CanTrade(other, out PlayerCharacter? them))
        {
            Notify(player, Tr("This person is busy now."));
            return;
        }

        // Both want the same: no need to ask again.
        if (tradeInvites.To(me.Key) is { } mutual && mutual.From == them.Key)
        {
            AnswerTrade(player, isAccepted: true);
            return;
        }

        if (!tradeInvites.TryAsk(me.Key, them.Key, server.Clock.Elapsed))
        {
            Notify(player, Tr("This person has already been asked. Wait a moment."));
            return;
        }

        server.Network.Send(other, new ExchangeInviteMessage(player.Id.Value, (int)TradeInvites.Patience.TotalSeconds));
        Notify(player, Tr("You propose a trade. Wait for the answer."));
    }

    private void AnswerTrade(Player player, bool isAccepted)
    {
        if (!TryCharacter(player, out PlayerCharacter? me) || tradeInvites.To(me.Key) is not { } invite)
        {
            return;
        }

        Player? asking = PlayerWith(invite.From);
        CloseInvite(player);
        if (!isAccepted)
        {
            tradeInvites.Refuse(invite, server.Clock.Elapsed);
            Tell(asking, Tr("This person does not want to trade."));
            return;
        }

        tradeInvites.Accept(invite);
        if (asking is null
            || !AreClose(player, asking)
            || !CanTrade(player, out _)
            || !CanTrade(asking, out PlayerCharacter? them))
        {
            Notify(player, Tr("The trade is no longer possible."));
            Tell(asking, Tr("The trade is no longer possible."));
            return;
        }

        var trade = new PlayerTrade(asking, them.Key, player, me.Key);
        playerTrades.Add(trade);
        ShowTrade(trade);
    }

    private Player? PlayerWith(string character) =>
        server.Players.FirstOrDefault(player => TryCharacter(player, out PlayerCharacter? known) && known.Key == character);

    private void Tell(Player? player, string text)
    {
        if (player is { IsValid: true })
        {
            Notify(player, text);
        }
    }

    private void CloseInvite(Player player) => server.Network.Send(player, new ExchangeInviteMessage(-1, 0));

    private void ChangeOffer(Player player, ExchangeOfferMessage message)
    {
        if (TradeOf(player) is not { } trade || message.Amount is < 0 or > 1_000_000)
        {
            return;
        }

        string me = trade.KeyOf(player);
        IReadOnlyDictionary<string, int> offer = trade.Exchange.OfferOf(me);
        if (!offer.ContainsKey(message.Item) && offer.Count >= OfferedKinds)
        {
            Notify(player, Tr("You cannot offer more kinds of things at once."));
            return;
        }

        trade.Exchange.Set(me, message.Item.ToUpperInvariant(), message.Amount, AmountOf(player, message.Item));
        ShowTrade(trade);
    }

    private void AgreeToTrade(Player player, ExchangeAgreeMessage message)
    {
        if (TradeOf(player) is not { } trade)
        {
            return;
        }

        // The other side changed something in the meantime: the player has to see it first.
        if (message.Version != trade.Exchange.Version)
        {
            ShowTrade(trade);
            return;
        }

        string me = trade.KeyOf(player);
        if (!message.HasAgreed)
        {
            trade.Exchange.TakeBack(me);
        }
        else if (trade.Exchange.Agree(me) && Swap(trade))
        {
            EndTrade(trade, Tr("The trade is done."));
            return;
        }

        ShowTrade(trade);
    }

    private void LeaveTrade(Player player)
    {
        if (TradeOf(player) is { } trade)
        {
            EndTrade(trade, Tr("The trade has been broken off."));
        }
    }

    private void WatchTrades(TimeSpan now)
    {
        if (now - tradesWatchedAt < TradeWatchPeriod)
        {
            return;
        }

        tradesWatchedAt = now;
        foreach (TradeInvite invite in tradeInvites.TakeExpired(now))
        {
            Tell(PlayerWith(invite.From), Tr("This person did not answer."));
            if (PlayerWith(invite.To) is { } asked)
            {
                CloseInvite(asked);
            }
        }

        foreach (PlayerTrade trade in playerTrades.Where(trade => !IsPossible(trade)).ToArray())
        {
            EndTrade(trade, Tr("The trade has been broken off."));
        }
    }

    /// <summary>Whether both still stand next to each other with the characters that started the trade.</summary>
    private bool IsPossible(PlayerTrade trade) =>
        AreClose(trade.One, trade.Other)
        && AreClose(trade.Other, trade.One)
        && TryCharacter(trade.One, out PlayerCharacter? one)
        && one.Key == trade.OneKey
        && TryCharacter(trade.Other, out PlayerCharacter? other)
        && other.Key == trade.OtherKey;

    private void ForgetTrades(Player player)
    {
        string key = identityKeys.GetValueOrDefault(player.Id) ?? "";
        foreach (TradeInvite invite in tradeInvites.Forget(key))
        {
            if (invite.To != key && PlayerWith(invite.To) is { } asked)
            {
                CloseInvite(asked);
            }
        }

        if (TradeOf(player) is { } trade)
        {
            playerTrades.Remove(trade);
            Player partner = trade.PartnerOf(player);
            CloseTrade(partner);
            Notify(partner, Tr("The trade has been broken off."));
        }
    }

    private void EndTrade(PlayerTrade trade, string reason)
    {
        playerTrades.Remove(trade);
        foreach (Player player in new[] { trade.One, trade.Other }.Where(player => player.IsValid))
        {
            CloseTrade(player);
            Notify(player, reason);
        }
    }

    private void CloseTrade(Player player) =>
        server.Network.Send(player, new ExchangeMessage(-1, 0, false, false, [], [], [], [], [], [], []));

    /// <summary>Both sides see every change at once.</summary>
    private void ShowTrade(PlayerTrade trade)
    {
        ShowTrade(trade, trade.One);
        ShowTrade(trade, trade.Other);
    }

    private void ShowTrade(PlayerTrade trade, Player player)
    {
        string me = trade.KeyOf(player);
        string partner = trade.Exchange.Partner(me);
        ItemLedger ledger = ledgers.GetValueOrDefault(player.Id) ?? new ItemLedger();
        IReadOnlyDictionary<string, int> given = trade.Exchange.OfferOf(me);
        IReadOnlyDictionary<string, int> received = trade.Exchange.OfferOf(partner);
        (string Item, int Amount)[] left =
        [
            .. ledger.Items
                .Select(item => (item, ledger.AmountOf(item) - given.GetValueOrDefault(item)))
                .Where(item => item.Item2 > 0),
        ];

        server.Network.Send(player, new ExchangeMessage(
            trade.PartnerOf(player).Id.Value,
            trade.Exchange.Version,
            trade.Exchange.HasAgreed(me),
            trade.Exchange.HasAgreed(partner),
            [.. given.Keys],
            [.. given.Values],
            [.. received.Keys],
            [.. received.Keys.Select(TitleOf)],
            [.. received.Values],
            [.. left.Select(item => item.Item)],
            [.. left.Select(item => item.Amount)]));
    }

    /// <summary>Both sides give everything at once, or nobody gives anything.</summary>
    private bool Swap(PlayerTrade trade)
    {
        var fromOne = new Dictionary<string, int>(trade.Exchange.OfferOf(trade.OneKey), StringComparer.OrdinalIgnoreCase);
        var fromOther = new Dictionary<string, int>(trade.Exchange.OfferOf(trade.OtherKey), StringComparer.OrdinalIgnoreCase);
        if (!IsPossible(trade)
            || !ledgers.TryGetValue(trade.One.Id, out ItemLedger? mine)
            || !ledgers.TryGetValue(trade.Other.Id, out ItemLedger? theirs)
            || !mine.Has(fromOne)
            || !theirs.Has(fromOther))
        {
            trade.Exchange.Disagree();
            Notify(trade.One, Tr("Somebody no longer has what they offered."));
            Notify(trade.Other, Tr("Somebody no longer has what they offered."));
            return false;
        }

        using var _ = causes.Begin("exchange", $"{trade.One.Name}/{trade.Other.Name}");
        HandOver(trade.One, mine, trade.Other, fromOne);
        HandOver(trade.Other, theirs, trade.One, fromOther);
        SaveNow(trade.One);
        SaveNow(trade.Other);
        server.Log($"Exchange: {trade.One.Name} gives {ListOf(fromOne)}; {trade.Other.Name} gives {ListOf(fromOther)}.");
        return true;
    }

    private static string ListOf(Dictionary<string, int> things) =>
        things.Count == 0 ? "nothing" : string.Join(", ", things.Select(thing => $"{thing.Key} x {thing.Value}"));

    private void HandOver(Player giver, ItemLedger ledger, Player receiver, Dictionary<string, int> things)
    {
        foreach ((string item, int amount) in things)
        {
            ledger.TryTake(item, amount);
            giver.Inventory.Remove(new ItemInstance(item), amount);
            GiveItem(receiver, item, amount);
        }
    }

    /// <summary>Two players and what they give each other.</summary>
    private sealed class PlayerTrade(Player one, string oneKey, Player other, string otherKey)
    {
        public Player One { get; } = one;
        public string OneKey { get; } = oneKey;
        public Player Other { get; } = other;
        public string OtherKey { get; } = otherKey;
        public Exchange Exchange { get; } = new(oneKey, otherKey);

        public bool Has(Player player) => player.Id == One.Id || player.Id == Other.Id;
        public string KeyOf(Player player) => player.Id == One.Id ? OneKey : OtherKey;
        public Player PartnerOf(Player player) => player.Id == One.Id ? Other : One;
    }
}
