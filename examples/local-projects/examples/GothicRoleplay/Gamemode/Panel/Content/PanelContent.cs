using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Panel.Http;
using GothicRoleplay.Storage;

namespace GothicRoleplay;

/// <summary>Panel: missions, recipes, items, guilds and the rest of the content, one thing at a time.</summary>
public sealed partial class Gamemode
{
    private const int IdLength = 80;

    private void AddContentRoutes(PanelRoutes routes)
    {
        routes.Get("/api/content", request =>
        {
            string section = request.Query("section");
            return Task.FromResult<object?>(new { entries = contentStore.Entries(request.Query("path"), section).ToArray() });
        });
        routes.Post("/api/content", SaveContent);
    }

    private async Task<object?> SaveContent(PanelRequest request)
    {
        string path = request.DemandText("path");
        string section = request.Text("section");
        string id = request.Text("id");
        string newId = request.Text("newId").Trim();
        JsonNode? json = request.Demand("json") is { ValueKind: not JsonValueKind.Null } value ? JsonNode.Parse(value.GetRawText()) : null;
        if (newId.Length > IdLength || newId.Any(sign => char.IsControl(sign) || sign is '"' or '\\' or '/'))
        {
            throw new PanelException(Tr("The id is too long or has characters that are not allowed."));
        }

        SavedFile saved = await contentStore.SaveEntry(path, section, id, newId, request.Text("version"), json);
        string name = string.Join(" → ", new[] { path, section, newId.Length > 0 ? newId : id }.Where(part => part.Length > 0));
        return await Saved(request, json is null ? Tr($"removal: {name}") : Tr($"saved: {name}"), saved);
    }
}
