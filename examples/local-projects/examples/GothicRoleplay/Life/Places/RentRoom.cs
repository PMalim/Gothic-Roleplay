using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>A room to rent: a bed for the tenant and a chest only they can open. The price is in the dialogue that rents it.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RentRoom
{
    public string Name { get; init; } = "";
    /// <summary>For how many real hours; paying again adds as much.</summary>
    public double Hours { get; init; } = 72;
    /// <summary>A tenant may always rest in a bed this close (cm) to the place.</summary>
    public PointDef Bed { get; init; } = new();
    public double BedReach { get; init; } = 300;

    internal void Check(RuleCatalog _) => LifeCheck.Demand(Name.Length > 0 && Hours > 0 && BedReach > 0, Tr("needs 'name', and 'hours' and 'bedReach' greater than zero"));
}

public enum SpotKind
{
    /// <summary>Notices and letters.</summary>
    Board,
    /// <summary>The chest of a rented room.</summary>
    Chest,
    /// <summary>The common chest of the player's guild.</summary>
    GuildChest,
    /// <summary>Horses of players.</summary>
    Stable,
    /// <summary>Somebody else's chest or a hoard in a lair.</summary>
    Treasure,
    /// <summary>Goods of a player for sale.</summary>
    Stall,
    /// <summary>The door of a house: buying it and paying the tax.</summary>
    House,
    /// <summary>The chest of the owner of a house.</summary>
    HouseChest,
    /// <summary>A place of prayer without a statue of the world.</summary>
    Shrine,
    /// <summary>A place to craft at that the game itself cannot use, e.g. a campfire.</summary>
    Station,
}

/// <summary>A place used with the left Ctrl.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Spot
{
    public SpotKind Kind { get; init; }
    public string Title { get; init; } = "";
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    public float Angle { get; init; }
    public double Reach { get; init; } = 250;
    /// <summary>A model of the game placed there; empty: nothing.</summary>
    public string Model { get; init; } = "";
    /// <summary>Only a chest: whose room it is (a key from "rooms").</summary>
    public string Room { get; init; } = "";
    /// <summary>Only a house and its chest: a key from "houses".</summary>
    public string House { get; init; } = "";
    /// <summary>Only a treasure: what is in it and who minds.</summary>
    public Treasure? Treasure { get; init; }
    /// <summary>Only a shrine: a key from "gods".</summary>
    public string God { get; init; } = "";
    /// <summary>Only a station: a key from "stations" of crafting.json.</summary>
    public string Station { get; init; } = "";
    /// <summary>Only a stable: where the horse appears.</summary>
    public PointDef? Exit { get; init; }

    [JsonIgnore]
    public Position Position => new(X, Y, Z);

    internal void Check(LifeBook book, RuleCatalog catalog)
    {
        LifeCheck.Demand(Title.Length > 0 && Reach > 0, Tr("needs 'title', and 'reach' greater than zero"));
        LifeCheck.Demand(Kind != SpotKind.Chest || book.Rooms.ContainsKey(Room), Tr($"a chest needs a 'room', and there is no '{Room}'"));
        LifeCheck.Demand(Kind is not (SpotKind.House or SpotKind.HouseChest) || book.Houses.ContainsKey(House), Tr($"needs a 'house', and there is no '{House}'"));
        LifeCheck.Demand((Kind == SpotKind.Treasure) == (Treasure is not null), Tr("'treasure' belongs to the kind Treasure, and that kind needs it"));
        Treasure?.Check(book, catalog);
        LifeCheck.Demand(Kind != SpotKind.Shrine || book.Gods.ContainsKey(God), Tr($"a shrine needs a 'god', and there is no '{God}'"));
        LifeCheck.Demand((Kind == SpotKind.Station) == catalog.Book.Stations.ContainsKey(Station), Tr($"the kind Station needs a 'station' from crafting.json, and only that kind; there is '{Station}'"));
        LifeCheck.Demand(Kind != SpotKind.Stable || Exit is not null, Tr("a stable needs 'exit', where the horse appears"));
    }
}
