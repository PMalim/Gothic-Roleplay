using System.Text.Json;
using GothicRoleplay.Editor.Clients;
using GothicRoleplay.Panel.Http;

namespace GothicRoleplay;

/// <summary>Panel: the behaviour tree editor, the same as under F4, with a browser as the client.</summary>
public sealed partial class Gamemode
{
    private const int MostEditors = 20;
    private static readonly TimeSpan PollTime = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan EditorPatience = TimeSpan.FromMinutes(1);

    private readonly Dictionary<string, WebEditor> webEditors = [];

    private sealed class WebEditor
    {
        public WebEditorClient Client { get; } = new();
        public DateTimeOffset SeenAt { get; set; }
    }

    private void AddTreeRoutes(PanelRoutes routes)
    {
        routes.Get("/api/trees/poll", async request =>
        {
            WebEditorClient client = await game.Ask(() => EditorFor(request.Query("client")));
            return new { messages = await client.Receive(PollTime, request.Stopping) };
        });
        routes.Post("/api/trees/send", async request =>
        {
            await game.Do(() => ReceiveFromEditor(request));
            return null;
        });
    }

    private WebEditorClient EditorFor(string id)
    {
        DateTimeOffset now = DateTimeOffset.Now;
        foreach ((string key, WebEditor old) in webEditors.Where(item => now - item.Value.SeenAt > EditorPatience).ToArray())
        {
            editor?.Leave(old.Client);
            webEditors.Remove(key);
        }

        if (!webEditors.TryGetValue(id, out WebEditor? found))
        {
            if (id.Length is 0 or > 64 || webEditors.Count >= MostEditors)
            {
                throw new PanelException(Tr("Too many open editors."));
            }

            webEditors[id] = found = new WebEditor();
        }

        found.SeenAt = now;
        return found.Client;
    }

    private void ReceiveFromEditor(PanelRequest request)
    {
        WebEditorClient client = EditorFor(request.DemandText("client"));
        foreach (JsonElement message in request.Demand("messages").EnumerateArray())
        {
            string name = message.GetProperty("name").GetString() ?? "";
            if (name is "bte.save" or "bte.act" or "bte.apply" or "bte.spawn" or "bte.mob.save" or "bte.mob.remove")
            {
                Report(request, $"tree editor: {name["bte.".Length..]}");
            }

            editor?.Receive(client, name, message.GetProperty("payload"));
        }
    }
}
