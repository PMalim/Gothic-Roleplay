using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Experience, pay for work and meals.</summary>
public sealed partial class Gamemode
{
    /// <param name="isTold">False: work gives a little so often that a notice would only disturb.</param>
    private void Earn(Player player, int experience, bool isTold = true)
    {
        if (experience <= 0 || !TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        if (isTold)
        {
            Notify(player, Tr($"Experience +{experience}"));
        }

        PlayerLife life = LifeOf(character);
        int gained = life.Earn(experience, DateTimeOffset.UtcNow);
        if (gained == 0)
        {
            return;
        }

        character.Raise(PlayerAttribute.MaxHealth, gained * LifeBook.Rules.Levels.Health);
        ApplyAttributes(player);
        SavePlayer(player, character);
        server.Network.Send(player, new SoundMessage(player.Id.Value, "LEVELUP"));
        Notify(player, Tr($"You reach level {life.Level}! Learning points: {life.Points}."));
    }

    /// <summary>Pay for one round of work: it waits at the community, and a fine is paid off first.</summary>
    private void PayRound(Player player, WorkPay? pay)
    {
        if (pay is null || !TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        if (pay.Gold > 0 && LifeOf(character).AddWage(pay.Community, pay.Gold, DateTimeOffset.UtcNow))
        {
            Notify(player, Tr("You have worked off your fine."));
        }

        Earn(player, pay.Experience, isTold: false);
    }

    /// <summary>Whatever the player has eaten fills the stomach, and some things are better cooked first.</summary>
    private void Eat(Player player, string item)
    {
        if (LifeOf(player) is not { } life)
        {
            return;
        }

        int value = LifeBook.Rules.Hunger.ValueOf(item);
        if (value > 0)
        {
            life.Eat(value, DateTimeOffset.UtcNow);
        }

        double risk = LifeBook.Rules.Ailments.RiskOf(item);
        if (risk > 0 && Random.Shared.NextDouble() < risk && life.FallIll(PlayerLife.Fever, DateTimeOffset.UtcNow))
        {
            Notify(player, Tr("Your stomach turns and you are getting a fever. You need a healer or time."));
        }
    }
}
