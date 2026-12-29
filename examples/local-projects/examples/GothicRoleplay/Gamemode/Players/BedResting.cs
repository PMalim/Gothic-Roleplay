using GothicRoleplay.Items;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Beds: after a while of lying a player welcome in the place gets a temporary bonus.</summary>
public sealed partial class Gamemode
{
    private const string BedScheme = "BEDHIGH";

    private readonly Dictionary<PlayerId, BedRest> rests = [];

    private void StartBeds()
    {
        server.Network.On<BedMessage>((player, message) => UseBed(player, message.IsLying), RequestLimits);
        server.Events.Tick.Subscribe(e => UpdateRests(e.Elapsed));
        server.Events.PlayerDisconnected.Subscribe(e => rests.Remove(e.Player.Id));
    }

    private void UseBed(Player player, bool isLying)
    {
        if (!isLying)
        {
            EndRest(player);
            return;
        }

        if (rests.ContainsKey(player.Id)
            || !CanWork(player, out PlayerSheet? sheet)
            || sheet.Use is not null
            || !TryCharacter(player, out PlayerCharacter? character)
            || !IsSameWorld(player.World.Value, director.Content.Settings.World)
            || !director.Content.Stations.IsNear(BedScheme, player.Position))
        {
            return;
        }

        if (!IsWelcomeInBed(player, character))
        {
            Notify(player, Tr("You will not rest here. The people of this place have to like you more."));
            return;
        }

        BedRules rules = director.Content.Settings.Bed;
        rests[player.Id] = new BedRest(player.Position, server.Clock.Elapsed + TimeSpan.FromSeconds(rules.Seconds));
        server.Network.Send(player, new CraftProgressMessage(Tr("You are resting"), 1, 1, (int)(rules.Seconds * 1000)));
    }

    /// <summary>A bed on nobody's land is for everybody.</summary>
    private bool IsWelcomeInBed(Player player, PlayerCharacter character)
    {
        if (RentsBedAt(player.Position, character) || OwnsBedAt(player.Position, character))
        {
            return true;
        }

        Settings settings = director.Content.Settings;
        string community = Territories.Find(settings.Communities, player.Position, areas: AreaBook);
        return community.Length == 0 || settings.Bed.Welcomes(director.StandingIn(community, character.Nickname));
    }

    private bool RentsBedAt(Position place, PlayerCharacter character) => LifeBook.Rooms.Any(room =>
        LifeOf(character).RentedUntil(room.Key, DateTimeOffset.UtcNow) is not null
        && room.Value.Bed.ToPosition().DistanceTo(place).Centimeters <= room.Value.BedReach);

    private void UpdateRests(TimeSpan now)
    {
        if (rests.Count == 0)
        {
            return;
        }

        foreach (Player player in server.Players)
        {
            if (!rests.TryGetValue(player.Id, out BedRest? rest))
            {
                continue;
            }

            if (!CanWork(player, out PlayerSheet? sheet) || sheet.Use is not null || rest.IsBroken(player.Position))
            {
                EndRest(player);
            }
            else if (now >= rest.DoneAt)
            {
                EndRest(player);
                GiveRest(player, sheet);
            }
        }
    }

    private void GiveRest(Player player, PlayerSheet sheet)
    {
        string key = director.Content.Settings.Bed.Bonus;
        if (director.Content.Items.Bonuses.TryGetValue(key, out BonusDefinition? bonus))
        {
            new PlayerItemUser(this, player, sheet).AddBonus(key, bonus, "", bonus.Seconds);
            Notify(player, Tr("You feel rested."));
        }

        LifeOf(player)?.Sleep();
    }

    private void EndRest(Player player)
    {
        if (rests.Remove(player.Id))
        {
            server.Network.Send(player, new CraftProgressMessage("", 0, 0, 0));
        }
    }
}
