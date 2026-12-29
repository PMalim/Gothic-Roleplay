using GothicOnline.Network;
using GothicRoleplay.Items;
using GothicRoleplay.Life;

namespace GothicRoleplay;

/// <summary>Places from life.json used with the left Ctrl: work, chests, the board and the stable.</summary>
public sealed partial class Gamemode
{
    private const string JobPlace = "job:";
    private const string SpotPlace = "spot:";
    private const string FindPlace = "find:";
    /// <summary>The server sees the player a little later than the client.</summary>
    private const double ReachMargin = 80;
    private const float ReachHeight = 300;

    private static readonly PacketLimits PlaceLimits = new(maximumBytes: 128, messagesPerSecond: 4);

    private void StartPlaces()
    {
        server.Network.Register<PlacesMessage>();
        server.Network.On<PlaceUseMessage>(UsePlace, PlaceLimits);
    }

    private void SendPlaces(Player player)
    {
        shownFinds[player.Id] = [.. FindsFor(player).Select(hidden => hidden.Id)];
        server.Network.Send(player, DescribePlaces(player));
    }

    private void SendPlacesToAll()
    {
        foreach (Player player in server.Players)
        {
            SendPlaces(player);
        }
    }

    /// <summary>The same places for everybody, and the things hidden for the missions of this player.</summary>
    private PlacesMessage DescribePlaces(Player player)
    {
        var places = new List<(string Id, string Hint, float[] At, float Angle, double Reach, string Model)>();
        foreach ((string id, JobSite site) in LifeBook.Jobs)
        {
            places.AddRange(site.Points.Select((point, index) => ($"{JobPlace}{id}:{index}", site.Hint, point, 0f, site.Reach, site.Model)));
        }

        places.AddRange(LifeBook.Spots.Select(spot =>
            (SpotPlace + spot.Key, spot.Value.Title, new[] { spot.Value.X, spot.Value.Y, spot.Value.Z }, spot.Value.Angle, spot.Value.Reach, spot.Value.Model)));
        places.AddRange(FindsFor(player).Select(hidden =>
            (FindPlace + hidden.Id, Tr($"Pick up: {TitleOf(hidden.Find.Item)}"), new[] { hidden.Find.X, hidden.Find.Y, hidden.Find.Z }, hidden.Find.Angle, hidden.Find.Reach, hidden.Find.Model)));
        return new PlacesMessage(
            [.. places.Select(place => place.Id)],
            [.. places.Select(place => place.Hint)],
            [.. places.Select(place => (int)place.At[0])],
            [.. places.Select(place => (int)place.At[1])],
            [.. places.Select(place => (int)place.At[2])],
            [.. places.Select(place => (int)place.Angle)],
            [.. places.Select(place => (int)place.Reach)],
            [.. places.Select(place => place.Model)]);
    }

    private void UsePlace(Player player, PlaceUseMessage message)
    {
        if (!CanWork(player, out PlayerSheet? sheet) || StopsWork(player, sheet) || rides.ContainsKey(player.Id) || conversations.ContainsKey(player.Id))
        {
            return;
        }

        if (message.Id.StartsWith(JobPlace, StringComparison.Ordinal))
        {
            UseSite(player, sheet, message.Id[JobPlace.Length..]);
        }
        else if (message.Id.StartsWith(FindPlace, StringComparison.Ordinal))
        {
            TakeFind(player, message.Id[FindPlace.Length..]);
        }
        else if (message.Id.StartsWith(ChestPlace, StringComparison.Ordinal))
        {
            UseChest(player, message.Id[ChestPlace.Length..]);
        }
        else if (message.Id.StartsWith(SpotPlace, StringComparison.Ordinal) && LifeBook.Spots.TryGetValue(message.Id[SpotPlace.Length..], out Spot? spot) && IsAt(player, spot))
        {
            UseSpot(player, message.Id[SpotPlace.Length..], spot);
        }
    }

    private bool IsAt(Player player, Spot spot) => IsAt(player, spot.Position, spot.Reach);

    private bool IsAt(Player player, Position place, double reach) =>
        IsSameWorld(player.World.Value, director.Content.Settings.World)
        && Math.Abs(player.Position.Y - place.Y) <= ReachHeight
        && Flat(player.Position, place) <= reach + ReachMargin;

    private static double Flat(Position one, Position other) => Math.Sqrt(Math.Pow(one.X - other.X, 2) + Math.Pow(one.Z - other.Z, 2));

    private void UseSpot(Player player, string id, Spot spot)
    {
        if (!isLifeLoaded)
        {
            Notify(player, Tr("The server is still reading its books. Try again in a moment."));
            return;
        }

        switch (spot.Kind)
        {
            case SpotKind.Board:
                Open(player, new BoardWindow(this, player, id));
                break;

            case SpotKind.Stable:
                Open(player, new StableWindow(this, player, id));
                break;

            case SpotKind.Chest:
                OpenRentedChest(player, id, spot);
                break;

            case SpotKind.GuildChest:
                OpenCompanyChest(player, id);
                break;

            case SpotKind.Treasure:
                UseStore(player, director.Content.Stores.Find(id)!);
                break;

            case SpotKind.Stall:
                UseStall(player, id, spot);
                break;

            case SpotKind.House:
                Open(player, new HouseWindow(this, player, id, spot.House, LifeBook.Houses[spot.House]));
                break;

            case SpotKind.HouseChest:
                OpenHouseChest(player, id, spot);
                break;

            case SpotKind.Shrine:
                VisitShrine(player, spot.God, isAtStatue: false);
                break;

            case SpotKind.Station:
                SendCraft(player, spot.Station);
                break;
        }
    }
}
