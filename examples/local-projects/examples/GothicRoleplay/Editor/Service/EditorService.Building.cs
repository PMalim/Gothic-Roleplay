using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Building;
using GothicRoleplay.Editor.Clients;
using GothicRoleplay.Panel.Http;

namespace GothicRoleplay.Editor;

/// <summary>
/// The world builder: objects, mobs that can be used and effects. They go to built.json, so they survive a restart, and into
/// the games of players at once.
/// </summary>
public sealed partial class EditorService
{
    private BuiltWorld? built;
    /// <summary>The last change of each object: an older one that has just been saved must not come back.</summary>
    private readonly Dictionary<string, int> builtChanges = new(StringComparer.OrdinalIgnoreCase);

    internal void Use(BuiltWorld world) => built = world;

    private void SendBuilt(IEditorClient client)
    {
        if (built is not null)
        {
            client.Send("bte.built", DescribeBuilt());
        }
    }

    private void SendBuiltToAll()
    {
        foreach ((IEditorClient client, Session session) in sessions)
        {
            if (session.Open)
            {
                SendBuilt(client);
            }
        }
    }

    private JsonObject DescribeBuilt() => new()
    {
        ["list"] = new JsonArray([.. built!.Book.Things.Select(entry => (JsonNode)new JsonObject
        {
            ["id"] = entry.Key,
            ["kind"] = entry.Value.Kind.ToString(),
            ["model"] = entry.Value.Model,
            ["name"] = entry.Value.Name,
            ["x"] = entry.Value.X,
            ["y"] = entry.Value.Y,
            ["z"] = entry.Value.Z,
            ["yaw"] = entry.Value.Yaw,
            ["pitch"] = entry.Value.Pitch,
            ["roll"] = entry.Value.Roll,
            ["scale"] = entry.Value.Scale,
            ["isSolid"] = entry.Value.IsSolid,
        })]),
    };

    private void SaveBuilt(IEditorClient client, JsonElement payload)
    {
        const string Op = "bte.build.save";
        if (built is null)
        {
            return;
        }

        string id = Text(payload, "id") ?? "";
        bool isNew = id.Length == 0;
        if (!isNew && !built.Book.Things.ContainsKey(id))
        {
            Result(client, Op, false, Tr("Somebody has removed this object in the meantime."));
            return;
        }

        if (Target(payload) is not { } place)
        {
            Result(client, Op, false, Tr("Point at a place on the map."));
            return;
        }

        if (!Enum.TryParse(Text(payload, "kind"), out BuiltKind kind) || !Enum.IsDefined(kind))
        {
            Result(client, Op, false, Tr("Choose an object first."));
            return;
        }

        var thing = new BuiltThing
        {
            Kind = kind,
            Model = (Text(payload, "model") ?? "").ToUpperInvariant(),
            Name = kind == BuiltKind.Mob ? (Text(payload, "name") ?? "").Trim() : "",
            X = MathF.Round(place.X, 1),
            Y = MathF.Round(place.Y, 1),
            Z = MathF.Round(place.Z, 1),
            Yaw = AngleOf(payload, "yaw"),
            Pitch = AngleOf(payload, "pitch"),
            Roll = AngleOf(payload, "roll"),
            Scale = MathF.Round((float)(Number(payload, "scale") ?? 1), 2),
            IsSolid = kind != BuiltKind.Effect && !(payload.TryGetProperty("isSolid", out JsonElement solid) && solid.ValueKind == JsonValueKind.False),
        };
        try
        {
            thing.Check();
            if (isNew && built.Book.Things.Count >= BuiltBook.MostThings)
            {
                throw new InvalidDataException(Tr($"there can be {BuiltBook.MostThings} objects"));
            }
        }
        catch (InvalidDataException error)
        {
            Result(client, Op, false, error.Message);
            return;
        }

        if (isNew)
        {
            id = BuiltFile.FreeId(thing.Model, built.Book.Things.ContainsKey);
        }

        StoreBuilt(client, Op, id, thing, isNew ? Tr($"Placed: {id}.") : Tr($"Changed: {id}."));
    }

    private static float AngleOf(JsonElement payload, string key)
    {
        double angle = (Number(payload, key) ?? 0) % 360;
        return MathF.Round((float)angle, 1);
    }

    private void RemoveBuilt(IEditorClient client, JsonElement payload)
    {
        string id = Text(payload, "id") ?? "";
        if (built?.Book.Things.ContainsKey(id) is true)
        {
            StoreBuilt(client, "bte.build.remove", id, null, Tr($"Removed: {id}."));
        }
    }

    private void StoreBuilt(IEditorClient client, string op, string id, BuiltThing? thing, string done)
    {
        // It appears at once, because saving checks the whole content and takes about a second.
        BuiltThing? before = built!.Book.Things.GetValueOrDefault(id);
        int change = builtChanges[id] = builtChanges.GetValueOrDefault(id) + 1;
        ShowBuilt(id, thing);
        server.Run(async () =>
        {
            try
            {
                await Task.Run(() => contentStore.Save(BuiltBook.FileName, null, text => BuiltFile.Write(text, id, thing), isApplied: true));
            }
            catch (Exception error) when (error is PanelException or InvalidDataException or IOException)
            {
                if (builtChanges[id] == change)
                {
                    ShowBuilt(id, before);
                }

                Result(client, op, false, error.Message);
                return;
            }

            // The content may have been loaded anew in the meantime, still without this change.
            if (builtChanges[id] == change && built.Book.Things.GetValueOrDefault(id) != thing)
            {
                ShowBuilt(id, thing);
            }

            Result(client, op, true, done);
            server.Log($"Editor: {client.Name}, world: {(thing is null ? "removed" : "saved")} {id}");
        });
    }

    private void ShowBuilt(string id, BuiltThing? thing)
    {
        built!.Set(id, thing);
        SendBuiltToAll();
    }
}
