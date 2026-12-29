using System.Net;
using System.Text.Json;

namespace GothicRoleplay.Panel.Http;

/// <summary>
/// The HTTP server of the panel. Works outside the game thread: handlers ask the game for data themselves (GameThread).
/// Without a session only the files of the page and signing in are available.
/// </summary>
internal sealed class PanelServer(PanelSettings settings, PanelRoutes routes, Action<string> log, TimeProvider? clock = null) : IDisposable
{
    private const string Cookie = "gothic_panel";
    private const int LargestLogin = 1024;
    private const int LargestBody = 2 * 1024 * 1024;
    private static readonly TimeSpan FailureDelay = TimeSpan.FromMilliseconds(400);

    private readonly PanelSessions sessions = new(settings.Password, clock ?? TimeProvider.System);
    private readonly CancellationTokenSource stopping = new();
    private HttpListener? listener;
    private bool isOpenToNetwork;

    public bool Start()
    {
        foreach (string host in settings.IsPublic ? new[] { "+", "localhost" } : ["localhost"])
        {
            var candidate = new HttpListener { IgnoreWriteExceptions = true };
            candidate.Prefixes.Add($"http://{host}:{settings.Port}/");
            try
            {
                candidate.Start();
                isOpenToNetwork = host == "+";
            }
            catch (HttpListenerException error)
            {
                candidate.Close();
                log(host == "+"
                    ? $"Web panel: the system does not allow listening on the network ({error.Message}). The command granting it is in docs/panel.md; localhost only for now."
                    : $"Web panel does not work: port {settings.Port} is taken or blocked ({error.Message}).");
                continue;
            }

            listener = candidate;
            _ = Task.Run(() => Accept(candidate));
            log($"Web panel: http://localhost:{settings.Port}/ (password: {PanelSettings.FileName})");
            return true;
        }

        return false;
    }

    public void Dispose()
    {
        stopping.Cancel();
        listener?.Close();
    }

    private async Task Accept(HttpListener source)
    {
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                HttpListenerContext context = await source.GetContextAsync().ConfigureAwait(false);
                _ = Task.Run(() => Handle(context));
            }
            catch (Exception error) when (error is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                if (!source.IsListening)
                {
                    return;
                }
            }
        }
    }

    private async Task Handle(HttpListenerContext context)
    {
        var reply = new PanelReply(context);
        try
        {
            reply.Protect();
            // Windows matches "localhost" by the Host header alone, so anyone in the network could claim it.
            if (!isOpenToNetwork && !(context.Request.RemoteEndPoint is { } from && IPAddress.IsLoopback(from.Address)))
            {
                throw new PanelException(Tr("The panel only works on the computer with the server."), 403);
            }

            await Answer(context.Request, reply).ConfigureAwait(false);
        }
        catch (PanelException error)
        {
            await reply.TryJson(error.Status, new { error = error.Message }).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            await reply.TryJson(400, new { error = Tr("The request is not valid JSON.") }).ConfigureAwait(false);
        }
        catch (Exception error) when (error is OperationCanceledException or TimeoutException)
        {
            await reply.TryJson(503, new { error = Tr("The game server does not answer.") }).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            Report($"Web panel: {context.Request.Url?.AbsolutePath}: {error.GetBaseException().Message}");
            await reply.TryJson(500, new { error = Tr("Server error. Details are in the server log.") }).ConfigureAwait(false);
        }
        finally
        {
            reply.Close();
        }
    }

    private async Task Answer(HttpListenerRequest request, PanelReply reply)
    {
        string path = request.Url?.AbsolutePath ?? "/";
        if (!path.StartsWith("/api/", StringComparison.Ordinal))
        {
            PanelFile page = (request.HttpMethod == "GET" ? PanelAssets.Find(path) : null) ?? throw new PanelException(Tr("There is no such page."), 404);
            await reply.File(page, "no-cache").ConfigureAwait(false);
            return;
        }

        bool isPost = request.HttpMethod == "POST";
        if (isPost && request.Headers["X-Requested-With"] is not { Length: > 0 })
        {
            // A form on another site cannot add this header.
            throw new PanelException(Tr("A request from outside the panel."), 403);
        }

        if (isPost && path == "/api/login")
        {
            await Login(request, reply).ConfigureAwait(false);
            return;
        }

        string token = request.Cookies[Cookie]?.Value ?? "";
        if (!sessions.IsOpen(token))
        {
            throw new PanelException(Tr("Log in."), 401);
        }

        if (isPost && path == "/api/logout")
        {
            sessions.Close(token);
            reply.SetCookie(Cookie, "", TimeSpan.Zero, settings.IsBehindProxy);
            await reply.Json(200, new { ok = true }).ConfigureAwait(false);
            return;
        }

        Func<PanelRequest, Task<object?>> handler = routes.Find(request.HttpMethod, path) ?? throw new PanelException(Tr("There is no such address."), 404);
        JsonElement body = isPost ? await PanelReply.ReadJson(request, LargestBody).ConfigureAwait(false) : default;
        object? result = await handler(new PanelRequest(request.QueryString, body, AddressOf(request), stopping.Token)).ConfigureAwait(false);
        await (result is PanelFile file ? reply.File(file, "private, max-age=3600") : reply.Json(200, result ?? new { ok = true })).ConfigureAwait(false);
    }

    private async Task Login(HttpListenerRequest request, PanelReply reply)
    {
        string address = AddressOf(request);
        if (sessions.LockOf(address) is { Ticks: > 0 } wait)
        {
            throw new PanelException(Tr($"Too many attempts. Wait {Math.Ceiling(wait.TotalSeconds)} s."), 429);
        }

        JsonElement body = await PanelReply.ReadJson(request, LargestLogin).ConfigureAwait(false);
        string? token = sessions.Open(address, new PanelRequest(request.QueryString, body, address, stopping.Token).Text("password"));
        if (token is null)
        {
            Report($"Web panel: wrong password from {address}.");
            await Task.Delay(FailureDelay, stopping.Token).ConfigureAwait(false);
            throw new PanelException(Tr("Wrong password."), 401);
        }

        Report($"Web panel: login from {address}.");
        reply.SetCookie(Cookie, token, PanelSessions.Longest, settings.IsBehindProxy);
        await reply.Json(200, new { ok = true }).ConfigureAwait(false);
    }

    private string AddressOf(HttpListenerRequest request) =>
        settings.IsBehindProxy && IPAddress.TryParse(request.Headers["X-Real-IP"], out IPAddress? real)
            ? real.ToString()
            : request.RemoteEndPoint?.Address.ToString() ?? "?";

    private void Report(string text)
    {
        try
        {
            log(text);
        }
        catch (ObjectDisposedException)
        {
            // The game has just stopped.
        }
    }
}
