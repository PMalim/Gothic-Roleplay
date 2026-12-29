using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Tells players whose land they have just entered and how they are seen there.</summary>
public sealed partial class Gamemode
{
    private static readonly TimeSpan TerritoryPeriod = TimeSpan.FromMilliseconds(500);

    private readonly Dictionary<PlayerId, TerritoryVisit> visits = [];
    private TimeSpan territoriesAt;

    private void StartTerritories()
    {
        server.Network.Register<TerritoryMessage>();
        server.Events.Tick.Subscribe(e => WatchTerritories(e.Elapsed));
        server.Events.PlayerDisconnected.Subscribe(e => visits.Remove(e.Player.Id));
    }

    private void WatchTerritories(TimeSpan now)
    {
        if (now < territoriesAt)
        {
            return;
        }

        territoriesAt = now + TerritoryPeriod;
        foreach (Player player in server.Players)
        {
            // In the F4 editor the character flies with the camera, so its position says nothing.
            if (director.IsPlaying(player) && player.IsSpawned && !director.Editing.Contains(player.Id) && TryCharacter(player, out PlayerCharacter? character))
            {
                WatchTerritory(player, character, now);
            }
        }
    }

    private void WatchTerritory(Player player, PlayerCharacter character, TimeSpan now)
    {
        Settings settings = director.Content.Settings;
        TerritoryVisit visit = visits.GetValueOrDefault(player.Id) ?? (visits[player.Id] = new TerritoryVisit());
        string community = IsSameWorld(player.World.Value, settings.World)
            ? Territories.Find(settings.Communities, player.Position, visit.Community, AreaBook)
            : "";
        if (visit.Enter(community, now, entered => director.StandingIn(entered, character.Nickname).Attitude))
        {
            Standing standing = director.StandingIn(community, character.Nickname);
            CommunityDef place = settings.Communities[community];
            server.Network.Send(player, new TerritoryMessage(place.Label, place.Kind, Name(standing.Attitude), (short)standing.Score));
        }
    }
}
