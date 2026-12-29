using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using GothicRoleplay.Editor.Clients;

namespace GothicRoleplay.Editor;

/// <summary>Messages of the editor page: joining pieces, passing orders on and answers.</summary>
public sealed partial class EditorService
{
    private void ReceivePart(IEditorClient client, JsonElement part)
    {
        if (part.ValueKind != JsonValueKind.Object
            || !part.TryGetProperty("s", out JsonElement s) || !s.TryGetInt32(out int seq)
            || !part.TryGetProperty("i", out JsonElement i) || !i.TryGetInt32(out int index)
            || !part.TryGetProperty("n", out JsonElement n) || !n.TryGetInt32(out int count)
            || !part.TryGetProperty("name", out JsonElement nm) || nm.GetString() is not { } name || !Events.Contains(name)
            || !part.TryGetProperty("d", out JsonElement d) || d.GetString() is not { } data
            || count is < 1 or > 64 || index < 0 || index >= count) return;
        Session session = SessionOf(client);
        if (!session.Parts.TryGetValue(seq, out Incoming? incoming) || incoming.Data.Length != count)
        {
            if (session.Parts.Count > 8) session.Parts.Clear();
            session.Parts[seq] = incoming = new Incoming(name, count);
        }
        if (incoming.Data[index] is not null) return;
        incoming.Data[index] = data;
        incoming.Received++;
        incoming.Length += data.Length;
        if (incoming.Length > 1_000_000) { session.Parts.Remove(seq); return; }
        if (incoming.Received < count) return;
        session.Parts.Remove(seq);
        JsonElement payload;
        try
        {
            using JsonDocument document = JsonDocument.Parse(string.Concat(incoming.Data), DeepJson);
            payload = document.RootElement.Clone();
        }
        catch (JsonException) { return; }
        Dispatch(client, incoming.Name, payload);
    }

    private void Dispatch(IEditorClient client, string name, JsonElement payload)
    {
        Session session = SessionOf(client);
        try
        {
            switch (name)
            {
                case "bte.hello":
                    session.Open = true;
                    if (client.Player is { } editing) director.Editing.Add(editing.Id);
                    client.Send("bte.init", Catalog());
                    SendList(client);
                    SendMobs(client);
                    SendBuilt(client);
                    if (Agent(session.Agent) is { } selected) client.Send("bte.npc", Describe(selected, client));
                    break;
                case "bte.close":
                    session.Open = false;
                    if (client.Player is { } leaving && director.Editing.Remove(leaving.Id)) landedAt[leaving.Id] = server.Clock.Elapsed;
                    break;
                case "bte.select" when Int(payload, "npc") is null:
                    session.Agent = null;
                    session.DocKind = session.DocKey = null;
                    session.DocRoot = null;
                    session.Ids = null;
                    break;
                case "bte.select":
                    Select(client, session, Agent(Int(payload, "npc")));
                    break;
                case "bte.pick":
                    Select(client, session, Nearest(client));
                    break;
                case "bte.open":
                    Open(client, session, Text(payload, "kind"), payload);
                    break;
                case "bte.apply":
                    Apply(client, session, payload);
                    break;
                case "bte.check":
                    Check(client, session, payload);
                    break;
                case "bte.save":
                    Save(client, session, payload);
                    break;
                case "bte.mode":
                    Mode(client, session, payload);
                    break;
                case "bte.spawn":
                    SpawnFor(client, session, payload);
                    break;
                case "bte.act":
                    Act(client, session, payload);
                    break;
                case "bte.need":
                    if (Agent(Int(payload, "npc")) is { } needy && Text(payload, "need") is { Length: > 0 } need)
                        needy.Board.Set("need." + need, Math.Clamp(Number(payload, "value") ?? 0, 0, 1));
                    break;
                case "bte.bb":
                    SetBoard(client, payload);
                    break;
                case "bte.mob.save":
                    SaveMob(client, payload);
                    break;
                case "bte.mob.remove":
                    RemoveMob(client, payload);
                    break;
                case "bte.mob.raise":
                    RaiseMob(client, payload);
                    break;
                case "bte.build.save":
                    SaveBuilt(client, payload);
                    break;
                case "bte.build.remove":
                    RemoveBuilt(client, payload);
                    break;
                case "bte.time":
                    if (Text(payload, "time") is { Length: > 0 } time)
                    {
                        int minutes = Schedule.ParseMinutes(time);
                        server.SetTime(new GameTime(minutes / 60 % 24, minutes % 60));
                    }
                    break;
            }
        }
        catch (Exception error) when (error is FormatException or InvalidOperationException or ArgumentException or GothicApiException or ObjectDisposedException or KeyNotFoundException)
        {
            Result(client, name, false, error.Message);
        }
    }

    private void Result(IEditorClient client, string op, bool ok, string text, string? node = null) =>
        client.Send("bte.result", new JsonObject { ["op"] = op, ["ok"] = ok, ["text"] = text, ["node"] = node });

    private static string? NodeId(TreeDefinitionException error)
    {
        MatchCollection matches = EditorIdPattern().Matches(error.Message);
        return matches.Count > 0 ? matches[^1].Groups[1].Value : null;
    }

    private static string? Text(JsonElement payload, string key) =>
        payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty(key, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int? Int(JsonElement payload, string key)
    {
        if (payload.ValueKind != JsonValueKind.Object || !payload.TryGetProperty(key, out JsonElement value)) return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number)) return number;
        if (value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) return number;
        return null;
    }

    private static double? Number(JsonElement payload, string key) =>
        payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty(key, out JsonElement value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;
}
