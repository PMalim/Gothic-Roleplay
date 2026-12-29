using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Rewards on the notice board for beasts and bandits of the hunting grounds.</summary>
public sealed partial class Gamemode
{
    /// <summary>Members of the same brotherhood this close (cm) to the kill share it.</summary>
    private const double SharedHunt = 3000;

    private void CountWanted(Player hunter, NpcAgent beast)
    {
        if (packs.PackOf(beast) is not { } pack || !TryCharacter(hunter, out PlayerCharacter? killer))
        {
            return;
        }

        Company? company = companies.Of(killer.Key);
        foreach ((string id, Wanted wanted) in LifeBook.Wanted.Where(entry => entry.Value.Pack.Equals(pack, StringComparison.OrdinalIgnoreCase)))
        {
            foreach (Player player in server.Players)
            {
                bool isHelper = company is not null
                    && TryCharacter(player, out PlayerCharacter? friend)
                    && company.Find(friend.Key) is not null
                    && player.Position.DistanceTo(beast.Position).Centimeters <= SharedHunt;
                if ((player.Id == hunter.Id || isHelper) && TryCharacter(player, out PlayerCharacter? character))
                {
                    CountWanted(player, character, id, wanted);
                }
            }
        }
    }

    private void CountWanted(Player player, PlayerCharacter character, string id, Wanted wanted)
    {
        int killed = character.Memory.Recall(Wanted.KilledFact(id));
        if (killed >= wanted.Count || !IsWanted(character, id, wanted))
        {
            return;
        }

        character.Memory.Remember(Wanted.KilledFact(id), killed + 1, DateTimeOffset.UtcNow);
        Notify(player, killed + 1 < wanted.Count
            ? Tr($"{wanted.Title}: {killed + 1} of {wanted.Count}.")
            : Tr($"{wanted.Title}: done. The reward waits at the notice board."));
    }

    private static bool IsWanted(PlayerCharacter character, string id, Wanted wanted) =>
        wanted.IsOpen(DateTimeOffset.UtcNow - character.Memory.ChangedAt(Wanted.PaidFact(id)));

    private void PayWanted(Player player, string id)
    {
        if (!LifeBook.Wanted.TryGetValue(id, out Wanted? wanted)
            || !TryCharacter(player, out PlayerCharacter? character)
            || character.Memory.Recall(Wanted.KilledFact(id)) < wanted.Count)
        {
            return;
        }

        using var _ = causes.Begin("wanted", id);
        character.Memory.Forget(Wanted.KilledFact(id));
        character.Memory.Remember(Wanted.PaidFact(id), 1, DateTimeOffset.UtcNow);
        if (wanted.Gold > 0)
        {
            GiveItem(player, Gold, wanted.Gold);
            Notify(player, Tr($"You get: {TitleOf(Gold)} x{wanted.Gold}"));
        }

        GainReputation(character, wanted.Community, wanted.Reputation);
        Earn(player, wanted.Experience);
        SavePlayer(player, character);
    }
}
