using System.Text.Json;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Generation;

/// <summary>Places of the world with reserved slots (kept in memory, the file has only the layout).</summary>
public sealed class PlaceBook
{
    public const string FileName = "places.json";
    public const string Section = "places";

    private readonly List<Place> places;
    private readonly Dictionary<(string, int), object> taken = [];

    public PlaceBook(IEnumerable<Place> places) => this.places = [.. places];

    public IReadOnlyList<Place> All => places;
    public Place? Find(string id) => places.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    public IEnumerable<Place> OfKind(string kind) => places.Where(p => p.Kind.Equals(kind, StringComparison.OrdinalIgnoreCase));
    public IEnumerable<string> Kinds => places.Select(p => p.Kind).Distinct(StringComparer.OrdinalIgnoreCase).Order();

    /// <summary>
    /// Reserves a free slot: in one place, or in the nearest place of a kind (within <paramref name="within"/>).
    /// </summary>
    public (Place Place, int Slot)? Reserve(object owner, Position near, string? kind, Place? exact, float within = float.MaxValue)
    {
        Release(owner);
        IEnumerable<Place> candidates = exact is not null ? [exact] : kind is null ? [] : OfKind(kind);
        foreach (Place place in candidates.Where(p => p.Center.DistanceTo(near).Centimeters <= within).OrderBy(p => p.Center.DistanceSquared(near)))
        {
            // The free slot nearest to the character.
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int slot = 0; slot < Math.Max(1, place.Slots); slot++)
            {
                if (taken.ContainsKey((place.Id, slot))) continue;
                float d = place.SlotPosition(slot).DistanceSquared(near);
                if (d < bestDistance) { best = slot; bestDistance = d; }
            }
            if (best < 0) continue;
            taken[(place.Id, best)] = owner;
            return (place, best);
        }
        return null;
    }

    public void Release(object owner)
    {
        foreach (var key in taken.Where(pair => ReferenceEquals(pair.Value, owner)).Select(pair => pair.Key).ToArray()) taken.Remove(key);
    }

    public int Occupied(Place place) => taken.Keys.Count(key => key.Item1 == place.Id);

    public static PlaceBook Load(ContentSet content)
    {
        if (content.Find(FileName) is not { } text) return new PlaceBook([]);
        PlaceFile file = JsonSerializer.Deserialize<PlaceFile>(text, Json.Options) ?? new PlaceFile();
        string[] duplicates = [.. file.Places.GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key)];
        if (duplicates.Length > 0) throw new InvalidDataException(Tr($"places.json: repeated ids: {string.Join(", ", duplicates)}."));
        return new PlaceBook(file.Places);
    }

    public void Add(Place place)
    {
        if (Find(place.Id) is not null) throw new InvalidOperationException(Tr($"The place '{place.Id}' already exists."));
        places.Add(place);
    }

    public bool Remove(string id)
    {
        Place? place = Find(id);
        if (place is null) return false;
        places.Remove(place);
        foreach (var key in taken.Keys.Where(k => k.Item1 == place.Id).ToArray()) taken.Remove(key);
        return true;
    }
}
