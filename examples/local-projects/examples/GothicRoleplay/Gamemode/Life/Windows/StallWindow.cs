using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>Somebody else's goods.</summary>
    private sealed class StallWindow(Gamemode gamemode, Player player, string spot, Lease lease) : LifeWindow(gamemode, player, spot)
    {
        public override string Id => "stall";

        private bool HasGoods => Gamemode.TryCharacter(Player, out PlayerCharacter? character) && Gamemode.chests.In(LeaseBook.GoodsOf(character.Key)).Count > 0;

        private bool IsOpen => Gamemode.leases.Of(lease.Place, DateTimeOffset.UtcNow)?.OwnerKey == lease.OwnerKey;

        public override void Show()
        {
            LifeRow[] rows =
            [
                .. Gamemode.chests.In(LeaseBook.GoodsOf(lease.OwnerKey))
                    .Select(good => (good.Key, good.Value, Price: Gamemode.leases.PriceOf(lease.OwnerKey, good.Key)))
                    .Where(good => good.Price > 0 && IsOpen)
                    .OrderBy(good => Gamemode.TitleOf(good.Key), StringComparer.CurrentCulture)
                    .Select(good => new LifeRow(good.Key, $"{Gamemode.TitleOf(good.Key)} x{good.Value}", Tr($"{good.Price} gold for one"), [new("buy", Tr("Buy"))], good.Key, good.Value)),
            ];
            Send(Tr($"Stall: {lease.Owner}"), rows.Length == 0 ? Tr("There is nothing for sale here now.") : Tr($"Your gold: {Gamemode.AmountOf(Player, Gold)}"), rows, HasGoods ? [new("mine", Tr("My things for sale"))] : []);
        }

        public override void Act(string action, string key, string[] values)
        {
            if (action == "mine" && Gamemode.TryCharacter(Player, out PlayerCharacter? seller))
            {
                // All stalls may be taken by others, and the things still belong to their owner.
                Gamemode.Open(Player, new OwnStallWindow(Gamemode, Player, Spot, Tr("My things for sale"), seller.Key));
            }
            else if (action == "buy" && IsOpen && Gamemode.TryCharacter(Player, out PlayerCharacter? character))
            {
                Gamemode.BuyFromStall(Player, character, lease, key);
            }
        }
    }
}
