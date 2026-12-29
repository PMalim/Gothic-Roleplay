using GothicRoleplay.Life;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>A chest of a community or a hoard. A thief can only take, and somebody may see it.</summary>
    private sealed class StoreWindow(Gamemode gamemode, Player player, Store store) : ChestWindow(
        gamemode,
        player,
        store.Id,
        store.Title.Length > 0 ? store.Title : Tr("Chest"),
        ChestBook.Store(store.Id),
        () => store.Owner.Length == 0 || gamemode.IsTrusted(player, store))
    {
        public override bool IsAtPlace => Gamemode.IsAt(Player, store.Place, store.Reach);

        private bool IsThief => store.Owner.Length > 0 && !Gamemode.IsTrusted(Player, store);

        protected override string Text
        {
            get
            {
                if (store.Owner.Length == 0)
                {
                    return Tr("It belongs to nobody.");
                }

                string owner = Gamemode.OwnerLabel(store);
                return IsThief
                    ? Tr($"It belongs to: {owner}. These things are not yours. If any of them sees you take something, they will attack.")
                    : Tr($"It belongs to: {owner}. You are their friend, so take what you need and leave what you can spare.");
            }
        }

        protected override bool MayTake()
        {
            if (!IsThief || !Gamemode.IsCaught(Player, store))
            {
                return true;
            }

            Gamemode.CloseWindow(Player);
            return false;
        }
    }
}
