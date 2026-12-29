using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Houses with one owner: bought at the door, kept with a tax.</summary>
public sealed partial class Gamemode
{
    private readonly LeaseBook leases = new();

    private Lease? LeaseOfHouse(string house) => leases.Of(LeaseBook.OfHouse(house), DateTimeOffset.UtcNow);

    private bool OwnsHouse(string house, string player) => LeaseOfHouse(house)?.OwnerKey == player;

    private bool OwnsBedAt(Position place, PlayerCharacter character) => LifeBook.Houses.Any(house =>
        OwnsHouse(house.Key, character.Key) && house.Value.Bed.ToPosition().DistanceTo(place).Centimeters <= house.Value.BedReach);

    private void OpenHouseChest(Player player, string id, Spot spot)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        string chest = LeaseBook.ChestOf(spot.House, character.Key);
        if (!OwnsHouse(spot.House, character.Key) && chests.In(chest).Count == 0)
        {
            Notify(player, Tr("The chest is locked. Only the owner of the house has the key."));
            return;
        }

        Open(player, new ChestWindow(this, player, id, spot.Title, chest, () => OwnsHouse(spot.House, character.Key)));
    }

    private void BuyHouse(Player player, PlayerCharacter character, string id, House house)
    {
        if (LeaseOfHouse(id) is not null)
        {
            return;
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (leases.OwnedBy(character.Key, LeaseBook.OfHouse(""), now) is not null)
        {
            Notify(player, Tr("You already have a house. Sell it first."));
            return;
        }

        if (LifeOf(character).Level < house.Level)
        {
            Notify(player, Tr($"The city sells this house only to known people. Required level: {house.Level}."));
            return;
        }

        if (TryPay(player, house.Price))
        {
            KeepLease(leases.Extend(LeaseBook.OfHouse(id), character.Key, character.Nickname, TimeSpan.FromDays(house.Days), TimeSpan.FromDays(house.MostDays), now));
            SavePlayer(player, character);
            Notify(player, Tr($"{house.Name} is yours. Remember about the tax."));
        }
    }

    private void PayTax(Player player, PlayerCharacter character, string id, House house)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (LeaseOfHouse(id) is not { } lease || lease.OwnerKey != character.Key)
        {
            return;
        }

        if (lease.Until + TimeSpan.FromDays(house.Days) > now + TimeSpan.FromDays(house.MostDays))
        {
            Notify(player, Tr("The tax is already paid for as long as the city allows."));
            return;
        }

        if (TryPay(player, house.Tax))
        {
            KeepLease(leases.Extend(lease.Place, character.Key, character.Nickname, TimeSpan.FromDays(house.Days), TimeSpan.FromDays(house.MostDays), now));
            SavePlayer(player, character);
        }
    }

    private void SellHouse(Player player, PlayerCharacter character, string id, House house)
    {
        if (!OwnsHouse(id, character.Key))
        {
            return;
        }

        string place = LeaseBook.OfHouse(id);
        leases.Drop(place);
        store?.DeleteLease(place);
        using var _ = causes.Begin("house", id);
        if (house.Refund > 0)
        {
            GiveItem(player, Gold, house.Refund);
        }

        SavePlayer(player, character);
        Notify(player, Tr($"The city buys the house back for {house.Refund} gold. Your things wait in the chest."));
    }

    private void KeepLease(Lease? lease)
    {
        if (lease is not null)
        {
            store?.SaveLease(lease);
        }
    }

    /// <summary>The door of a house.</summary>
    private sealed class HouseWindow(Gamemode gamemode, Player player, string spot, string id, House house) : LifeWindow(gamemode, player, spot)
    {
        public override string Id => "house";

        private bool IsMine => Gamemode.TryCharacter(Player, out PlayerCharacter? character) && Gamemode.OwnsHouse(id, character.Key);

        public override void Show()
        {
            if (Gamemode.LeaseOfHouse(id) is not { } lease)
            {
                Send(
                    house.Name,
                    Tr($"This house is for sale: {house.Price} gold. It comes with a bed and a chest. The tax is {house.Tax} gold for {house.Days} days, the first days are in the price."),
                    [],
                    [new("buy", Tr($"Buy for {house.Price}"))]);
                return;
            }

            string until = lease.Until.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            if (!IsMine)
            {
                Send(house.Name, Tr($"The owner of this house: {lease.Owner}."), [], []);
                return;
            }

            Send(
                house.Name,
                Tr($"Your house. The tax is paid until {until}. After that the city sells the house again."),
                [],
                [new("tax", Tr($"Pay the tax: {house.Tax}")), new("sell", Tr($"Sell for {house.Refund}"))]);
        }

        public override void Act(string action, string key, string[] values)
        {
            if (!Gamemode.TryCharacter(Player, out PlayerCharacter? character))
            {
                return;
            }

            switch (action)
            {
                case "buy":
                    Gamemode.BuyHouse(Player, character, id, house);
                    break;

                case "tax":
                    Gamemode.PayTax(Player, character, id, house);
                    break;

                case "sell":
                    Gamemode.SellHouse(Player, character, id, house);
                    break;
            }
        }
    }
}
