using GothicRoleplay.Panel.Http;
using GothicRoleplay.Storage;

namespace GothicRoleplay;

/// <summary>Panel: behaviors/ files as text.</summary>
public sealed partial class Gamemode
{
    private void AddFileRoutes(PanelRoutes routes)
    {
        routes.Get("/api/files", _ => Task.FromResult<object?>(new { files = contentStore.List() }));
        routes.Get("/api/file", request => Task.FromResult<object?>(
            contentStore.Find(request.Query("path")) ?? throw new PanelException(Tr("There is no such file."), 404)));
        routes.Post("/api/file/check", async request => new
        {
            notes = await Task.Run(() => contentStore.Check(request.DemandText("path"), request.DemandText("text"))),
        });
        routes.Post("/api/file", async request =>
        {
            string path = request.DemandText("path");
            string text = request.DemandText("text");
            SavedFile file = await contentStore.Save(path, request.Text("version"), _ => text);
            return await Saved(request, Tr($"saved {path}"), file);
        });
    }
}
