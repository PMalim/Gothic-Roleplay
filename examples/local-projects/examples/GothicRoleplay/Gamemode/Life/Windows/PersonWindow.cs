using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>A window about a player nearby. It closes when they walk away.</summary>
    private abstract class PersonWindow(Gamemode gamemode, Player player, Player other) : LifeWindow(gamemode, player, "")
    {
        protected Player Other { get; } = other;

        public override bool IsAtPlace => AreClose(Player, Other);

        protected bool TryBoth(out PlayerCharacter me, out PlayerCharacter them)
        {
            them = null!;
            bool isMe = Gamemode.TryCharacter(Player, out PlayerCharacter? mine);
            me = mine!;
            if (!isMe || !Gamemode.TryCharacter(Other, out PlayerCharacter? theirs))
            {
                return false;
            }

            them = theirs;
            return true;
        }
    }
}
