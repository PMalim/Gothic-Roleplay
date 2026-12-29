using GothicRoleplay.Panel;
using GothicRoleplay.Panel.Http;

namespace GothicRoleplay;

/// <summary>
/// Panel: restarting the server. The process only ends itself, so it is offered where something starts it again
/// (docker with "restart", GOTHIC_SUPERVISED=true); elsewhere the button would switch the server off.
/// </summary>
public sealed partial class Gamemode
{
    private const string SupervisedVariable = "GOTHIC_SUPERVISED";
    /// <summary>For the players to read the notice and for the page to get its answer.</summary>
    private static readonly TimeSpan RestartNotice = TimeSpan.FromSeconds(5);

    private static readonly bool CanRestart = string.Equals(Environment.GetEnvironmentVariable(SupervisedVariable), "true", StringComparison.OrdinalIgnoreCase);

    private TimeSpan? restartsAt;

    private void AddRestartRoute(PanelRoutes routes)
    {
        server.Events.Tick.Subscribe(e =>
        {
            if (e.Elapsed >= restartsAt)
            {
                restartsAt = null;
                server.Log("The server closes to start again.");
                // Saving happens in Stop, as at every other end of the server.
                server.Exit();
            }
        });
        routes.Post("/api/restart", async request =>
        {
            if (!CanRestart)
            {
                throw new PanelException(Tr("Nothing would start this server again, so restart it by hand."), 409);
            }

            await game.Do(() =>
            {
                if (restartsAt is not null)
                {
                    return;
                }

                restartsAt = server.Clock.Elapsed + RestartNotice;
                Report(request, Tr("restart of the server"));
                foreach (Player player in server.Players)
                {
                    player.SendMessage(ColorRgb.Gold, Tr("The server restarts in a few seconds. Join again in a moment."));
                }
            });
            return null;
        });
    }
}
