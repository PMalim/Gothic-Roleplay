using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>What the guard on duty can do with a player nearby.</summary>
    private sealed class MeetWindow(Gamemode gamemode, Player player, Player other) : PersonWindow(gamemode, player, other)
    {
        public override string Id => "meet";

        public override void Show()
        {
            if (!TryBoth(out PlayerCharacter me, out PlayerCharacter them) || !Gamemode.IsOnDuty(Player, me))
            {
                Gamemode.CloseWindow(Player);
                return;
            }

            ServiceRules service = Gamemode.LifeBook.Rules.Service;
            var buttons = new List<LifeButton> { new("fine", Tr("Fine")) };
            if (Gamemode.MayArrest(them))
            {
                buttons.Add(new LifeButton("arrest", Tr("Arrest")));
            }

            Send(
                Tr("Guard duty"),
                Tr($"You are on duty. Fines of this person in the city: {Gamemode.LifeOf(them).FineIn(service.Community)} gold. From {Gamemode.LifeBook.Rules.Crime.ArrestAt} you can arrest them."),
                [],
                buttons,
                $"{Tr("Fine in gold")}|4",
                $"{Tr("Reason")}|60");
        }

        public override void Act(string action, string key, string[] values)
        {
            if (!TryBoth(out PlayerCharacter me, out PlayerCharacter them))
            {
                return;
            }

            if (action == "fine" && Gamemode.IsOnDuty(Player, me))
            {
                Gamemode.Fine(Player, me, Other, them, Number(values, 0), Value(values, 1, 60));
            }
            else if (action == "arrest" && Gamemode.IsOnDuty(Player, me))
            {
                Gamemode.TakeToCell(Player, me, Other, them);
                Gamemode.CloseWindow(Player);
            }
        }
    }
}
