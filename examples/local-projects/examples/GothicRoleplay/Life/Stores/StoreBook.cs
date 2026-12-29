using GothicRoleplay.Building;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Life;

/// <summary>All chests of the world: those of the game, those from life.json and those placed with the F4 editor.</summary>
public sealed class StoreBook
{
    private const string ChestScheme = "CHEST";
    private const double Reach = 250;
    /// <summary>Experience for a pin of a lock nobody has described in life.json.</summary>
    private const int ExperiencePerPin = 5;
    /// <summary>The client names a chest by its place, and this much it may be off.</summary>
    private const double Tolerance = 150;

    private static readonly SpotKind[] ChestKinds = [SpotKind.Chest, SpotKind.GuildChest, SpotKind.HouseChest, SpotKind.Treasure];

    private readonly List<Store> stores = [];
    private readonly LifeBook life;
    private readonly BuiltBook built;
    private readonly Func<Position, string> ownerOf;

    /// <param name="ownerOf">Whose land it is; empty: nobody's.</param>
    /// <param name="isItem">Whether the game knows such an item.</param>
    public StoreBook(LifeBook life, ChestMap chests, BuiltBook built, Func<Position, string> ownerOf, Func<string, bool> isItem)
    {
        this.life = life;
        this.built = built;
        this.ownerOf = ownerOf;
        stores.AddRange(life.Spots
            .Where(spot => spot.Value.Treasure is not null)
            .Select(spot => new Store(spot.Key, spot.Value.Title, spot.Value.Position, spot.Value.Reach, spot.Value.Treasure!)));
        stores.AddRange(chests.Chests
            .Where(chest => SpotAt(PlaceOf(chest)) is null)
            .Select(chest => StoreOf(chest, isItem)));
    }

    public IEnumerable<Store> All => stores.Concat(Placed);

    /// <summary>Chests from the editor are open and empty: a storage to fill.</summary>
    private IEnumerable<Store> Placed => built.Things
        .Where(thing => thing.Value.Kind == BuiltKind.Mob && thing.Value.Model.StartsWith(ChestScheme, StringComparison.OrdinalIgnoreCase))
        .Select(thing =>
        {
            var place = new Position(thing.Value.X, thing.Value.Y, thing.Value.Z);
            return new Store($"built/{thing.Key}", "", place, Reach, new Treasure { Community = ownerOf(place) });
        });

    public Store? Find(string id) => All.FirstOrDefault(store => store.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The chest that stands here.</summary>
    public Store? At(Position place) => All
        .Where(store => Distance(store.Place, place) <= Tolerance)
        .MinBy(store => Distance(store.Place, place));

    /// <summary>A place from life.json that describes the chest standing here, also a chest of a tenant.</summary>
    public string? SpotAt(Position place) => life.Spots
        .Where(spot => ChestKinds.Contains(spot.Value.Kind) && Distance(spot.Value.Position, place) <= Tolerance)
        .OrderBy(spot => Distance(spot.Value.Position, place))
        .Select(spot => spot.Key)
        .FirstOrDefault();

    private Store StoreOf(WorldChest chest, Func<string, bool> isItem)
    {
        Position place = PlaceOf(chest);
        var contents = new Treasure
        {
            Pins = chest.Pins,
            Community = ownerOf(place),
            Experience = chest.Pins * ExperiencePerPin,
            RefillMinutes = life.Rules.Theft.StoreMinutes,
            Loot = [.. chest.Items.Where(item => isItem(item.Key)).Select(item => new LootItem { Item = item.Key, Amount = item.Value })],
        };
        return new Store(FormattableString.Invariant($"world/{chest.X:0}/{chest.Y:0}/{chest.Z:0}"), "", place, Reach, contents);
    }

    private static Position PlaceOf(WorldChest chest) => new(chest.X, chest.Y, chest.Z);

    private static double Distance(Position one, Position other) => one.DistanceTo(other).Centimeters;
}
