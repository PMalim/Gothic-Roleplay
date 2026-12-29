using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Picking pockets in a conversation: the line with the action "pickpocket".</summary>
public sealed partial class Gamemode
{
    /// <summary>In percent; -1: there is nothing to steal now.</summary>
    private int PocketChanceOf(Player player, PlayerCharacter character, NpcAgent victim)
    {
        TheftRules rules = LifeBook.Rules.Theft;
        if (LifeBook.PocketOf(victim.Key) is not { } pocket
            || DateTimeOffset.UtcNow - character.Memory.ChangedAt(Pocket.TakenFact(victim.Key)) < TimeSpan.FromHours(rules.PocketHours))
        {
            return -1;
        }

        return (int)Math.Round(rules.ChanceFor(ReadAttribute(player, PlayerAttribute.Dexterity), pocket.Dexterity) * 100);
    }

    private void PickPocket(Player player, PlayerCharacter character, NpcAgent victim)
    {
        int chance = PocketChanceOf(player, character, victim);
        if (chance < 0 || LifeBook.PocketOf(victim.Key) is not { } pocket)
        {
            return;
        }

        using var _ = causes.Begin("pocket", victim.Key);
        // Also after a failure: the victim keeps an eye on the purse.
        character.Memory.Remember(Pocket.TakenFact(victim.Key), 1, DateTimeOffset.UtcNow);
        if (Random.Shared.Next(100) < chance)
        {
            GiveLoot(player, pocket.Loot);
            Earn(player, pocket.Experience);
            return;
        }

        EndDialogue(player);
        TheftRules rules = LifeBook.Rules.Theft;
        character.Relations.Reward(director.IdentityOf(victim), rules.Affinity, 0, director.Content.Settings);
        string community = director.CommunityOf(victim.Faction);
        if (HasLaw(community))
        {
            Accuse(player, community, rules.PocketFine, victim, Tr("My purse! Thief!"));
        }
        else
        {
            director.Say(victim, Tr("My purse! Thief!"), WitnessLine);
        }
    }
}
