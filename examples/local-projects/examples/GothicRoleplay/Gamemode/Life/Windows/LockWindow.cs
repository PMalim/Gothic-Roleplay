using GothicRoleplay.Items;
using GothicRoleplay.Life;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>The lock: every turn is a click, and a wrong one starts it over.</summary>
    private sealed class LockWindow(Gamemode gamemode, Player player, Store store) : LifeWindow(gamemode, player, store.Id)
    {
        public override string Id => "lock";

        public override bool IsAtPlace => Gamemode.IsAt(Player, store.Place, store.Reach);

        private LockWork Work => Gamemode.StoreKeeper.LockOf(store, Random.Shared);

        private int Picks => Gamemode.AmountOf(Player, Gamemode.LifeBook.Rules.Theft.Pick);

        public override void Show() => Send(
            store.Title.Length > 0 ? store.Title : Tr("Locked chest"),
            string.Join(' ', Lines()),
            [],
            Picks > 0 ? [new("left", Tr("Turn left")), new("right", Tr("Turn right"))] : []);

        private IEnumerable<string> Lines()
        {
            if (store.Owner.Length > 0)
            {
                yield return Tr($"It belongs to: {Gamemode.OwnerLabel(store)}. Whoever of them hears you will attack.");
            }

            yield return Picks > 0
                ? Tr($"Pins that hold: {Work.Held} of {Work.Pins}. Lock picks: {Picks}. A wrong turn starts it over.")
                : Tr("You need a lock pick to open it.");
        }

        public override void Act(string action, string key, string[] values)
        {
            if (action is not ("left" or "right") || Picks == 0)
            {
                Gamemode.CloseWindow(Player);
                return;
            }

            // Somebody else has opened it in the meantime.
            if (!Gamemode.StoreKeeper.IsLocked(store))
            {
                Gamemode.OpenStore(Player, store);
                return;
            }

            LockTurn turn = Turn(action == "right");
            if (turn == LockTurn.Held)
            {
                return;
            }

            if (Gamemode.IsCaught(Player, store))
            {
                Gamemode.CloseWindow(Player);
            }
            else if (turn == LockTurn.Opened)
            {
                Gamemode.OpenStore(Player, store);
            }
        }

        private LockTurn Turn(bool isRight)
        {
            TheftRules rules = Gamemode.LifeBook.Rules.Theft;
            double breaks = rules.BreakFor(ReadAttribute(Player, PlayerAttribute.Dexterity));
            LockTurn turn = Work.Turn(isRight, Random.Shared.NextDouble(), breaks);
            if (turn == LockTurn.Broken && Gamemode.ledgers[Player.Id].TryTake(rules.Pick, 1))
            {
                Player.Inventory.Remove(new ItemInstance(rules.Pick), 1);
                Gamemode.Notify(Player, Tr("The lock pick has broken."));
            }

            return turn;
        }
    }
}
