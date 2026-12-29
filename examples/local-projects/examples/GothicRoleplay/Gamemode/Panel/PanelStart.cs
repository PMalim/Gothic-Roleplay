using GothicRoleplay.Panel;
using GothicRoleplay.Panel.Http;
using GothicRoleplay.Panel.World;

namespace GothicRoleplay;

/// <summary>The web panel: a page in a browser to watch and change the world. Starts with the gamemode.</summary>
public sealed partial class Gamemode
{
    private readonly RecentLog journal = new();
    private PanelServer? panel;
    private GameThread game = null!;

    private void StartPanel()
    {
        if (PanelSettings.Load(server.Log) is not { } settings)
        {
            return;
        }

        game = new GameThread(work => server.Post(_ => work()));

        var routes = new PanelRoutes();
        AddWorldRoutes(routes);
        AddRestartRoute(routes);
        AddPlayerRoutes(routes);
        AddBanRoutes(routes);
        AddNpcRoutes(routes);
        AddFileRoutes(routes);
        AddContentRoutes(routes);
        AddAreaRoutes(routes);
        AddTreeRoutes(routes);
        panel = new PanelServer(settings, routes, text => server.Post(s => s.Log(text)));
        panel.Start();
    }

    private void StopPanel() => panel?.Dispose();

    /// <summary>An act of an administrator: to the journal on the page and to the server log.</summary>
    private void Report(PanelRequest request, string text)
    {
        journal.Add("admin", request.Address, text);
        server.Log($"Web panel ({request.Address}): {text}");
    }
}
