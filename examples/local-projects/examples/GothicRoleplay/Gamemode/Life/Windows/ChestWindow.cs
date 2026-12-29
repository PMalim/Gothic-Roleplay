using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    private void OpenRentedChest(Player player, string id, Spot spot)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        string chest = ChestBook.Rented(spot.Room, character.Key);
        bool isRented = LifeOf(character).RentedUntil(spot.Room, DateTimeOffset.UtcNow) is not null;
        if (!isRented && chests.In(chest).Count == 0)
        {
            Notify(player, Tr("The chest is locked. Only somebody who rents this place has the key."));
            return;
        }

        // Things of a former tenant wait for them, but nothing more can be put in.
        Open(player, new ChestWindow(this, player, id, spot.Title, chest, () => LifeOf(player)?.RentedUntil(spot.Room, DateTimeOffset.UtcNow) is not null));
    }

    private void OpenCompanyChest(Player player, string id)
    {
        if (!TryCharacter(player, out PlayerCharacter? character) || companies.Of(character.Key) is not { } company)
        {
            Notify(player, Tr("The chest is locked. It belongs to a brotherhood."));
            return;
        }

        Open(player, new ChestWindow(this, player, id, company.Name, ChestBook.Common(company.Id), () => companies.Of(character.Key) == company));
    }

    /// <summary>Things in the chest first, then those the player carries.</summary>
    private class ChestWindow(Gamemode gamemode, Player player, string spot, string title, string chest, Func<bool> mayPut) : LifeWindow(gamemode, player, spot)
    {
        private const string Inside = "in/";
        private const string Carried = "my/";

        public override string Id => "chest";

        protected virtual string Text => mayPut() ? "" : Tr("You no longer rent this place. Take your things.");

        private bool IsCommon => chest.StartsWith("company/", StringComparison.Ordinal);

        public override void Show()
        {
            IEnumerable<LifeRow> inside = Gamemode.chests.In(chest)
                .OrderBy(item => Gamemode.TitleOf(item.Key), StringComparer.CurrentCulture)
                .Select(item => RowOf(Inside, item.Key, item.Value, Tr("In the chest"), "take", Tr("Take")));
            IEnumerable<LifeRow> carried = mayPut() && Gamemode.ledgers.TryGetValue(Player.Id, out ItemLedger? ledger)
                ? ledger.Items
                    .OrderBy(Gamemode.TitleOf, StringComparer.CurrentCulture)
                    .Select(item => RowOf(Carried, item, ledger.AmountOf(item), Tr("You have it with you"), "put", Tr("Put in")))
                : [];
            Send(title, Text, inside.Concat(carried), []);
        }

        private LifeRow RowOf(string side, string item, int amount, string note, string action, string caption)
        {
            var buttons = new List<LifeButton> { new(action, caption) };
            if (amount > 1)
            {
                buttons.Add(new LifeButton(action + "all", Tr("All")));
            }

            return new LifeRow(side + item, $"{Gamemode.TitleOf(item)} x{amount}", note, buttons, item, amount);
        }

        public override void Act(string action, string key, string[] values)
        {
            if (key.Length <= Inside.Length || !Gamemode.ledgers.TryGetValue(Player.Id, out ItemLedger? ledger) || (IsCommon && !mayPut()))
            {
                return;
            }

            string item = key[Inside.Length..];
            bool isWhole = action.EndsWith("all", StringComparison.Ordinal);
            if (key.StartsWith(Inside, StringComparison.Ordinal) && action.StartsWith("take", StringComparison.Ordinal))
            {
                if (Gamemode.chests.AmountOf(chest, item) > 0 && MayTake())
                {
                    Take(item, isWhole);
                }
            }
            else if (key.StartsWith(Carried, StringComparison.Ordinal) && action.StartsWith("put", StringComparison.Ordinal) && mayPut())
            {
                Put(ledger, item, isWhole);
            }
        }

        /// <summary>Asked right before something is taken out.</summary>
        protected virtual bool MayTake() => true;

        private void Take(string item, bool isWhole)
        {
            int amount = isWhole ? Gamemode.chests.AmountOf(chest, item) : Math.Min(1, Gamemode.chests.AmountOf(chest, item));
            if (amount == 0)
            {
                return;
            }

            Gamemode.GiveItem(Player, item, amount);
            Save(item, Gamemode.chests.Change(chest, item, -amount));
        }

        private void Put(ItemLedger ledger, string item, bool isWhole)
        {
            if (!Gamemode.chests.HasRoom(chest, item))
            {
                Gamemode.Notify(Player, Tr("The chest is full."));
                return;
            }

            int amount = isWhole ? ledger.AmountOf(item) : 1;
            if (ledger.TryTake(item, amount))
            {
                Player.Inventory.Remove(new ItemInstance(item), amount);
                Save(item, Gamemode.chests.Change(chest, item, amount));
            }
        }

        private void Save(string item, int left)
        {
            Gamemode.store?.SaveChest(chest, item, left);
            Gamemode.SaveNow(Player);
        }
    }
}
