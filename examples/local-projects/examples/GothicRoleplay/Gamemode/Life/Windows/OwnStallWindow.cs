using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>The own stall, or a free one.</summary>
    private sealed class OwnStallWindow(Gamemode gamemode, Player player, string spot, string title, string me) : LifeWindow(gamemode, player, spot)
    {
        private const string Shown = "on/";
        private const string Carried = "my/";

        public override string Id => "ownstall";

        private string Goods => LeaseBook.GoodsOf(me);

        private Lease? Mine => Gamemode.leases.Of(LeaseBook.OfStall(Spot), DateTimeOffset.UtcNow) is { } lease && lease.OwnerKey == me ? lease : null;

        public override void Show()
        {
            StallRules rules = Gamemode.LifeBook.Rules.Stalls;
            int earned = Gamemode.chests.AmountOf(Goods, Gold);
            var buttons = new List<LifeButton> { new("rent", Mine is null ? Tr($"Rent for {rules.Price}") : Tr($"Pay longer: {rules.Price}")) };
            if (earned > 0)
            {
                buttons.Add(new LifeButton("gold", Tr($"Take the gold: {earned}")));
            }

            IEnumerable<LifeRow> shown = Gamemode.chests.In(Goods)
                .Where(good => !good.Key.Equals(Gold, StringComparison.OrdinalIgnoreCase))
                .OrderBy(good => Gamemode.TitleOf(good.Key), StringComparer.CurrentCulture)
                .Select(good => new LifeRow(Shown + good.Key, $"{Gamemode.TitleOf(good.Key)} x{good.Value}", Tr($"On the stall, {Gamemode.leases.PriceOf(me, good.Key)} gold for one"), [new("take", Tr("Take"))], good.Key, good.Value));
            if (Mine is not { } lease)
            {
                Send(title, Tr($"A free stall. One payment is enough for {rules.Hours} hours, and others buy also when you are away."), shown, buttons);
                return;
            }

            IEnumerable<LifeRow> carried = Gamemode.ledgers.TryGetValue(Player.Id, out ItemLedger? ledger)
                ? ledger.Items
                    .Where(item => !item.Equals(Gold, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(Gamemode.TitleOf, StringComparer.CurrentCulture)
                    .Select(item => new LifeRow(Carried + item, $"{Gamemode.TitleOf(item)} x{ledger.AmountOf(item)}", Tr("You have it with you"), [new("put", Tr("For sale"))], item, ledger.AmountOf(item)))
                : [];
            Send(
                title,
                Tr($"Yours until {lease.Until.ToLocalTime():dd.MM HH:mm}. Write a price and an amount, then choose a thing."),
                shown.Concat(carried),
                buttons,
                $"{Tr("Price of one")}|5",
                $"{Tr("Amount")}|4");
        }

        public override void Act(string action, string key, string[] values)
        {
            if (!Gamemode.TryCharacter(Player, out PlayerCharacter? character) || character.Key != me)
            {
                return;
            }

            if (action == "rent")
            {
                Gamemode.RentStall(Player, character, Spot);
            }
            else if (action == "gold")
            {
                TakeBack(Gold, Gamemode.chests.AmountOf(Goods, Gold));
            }
            else if (action == "take" && key.StartsWith(Shown, StringComparison.Ordinal))
            {
                TakeBack(key[Shown.Length..], Gamemode.chests.AmountOf(Goods, key[Shown.Length..]));
            }
            else if (action == "put" && key.StartsWith(Carried, StringComparison.Ordinal) && Mine is not null)
            {
                Put(key[Carried.Length..], Number(values, 0), Math.Max(1, Number(values, 1)));
            }
        }

        private void TakeBack(string item, int amount)
        {
            if (amount > 0)
            {
                Gamemode.MoveGoods(Goods, item, -amount);
                Gamemode.GiveItem(Player, item, amount);
                Gamemode.SaveNow(Player);
            }
        }

        private void Put(string item, int price, int amount)
        {
            if (price < 1 || price > Gamemode.LifeBook.Rules.Stalls.MostPrice || item.Equals(Gold, StringComparison.OrdinalIgnoreCase))
            {
                Gamemode.Notify(Player, Tr("Write the price of one first."));
                return;
            }

            if (!Gamemode.chests.HasRoom(Goods, item) || !Gamemode.ledgers.TryGetValue(Player.Id, out ItemLedger? ledger))
            {
                Gamemode.Notify(Player, Tr("There is no more room on the stall."));
                return;
            }

            int put = Math.Min(amount, ledger.AmountOf(item));
            if (put > 0 && ledger.TryTake(item, put))
            {
                Player.Inventory.Remove(new ItemInstance(item), put);
                Gamemode.leases.SetPrice(me, item, price);
                Gamemode.store?.SaveGoodPrice(me, item, price);
                Gamemode.MoveGoods(Goods, item, put);
                Gamemode.SaveNow(Player);
            }
        }
    }
}
