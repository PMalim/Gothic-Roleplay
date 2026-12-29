using GothicRoleplay.Items;
using GothicRoleplay.Players;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>Effects of items on a player of the server.</summary>
    private sealed class PlayerItemUser(Gamemode gamemode, Player player, PlayerSheet sheet) : IItemUser
    {
        public int MaxHealth => player.MaxHealth;
        public int MaxMana => player.MaxMana;
        public int MaxStamina => (int)gamemode.MaxStaminaOf(player);

        public void ChangeHealth(int amount) => Gamemode.ChangeHealth(player, amount);

        public void ChangeMana(int amount) => Gamemode.ChangeMana(player, amount);

        public void ChangeStamina(int amount) => gamemode.ChangeStamina(player, amount);

        public void Raise(PlayerAttribute attribute, int amount)
        {
            if (gamemode.TryCharacter(player, out PlayerCharacter? character))
            {
                character.Raise(attribute, amount);
                gamemode.ApplyAttributes(player);
                gamemode.SavePlayer(player, character);
                gamemode.Notify(player, $"{PlayerAttributes.NameOf(attribute)} {ItemText.Signed(amount)}");
            }
        }

        public void AddBonus(string key, BonusDefinition bonus, string item, double seconds)
        {
            sheet.Bonuses.Add(key, bonus, item, seconds, gamemode.server.Clock.Elapsed);
            gamemode.BonusesChanged(player, sheet);
        }

        public void EndBonus(string? key)
        {
            if (sheet.Bonuses.End(key))
            {
                gamemode.BonusesChanged(player, sheet);
            }
        }

        public void Give(string item, int amount)
        {
            gamemode.GiveItem(player, item, amount);
            gamemode.Notify(player, Tr($"You get: {gamemode.TitleOf(item)}{(amount > 1 ? $" × {amount}" : "")}"));
        }

        public void Learn(IReadOnlyList<string> recipes) => gamemode.Learn(player, recipes);

        public void Notice(string text) => gamemode.Notify(player, text);

        public void ShowVisual(string effect, double seconds) =>
            gamemode.SendToAll(new VisualMessage(player.Id.Value, effect, (int)(seconds * 1000)));

        public void PlaySound(string sound)
        {
            foreach (Player viewer in gamemode.server.Players)
            {
                gamemode.server.Network.Send(viewer, new SoundMessage(player.Id.Value, sound));
            }
        }
    }
}
