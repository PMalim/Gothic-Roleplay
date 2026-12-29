using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Rounds of players in the guard: post after post, and the pay waits at the community.</summary>
public sealed partial class Gamemode
{
    private void StartPatrol(Player player, PlayerCharacter character, string id)
    {
        if (LifeBook.Patrols.TryGetValue(id, out Patrol? patrol))
        {
            LifeOf(character).StartPatrol(id, DateTimeOffset.UtcNow);
            Notify(player, Tr($"{patrol.Title}. First post: {patrol.Posts[0].Name}."));
        }
    }

    private void WatchPatrol(Player player, PlayerCharacter character, PlayerLife life, DateTimeOffset now)
    {
        string id = life.Patrol;
        if (id.Length == 0)
        {
            return;
        }

        if (!LifeBook.Patrols.TryGetValue(id, out Patrol? patrol) || life.Post >= patrol.Posts.Count)
        {
            life.EndPatrol();
            return;
        }

        if (!IsAt(player, patrol.Posts[life.Post].Position, patrol.Reach))
        {
            return;
        }

        int next = life.Post + 1;
        if (next < patrol.Posts.Count)
        {
            Notify(player, Tr($"Post checked: {patrol.Posts[life.Post].Name}. Next: {patrol.Posts[next].Name}."));
            life.VisitPost(now);
            return;
        }

        using var _ = causes.Begin("patrol", id);
        life.EndPatrol();
        string fact = Patrol.DoneFact(id);
        character.Memory.Remember(fact, character.Memory.Recall(fact) + 1, now);
        PayRound(player, patrol.Pay);
        GainReputation(character, patrol.Pay.Community, patrol.Reputation);
        SavePlayer(player, character);
        Notify(player, Tr($"The round is over. Your pay waits: {patrol.Pay.Gold} gold."));
    }
}
