using GothicRoleplay.Areas;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Beasts that come to fields and farms, and what the players who kill them are owed.</summary>
public sealed partial class Gamemode
{
    /// <summary>Whoever is this close (cm) to an area sees and hears what happens there.</summary>
    private const double NearArea = 4000;

    private BeastVisits beastVisits = null!;

    private AreaBook AreaBook => director.Content.Areas;

    /// <summary>After StartHunts, which finds the heights.</summary>
    private void StartVisits()
    {
        beastVisits = new BeastVisits(director, () => heights.Value, area => PlayersNear(area).Count());
        beastVisits.Came += (id, visit, area) =>
        {
            server.Log($"Beasts: {id} came to {area.Name}.");
            TellAboutBeasts(visit, area);
        };
        server.Events.CharacterDied.Subscribe(e =>
        {
            if (e.Killer is Player hunter && e.Victim is Npc dead && director.AgentOf(dead) is { } beast && beastVisits.VisitOf(beast) is { } visit)
            {
                OweBounty(hunter, visit);
            }
        });
        server.Events.Tick.Subscribe(e => beastVisits.Update(e.Elapsed, server.Time.Hour * 60 + server.Time.Minute));
    }

    private Player[] PlayersNear(Area area)
    {
        string community = AreaBook.CommunityOf(area);
        return
        [
            .. server.Players.Where(player =>
                player is { IsSpawned: true, IsDead: false }
                && director.IsPlaying(player)
                && IsSameWorld(player.World.Value, director.Content.Settings.World)
                && ((community.Length > 0 && community.Equals(visits.GetValueOrDefault(player.Id)?.Community, StringComparison.OrdinalIgnoreCase))
                    || area.DistanceTo(player.Position) <= NearArea)),
        ];
    }

    private void TellAboutBeasts(BeastVisit visit, Area area)
    {
        if (visit.StartText.Length == 0)
        {
            return;
        }

        foreach (Player player in PlayersNear(area))
        {
            player.SendMessage(ColorRgb.Gold, visit.StartText);
            Notify(player, visit.StartText);
        }
    }

    private void OweBounty(Player hunter, string id)
    {
        if (AreaBook.FindVisit(id) is not { } visit || (visit.Gold == 0 && visit.Reputation == 0) || !TryCharacter(hunter, out PlayerCharacter? character))
        {
            return;
        }

        using var _ = causes.Begin("beasts", id);
        string fact = BeastVisit.BountyFact(id);
        int killed = character.Memory.Recall(fact) + 1;
        character.Memory.Remember(fact, killed, DateTimeOffset.UtcNow);
        SavePlayer(hunter, character);
        Notify(hunter, Tr($"{visit.Name}: {killed}. Ask the farmer about the pay."));
    }
}
