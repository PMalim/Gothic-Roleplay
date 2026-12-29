using GothicRoleplay.Life;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>An unconscious player nearby: the choice of the item to heal them with.</summary>
    private sealed class RescueWindow(Gamemode gamemode, Player player, Player patient) : LifeWindow(gamemode, player, "")
    {
        public override string Id => "rescue";

        public override bool IsAtPlace => CanReach(Player, patient);

        public override void Show()
        {
            var rows = Gamemode.RemediesOf(Player, patient).Select(remedy => new LifeRow(
                remedy.Item,
                Gamemode.TitleOf(remedy.Item),
                Tr($"Gets up with {remedy.Health} health"),
                [new LifeButton("treat", Tr("Heal"))],
                remedy.Item,
                remedy.Amount)).ToArray();
            string text = rows.Length > 0
                ? Tr("This person is unconscious and will not get up without help. Choose what to heal them with. It takes a moment, so do not move.")
                : Tr("This person is unconscious and will not get up without help. You need a healing potion or a healing herb.");
            Send(Tr("Unconscious"), text, rows, []);
        }

        public override void Act(string action, string key, string[] values)
        {
            if (action != "treat")
            {
                return;
            }

            Gamemode.CloseWindow(Player);
            Gamemode.Treat(Player, patient, key);
        }
    }
}
