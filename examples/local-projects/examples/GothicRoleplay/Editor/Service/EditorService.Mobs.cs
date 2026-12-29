using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Editor.Clients;
using GothicRoleplay.Editor.Mobs;
using GothicRoleplay.Life;
using GothicRoleplay.Panel.Http;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Editor;

/// <summary>
/// The mob tool: packs of animals and monsters with a fight scheme and a time of return. They go to life.json, so they
/// survive a restart, and into the game at once.
/// </summary>
public sealed partial class EditorService
{
    /// <summary>The camera points this high (cm) above the ground.</summary>
    private const float PointedAbove = 100;

    private BeastPacks? packs;

    internal void Use(BeastPacks beasts) => packs = beasts;

    private void SendMobs(IEditorClient client)
    {
        if (packs is null)
        {
            return;
        }

        Position? here = client.Player?.Position;
        IEnumerable<JsonNode> list = packs.Describe(server.Clock.Elapsed).Select(news => (JsonNode)Describe(news, here));
        client.Send("bte.mobs", new JsonObject { ["list"] = new JsonArray([.. list]) });
    }

    private JsonObject Describe(PackNews news, Position? here)
    {
        BeastPack pack = news.Pack;
        Resident? kind = director.Content.Khorinis.Find(pack.Who);
        var at = new Position(pack.X, pack.Y + PointedAbove, pack.Z);
        return new JsonObject
        {
            ["id"] = news.Id,
            ["who"] = pack.Who,
            ["scheme"] = pack.Scheme,
            ["name"] = pack.Name,
            ["title"] = pack.Name.Length > 0 ? pack.Name : kind?.Name ?? pack.Who,
            ["count"] = pack.Count,
            ["alive"] = news.Alive,
            ["spread"] = pack.Spread,
            ["respawnMinutes"] = pack.RespawnMinutes,
            ["returnsIn"] = news.ReturnsIn is { } left ? Math.Ceiling(left.TotalSeconds) : null,
            ["health"] = pack.Health,
            ["strength"] = pack.Strength,
            ["x"] = Math.Round(at.X),
            ["y"] = Math.Round(at.Y),
            ["z"] = Math.Round(at.Z),
            ["yaw"] = pack.Angle,
            ["d"] = here is { } from ? Math.Round(at.DistanceTo(from).Centimeters / 100) : null,
            ["color"] = Color(kind?.Faction ?? ""),
        };
    }

    private void SaveMob(IEditorClient client, JsonElement payload)
    {
        const string Op = "bte.mob.save";
        if (packs is null)
        {
            return;
        }

        string id = Text(payload, "id") ?? "";
        BeastPack? before = director.Content.Life.Packs.GetValueOrDefault(id);
        if (id.Length > 0 && before is null)
        {
            Result(client, Op, false, Tr("Somebody has removed this group in the meantime."));
            return;
        }

        if ((GroundAt(client, payload) ?? (before is null ? null : new Position(before.X, before.Y, before.Z))) is not { } place)
        {
            Result(client, Op, false, Tr("Point at a place on the map."));
            return;
        }

        var pack = new BeastPack
        {
            Who = Text(payload, "who") ?? "",
            Scheme = Text(payload, "scheme") ?? "",
            Name = (Text(payload, "name") ?? "").Trim(),
            // The editor does not show it, so it must not get lost.
            Community = before?.Community ?? "",
            Count = Int(payload, "count") ?? 1,
            Spread = (float)(Number(payload, "spread") ?? 300),
            RespawnMinutes = Number(payload, "respawnMinutes") ?? 30,
            Health = Int(payload, "health") ?? 0,
            Strength = Int(payload, "strength") ?? 0,
            X = MathF.Round(place.X),
            Y = MathF.Round(place.Y),
            Z = MathF.Round(place.Z),
            Angle = Number(payload, "yaw") is { } yaw ? MathF.Round((float)yaw % 360) : before?.Angle,
        };
        if (director.Content.Khorinis.Find(pack.Who) is not { } kind)
        {
            Result(client, Op, false, Tr($"There is no character '{pack.Who}'."));
            return;
        }

        try
        {
            pack.Check(director.Content.Blocks);
        }
        catch (InvalidDataException error)
        {
            Result(client, Op, false, error.Message);
            return;
        }

        if (before is null)
        {
            id = PackFile.FreeId(pack.Who, director.Content.Life.Packs.ContainsKey);
        }

        string name = pack.Name.Length > 0 ? pack.Name : kind.Name;
        StorePack(client, Op, id, pack, before is null ? Tr($"Placed: {name} ×{pack.Count}. It returns {pack.RespawnMinutes} min after death.") : Tr($"Changed: {name} ×{pack.Count}."));
    }

    private void RemoveMob(IEditorClient client, JsonElement payload)
    {
        string id = Text(payload, "id") ?? "";
        if (director.Content.Life.Packs.ContainsKey(id))
        {
            StorePack(client, "bte.mob.remove", id, null, Tr($"Removed: {id}."));
        }
    }

    private void RaiseMob(IEditorClient client, JsonElement payload)
    {
        bool isKnown = packs?.Raise(Text(payload, "id") ?? "") ?? false;
        Result(client, "bte.mob.raise", isKnown, isKnown ? Tr("The dead ones are coming back.") : Tr("Somebody has removed this group in the meantime."));
    }

    private void StorePack(IEditorClient client, string op, string id, BeastPack? pack, string done)
    {
        // It appears at once, because saving checks the whole content and takes about a second.
        BeastPack? before = director.Content.Life.Packs.GetValueOrDefault(id);
        Show(client, id, pack);
        server.Run(async () =>
        {
            try
            {
                await Task.Run(() => contentStore.Save(LifeBook.FileName, null, text => PackFile.Write(text, id, pack), isApplied: true));
            }
            catch (Exception error) when (error is PanelException or InvalidDataException or IOException)
            {
                Show(client, id, before);
                Result(client, op, false, error.Message);
                return;
            }

            // The content may have been loaded anew in the meantime, still without this change.
            Show(client, id, pack);
            Result(client, op, true, done);
            server.Log($"Editor: {client.Name}, mobs: {(pack is null ? "removed" : "saved")} {id}");
        });
    }

    private void Show(IEditorClient client, string id, BeastPack? pack)
    {
        packs!.Set(id, pack);
        packs.Update(server.Clock.Elapsed);
        SendMobs(client);
    }

    /// <summary>The map of the web panel points at the ground itself.</summary>
    private static Position? GroundAt(IEditorClient client, JsonElement payload) =>
        Target(payload) is { } at ? new Position(at.X, client.Player is null ? at.Y : at.Y - PointedAbove, at.Z) : null;
}
