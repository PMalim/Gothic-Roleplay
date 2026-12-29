using System.Text.Json;
using GothicOnline.Commands;
using GothicRoleplay.Storage;

namespace GothicRoleplay;

/// <summary>Commands for places and the walk grid.</summary>
public sealed partial class Gamemode
{
    private static readonly JsonSerializerOptions PlaceJson = new(Json.Options) { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    [Command("place", Permission = Accounts.AdminList.Permission, Description = "places: /place add <kind> [slots] [radius], /place del <id>, /place list")]
    private string Places(Player caller, string action = "list", string? value = null, int slots = 1, float radius = 150)
    {
        PlaceBook places = director.Content.Places;
        const string File = PlaceBook.FileName;
        const string Section = PlaceBook.Section;
        switch (action)
        {
            case "add" when value is not null:
                Position at = caller.Position;
                int number = places.OfKind(value).Count() + 1;
                while (places.Find($"{value}_{number:00}") is not null) number++;
                string id = $"{value}_{number:00}";
                var place = new Place { Id = id, Kind = value, X = MathF.Round(at.X), Y = MathF.Round(at.Y), Z = MathF.Round(at.Z), Slots = Math.Max(1, slots), Radius = radius, Angle = caller.Angle.Degrees };
                return Author(caller, Tr($"Added the place {id} ({value})."), () => contentStore.SaveEntry(File, Section, "", id, "", JsonSerializer.SerializeToNode(place, PlaceJson)));
            case "del" when value is not null:
                if (contentStore.Entries(File, Section).FirstOrDefault(entry => entry.Id.Equals(value, StringComparison.OrdinalIgnoreCase)) is not { } old) return Tr($"There is no place {value}.");
                return Author(caller, Tr($"Removed {old.Id}."), () => contentStore.SaveEntry(File, Section, old.Id, old.Id, old.Version, null));
            default:
                Position here = caller.Position;
                foreach (var chunk in places.All.OrderBy(p => p.Center.DistanceSquared(here)).Take(15)
                    .Select(p => Tr($"{p.Id} [{p.Kind}] {p.Center.DistanceTo(here).Centimeters / 100:0} m, taken {places.Occupied(p)}/{p.Slots}")).Chunk(3))
                    caller.SendMessage(Texts.Info, string.Join(" | ", chunk));
                return Tr($"Kinds: {string.Join(", ", places.Kinds)}");
        }
    }

    [Command("tp", Permission = Accounts.AdminList.Permission, Description = "teleport to a place or an NPC: /tp <place id | NPC id>")]
    private string Teleport(Player caller, string target)
    {
        if (director.Content.Places.Find(target) is { } place) { caller.Position = new Position(place.X, place.Y + 100, place.Z); return Tr($"Teleported: {place.Id}."); }
        if (ById(target) is { } agent) { caller.Position = new Position(agent.Position.X + 150, agent.Position.Y + 100, agent.Position.Z); return Tr($"Teleported: {agent.Name}."); }
        return Tr("There is no such place or NPC.");
    }

    [Command("navscan", Permission = Accounts.AdminList.Permission, Description = "walk grid from a ray scan: /navscan test (10 x 10 m), farm, stop, view")]
    private string NavScan(Player caller, string? what = null) => navScanner.Command(caller, what);
}
