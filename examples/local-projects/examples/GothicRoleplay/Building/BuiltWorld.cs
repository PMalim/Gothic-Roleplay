namespace GothicRoleplay.Building;

/// <summary>Shows the objects of built.json to players. Their games create only those that are near.</summary>
public sealed class BuiltWorld(Server server, AgentDirector director)
{
    private const int PerMessage = 40;

    public BuiltBook Book => director.Content.Built;

    /// <summary>Everything, for somebody who has just entered the world or after new content.</summary>
    public void SendAll(Player player)
    {
        foreach (BuiltMessage message in Describe(Book))
        {
            server.Network.Send(player, message);
        }
    }

    public void SendAllToEverybody()
    {
        foreach (Player player in server.Players)
        {
            SendAll(player);
        }
    }

    /// <summary>Puts one object into the loaded content and into the games; null removes it. Saving is up to the caller.</summary>
    public void Set(string id, BuiltThing? thing)
    {
        if (thing is null)
        {
            Book.Things.Remove(id);
        }
        else
        {
            Book.Things[id] = thing;
        }

        BuiltMessage message = thing is null ? Describe([], isWhole: false, gone: [id]) : Describe([new(id, thing)], isWhole: false, gone: []);
        foreach (Player player in server.Players)
        {
            server.Network.Send(player, message);
        }
    }

    /// <summary>At least one message, because the first one also clears what was there.</summary>
    public static IEnumerable<BuiltMessage> Describe(BuiltBook book)
    {
        KeyValuePair<string, BuiltThing>[][] parts = [.. book.Things.Chunk(PerMessage)];
        return parts.Length == 0
            ? [Describe([], isWhole: true, gone: [])]
            : parts.Select((part, index) => Describe(part, isWhole: index == 0, gone: []));
    }

    private static BuiltMessage Describe(KeyValuePair<string, BuiltThing>[] things, bool isWhole, string[] gone) => new(
        isWhole,
        gone,
        [.. things.Select(thing => thing.Key)],
        [.. things.Select(thing => (int)thing.Value.Kind)],
        [.. things.Select(thing => thing.Value.Model)],
        [.. things.Select(thing => thing.Value.Name)],
        [.. things.SelectMany(thing => new[] { thing.Value.X, thing.Value.Y, thing.Value.Z })],
        [.. things.SelectMany(thing => new[] { thing.Value.Yaw, thing.Value.Pitch, thing.Value.Roll })],
        [.. things.Select(thing => thing.Value.Scale)],
        [.. things.Select(thing => thing.Value.IsSolid)]);
}
