using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Stalls on markets: a player rents one, sets prices, and others buy also when the seller is away.</summary>
public sealed partial class Gamemode
{
    private void UseStall(Player player, string id, Spot spot)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        Lease? lease = leases.Of(LeaseBook.OfStall(id), DateTimeOffset.UtcNow);
        Open(player, lease is null || lease.OwnerKey == character.Key
            ? new OwnStallWindow(this, player, id, spot.Title, character.Key)
            : new StallWindow(this, player, id, lease));
    }

    private void RentStall(Player player, PlayerCharacter character, string id)
    {
        StallRules rules = LifeBook.Rules.Stalls;
        DateTimeOffset now = DateTimeOffset.UtcNow;
        string place = LeaseBook.OfStall(id);
        if (leases.OwnedBy(character.Key, LeaseBook.OfStall(""), now) is { } own && !own.Place.Equals(place, StringComparison.OrdinalIgnoreCase))
        {
            Notify(player, Tr("You already have a stall somewhere else."));
            return;
        }

        Lease? current = leases.Of(place, now);
        TimeSpan time = TimeSpan.FromHours(rules.Hours);
        TimeSpan most = TimeSpan.FromHours(rules.MostHours);
        if (current is not null && (current.OwnerKey != character.Key || current.Until + time > now + most))
        {
            Notify(player, Tr("The stall is already paid for as long as possible."));
            return;
        }

        if (TryPay(player, rules.Price))
        {
            KeepLease(leases.Extend(place, character.Key, character.Nickname, time, most, now));
            SavePlayer(player, character);
        }
    }

    private void BuyFromStall(Player player, PlayerCharacter character, Lease lease, string item)
    {
        string goods = LeaseBook.GoodsOf(lease.OwnerKey);
        int price = leases.PriceOf(lease.OwnerKey, item);
        if (price == 0 || chests.AmountOf(goods, item) == 0 || !TryPay(player, price))
        {
            return;
        }

        using var _ = causes.Begin("stall", lease.Owner);
        MoveGoods(goods, item, -1);
        MoveGoods(goods, Gold, price);
        GiveItem(player, item, 1);
        SavePlayer(player, character);
        server.Log($"Stall: {character.Nickname} buys {item} from {lease.Owner} for {price}.");
        if (server.Players.FirstOrDefault(other => identityKeys.GetValueOrDefault(other.Id) == lease.OwnerKey) is { } seller)
        {
            Notify(seller, Tr($"Sold at your stall: {TitleOf(item)} for {price} gold."));
        }
    }

    private void MoveGoods(string chest, string item, int amount) => store?.SaveChest(chest, item, chests.Change(chest, item, amount));
}
