using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Editor.Clients;

namespace GothicRoleplay.Editor;

/// <summary>NPCs in the editor: the list, the choice and test orders.</summary>
public sealed partial class EditorService
{
    private NpcAgent? Agent(int? index) => index is { } i ? director.Agents.FirstOrDefault(a => a.Index == i) : null;

    private NpcAgent? Nearest(IEditorClient client)
    {
        if (client.Player is not { } player) return null;
        if (player.Focus is Npc focused && director.AgentOf(focused) is { } agent) return agent;
        Position here = player.Position;
        return director.Agents.Where(a => a.IsAlive).MinBy(a => a.Position.DistanceSquared(here));
    }

    private void Select(IEditorClient client, Session session, NpcAgent? agent)
    {
        if (agent is null) { Result(client, "bte.select", false, Tr("There is no such NPC.")); return; }
        session.Agent = agent.Index;
        client.Send("bte.npc", Describe(agent, client));
    }

    private void SendList(IEditorClient client)
    {
        Position? here = client.Player?.Position;
        var list = new JsonArray();
        foreach (NpcAgent agent in director.Agents)
        {
            list.Add(new JsonObject
            {
                ["i"] = agent.Index,
                // Id of the character in the game and its position: clicking in the world and the camera (npc/camera).
                ["id"] = agent.IsAlive ? agent.Npc?.Id.Value : null,
                ["x"] = Math.Round(agent.Position.X),
                ["y"] = Math.Round(agent.Position.Y),
                ["z"] = Math.Round(agent.Position.Z),
                ["activity"] = agent.Activity,
                ["name"] = agent.Name,
                ["label"] = agent.Spec.Label,
                ["faction"] = agent.Faction,
                ["alive"] = agent.IsAlive,
                ["hosted"] = agent.Hosted,
                ["d"] = Meters(agent, here),
                ["mode"] = agent.CustomLabel,
                ["color"] = Color(agent.Faction),
                ["path"] = agent.IsAlive ? agent.Tree?.ActivePathText(2) : null,
            });
        }
        client.Send("bte.npcs", new JsonObject { ["list"] = list, ["time"] = director.Global.Get("time")?.ToString() });
    }

    private JsonObject Describe(NpcAgent agent, IEditorClient client)
    {
        NpcSpec spec = agent.Spec;
        var needs = new JsonObject();
        foreach (string need in spec.Resident.Needs.Keys) needs[need] = Math.Round(agent.Need(need), 2);
        return new JsonObject
        {
            ["i"] = agent.Index,
            ["name"] = agent.Name,
            ["label"] = spec.Label,
            ["key"] = agent.Key,
            ["faction"] = agent.Faction,
            ["instance"] = spec.Instance.Value,
            ["alive"] = agent.IsAlive,
            ["health"] = $"{agent.Health}/{agent.MaxHealth}",
            ["activity"] = agent.Activity,
            ["mode"] = agent.CustomLabel,
            ["custom"] = agent.CustomRoot is not null,
            ["needs"] = needs,
            ["modules"] = new JsonArray([.. spec.Resident.Behaviors.Select(behavior => (JsonNode)Characters.CharacterTree.NameOf(behavior, director.Content.Blocks))]),
            ["params"] = new JsonArray([.. Characters.CharacterTree.Scope(spec, director.Content.Blocks).Keys.Order().Select(k => (JsonNode)("$" + k))]),
            ["color"] = Color(agent.Faction),
            ["d"] = Meters(agent, client.Player?.Position),
        };
    }

    /// <summary>Null in a browser: nobody stands in the world there.</summary>
    private static double? Meters(NpcAgent agent, Position? from) =>
        from is { } here ? Math.Round(agent.Position.DistanceTo(here).Centimeters / 100, 1) : null;

    private string Color(string faction)
    {
        int[] rgb = director.Content.Settings.Colors.GetValueOrDefault(faction) ?? [210, 210, 210];
        return $"#{rgb.ElementAtOrDefault(0):X2}{rgb.ElementAtOrDefault(1):X2}{rgb.ElementAtOrDefault(2):X2}";
    }

    private void SpawnFor(IEditorClient client, Session session, JsonElement payload)
    {
        string key = Text(payload, "who") ?? "";
        if (director.Content.Khorinis.Find(key) is not { } resident) { Result(client, "bte.spawn", false, Tr("There is no character ") + key); return; }
        if ((Target(payload) ?? InFront(client, 350)) is not { } home) { Result(client, "bte.spawn", false, Tr("Point at a place on the map.")); return; }
        NpcAgent agent = director.Summon(resident, home);
        if (payload.TryGetProperty("blank", out JsonElement blank) && blank.ValueKind == JsonValueKind.True)
            director.SetCustomRoot(agent, Starter(), Tr("own tree"));
        session.Agent = agent.Index;
        SendList(client);
        client.Send("bte.npc", Describe(agent, client));
        OpenNpc(client, session, agent);
        Result(client, "bte.spawn", agent.Npc is not null, agent.Npc is null ? Tr($"{agent.Name}: G2O did not create the NPC (instance {resident.Instance}).") : Tr($"Summoned: {agent.Name}. The copy disappears after a restart."));
    }

    /// <summary>The point the editor camera shows (x, y, z from the page); null: the page did not give it.</summary>
    private static Position? Target(JsonElement payload) =>
        Number(payload, "x") is { } x && Number(payload, "y") is { } y && Number(payload, "z") is { } z ? new Position((float)x, (float)y, (float)z) : null;

    private static Position? InFront(IEditorClient client, float distance)
    {
        if (client.Player is not { } player) return null;
        Position at = player.Position;
        double angle = player.Angle.Degrees * Math.PI / 180;
        return new Position(at.X + (float)Math.Sin(angle) * distance, at.Y, at.Z + (float)Math.Cos(angle) * distance);
    }

    /// <summary>The tree of a new "empty" NPC: looks around (to be rebuilt in the editor).</summary>
    private static NodeDefinition Starter() =>
        NodeDefinition.Create("Selector", Tr("root"), new { abort = "LowerPriority" },
            NodeDefinition.Create("Sequence", Tr("looks around"), null,
                NodeDefinition.Create("Wander", null, new { radius = 300 }),
                NodeDefinition.Create("Wait", null, new { seconds = new[] { 2, 4 } })));

    private void Act(IEditorClient client, Session session, JsonElement payload)
    {
        if (Agent(Int(payload, "npc")) is not { } agent) { Result(client, "bte.act", false, Tr("There is no such NPC.")); return; }
        string act = Text(payload, "act") ?? "";
        switch (act)
        {
            case "tp" when client.Player is { } player:
                player.Position = new Position(agent.Position.X + 200, agent.Position.Y + 50, agent.Position.Z);
                break;
            case "bring" when agent.Npc is { IsValid: true } npc:
                if ((Target(payload) ?? InFront(client, 300)) is not { } front) { Result(client, "bte.act", false, Tr("Point at a place on the map.")); return; }
                director.Commands.Prepare(agent);
                npc.Position = front;
                agent.Position = front;
                agent.Wake = true;
                break;
            case "kill" when agent.Npc is { IsValid: true } victim:
                victim.Health = 0;
                director.Kill(agent, null, client.Player);
                break;
            case "remove":
                director.Despawn(agent);
                if (session.Agent == agent.Index) session.Agent = null;
                break;
            case "reset":
                director.SetCustomRoot(agent, null, null);
                if (session.DocKind == "npc" && session.DocKey == agent.Index.ToString(CultureInfo.InvariantCulture)) OpenNpc(client, session, agent);
                break;
            default:
                Result(client, "bte.act", false, Tr("The NPC is dead or the action is unknown."));
                return;
        }
        SendList(client);
        if (session.Agent == agent.Index) client.Send("bte.npc", Describe(agent, client));
        Result(client, "bte.act", true, act switch
        {
            "tp" => Tr("Teleport to ") + agent.Name,
            "bring" => agent.Name + Tr(" stands in a new place."),
            "kill" => agent.Name + Tr(" died."),
            "remove" => agent.Name + Tr(" removed."),
            _ => agent.Name + Tr(": the character's behaviours are back."),
        });
    }

    private void SetBoard(IEditorClient client, JsonElement payload)
    {
        if (Agent(Int(payload, "npc")) is not { } agent || Text(payload, "key") is not { Length: > 0 } key) return;
        JsonElement value = payload.TryGetProperty("value", out JsonElement v) ? v : default;
        object? parsed = value.ValueKind switch
        {
            JsonValueKind.Number => value.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String when value.GetString() is { Length: > 0 } text => text,
            _ => null,
        };
        if (parsed is null) agent.Board.Remove(key); else agent.Board.Set(key, parsed);
        agent.Wake = true;
        Result(client, "bte.bb", true, parsed is null ? Tr($"{key} removed from the blackboard.") : $"{key} = {Blackboard.Format(parsed)}");
    }

    private void Mode(IEditorClient client, Session session, JsonElement payload)
    {
        if (Agent(Int(payload, "npc")) is not { } agent) { Result(client, "bte.mode", false, Tr("There is no such NPC.")); return; }
        string tree = Text(payload, "tree") ?? "";
        NodeDefinition? root = tree.Length == 0 ? null : NodeDefinition.Create("Use", tree, new { tree });
        if (root is not null && director.Content.Trees.Find(tree) is null) { Result(client, "bte.mode", false, Tr($"There is no tree {tree}.")); return; }
        if (director.SetCustomRoot(agent, root, root is null ? null : Tr("mode: ") + tree) is { } error) { Result(client, "bte.mode", false, error.Message, NodeId(error)); return; }
        client.Send("bte.npc", Describe(agent, client));
        if (session.DocKind == "npc" && session.DocKey == agent.Index.ToString(CultureInfo.InvariantCulture)) OpenNpc(client, session, agent);
        Result(client, "bte.mode", true, root is null ? Tr($"{agent.Name}: the character's behaviours are back.") : $"{agent.Name}: tryb {tree}.");
    }
}
