using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>The cell in the barracks: whoever is beaten with a high fine wakes up there. Only time in the game counts.</summary>
public sealed partial class Gamemode
{
    private void Arrest(Player player, NpcAgent guard)
    {
        if (LifeOf(player) is { } life
            && HasLaw(director.CommunityOf(guard.Faction))
            && life.Fines.Values.Sum() >= LifeBook.Rules.Crime.ArrestAt)
        {
            using var _ = causes.Begin("jail");
            life.Imprison(DateTimeOffset.UtcNow);
        }
    }

    private void Imprison(Player player, PlayerCharacter character)
    {
        EndDialogue(player);
        using var _ = causes.Begin("jail");
        LifeOf(character).Imprison(DateTimeOffset.UtcNow);
        EnterCell(player);
    }

    private void EnterCell(Player player)
    {
        if (LifeOf(player) is not { Sentence: > 0 } life)
        {
            return;
        }

        if (rides.TryGetValue(player.Id, out Ride? ride))
        {
            Release(ride, false);
        }

        MoveTo(player, LifeBook.Rules.Crime.Cell);
        Notify(player, Tr("You are in the cell of the city barracks. Your fines are settled once you have sat them out."));
        server.Network.Send(player, new CraftProgressMessage(Tr("In the cell"), 1, 1, life.Sentence * 1000));
    }

    private void WatchCell(Player player, PlayerLife life, int seconds, DateTimeOffset now)
    {
        if (life.Sentence == 0)
        {
            return;
        }

        CrimeRules rules = LifeBook.Rules.Crime;
        if (life.Serve(seconds, now))
        {
            server.Network.Send(player, new CraftProgressMessage("", 0, 0, 0));
            MoveTo(player, rules.Exit);
            Notify(player, Tr("You are free. Do not come back here."));
        }
        else if (player.Position.DistanceTo(rules.Cell.ToPosition()).Centimeters > rules.CellRadius)
        {
            MoveTo(player, rules.Cell);
        }
    }

    private static void MoveTo(Player player, PointDef place)
    {
        player.Position = place.ToPosition();
        player.SetAngle(new Angle(place.Angle), false);
    }
}
