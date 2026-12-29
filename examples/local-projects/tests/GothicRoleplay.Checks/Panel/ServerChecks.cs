using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using GothicRoleplay.Panel;
using GothicRoleplay.Panel.Http;

/// <summary>The panel's HTTP server on a free port.</summary>
static class ServerChecks
{
    private const string Password = "test-password";

    public static async Task Run(Action<string, bool> check)
    {
        int port = FreePort();
        var routes = new PanelRoutes();
        routes.Get("/api/ping", _ => Task.FromResult<object?>(new { Value = 7 }));
        routes.Post("/api/echo", request => Task.FromResult<object?>(new { text = request.DemandText("text") }));
        routes.Get("/api/broken", _ => throw new InvalidOperationException("secret detail"));
        int gameThread = 0;
        var jobs = new System.Collections.Concurrent.BlockingCollection<Action>();
        var loop = new Thread(() =>
        {
            gameThread = Environment.CurrentManagedThreadId;
            foreach (Action job in jobs.GetConsumingEnumerable())
            {
                job();
            }
        }) { IsBackground = true };
        loop.Start();
        var game = new GameThread(jobs.Add);
        // The list is lazy, as in the sheet of a player: it must be read before the answer leaves the game thread.
        routes.Get("/api/sheet", async _ => new
        {
            Player = await game.Describe(() => new { IsOnline = true, Places = new[] { 1, 2 }.Select(_ => Environment.CurrentManagedThreadId) }),
        });
        using var server = new PanelServer(new PanelSettings(Password, port, false, false), routes, _ => { });
        check("Panel server: starts", server.Start());
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri($"http://localhost:{port}") };

        check("Panel server: closed to the network", await FromNetwork(port) is null or 403);
        HttpResponseMessage page = await client.GetAsync("/");
        check("Panel server: the page is public", page.StatusCode == HttpStatusCode.OK && (await page.Content.ReadAsStringAsync()).Contains("Gothic Roleplay"));
        check("Panel server: the page is protected", page.Headers.Contains("Content-Security-Policy") && page.Headers.Contains("X-Frame-Options"));
        foreach (string path in new[] { "/js/main.js", "/js/map/worldMap.js", "/css/base.css", "/trees/BT-EDITOR.HTML", "/trees/CSHARP-CEF.JS" })
        {
            check($"Panel server: {path}", await Status(client.GetAsync(path)) == 200);
        }

        check("Panel server: unknown file", await Status(client.GetAsync("/js/nothing.js")) == 404);
        check("Panel server: data needs a password", await Status(client.GetAsync("/api/ping")) == 401 && await Status(Post(client, "/api/echo", new { text = "x" })) == 401);
        check("Panel server: a wrong password", await Status(Post(client, "/api/login", new { password = "wrong" })) is 401 or 403);
        check("Panel server: login from another site", await Status(client.PostAsJsonAsync("/api/login", new { password = Password })) == 403);
        HttpResponseMessage login = await Post(client, "/api/login", new { password = Password });
        string cookie = login.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies.First() : "";
        check("Panel server: login", login.IsSuccessStatusCode && cookie.Contains("HttpOnly", StringComparison.OrdinalIgnoreCase) && cookie.Contains("SameSite=Strict", StringComparison.OrdinalIgnoreCase));

        check("Panel server: an answer", (await client.GetStringAsync("/api/ping")).Contains("\"value\":7"));
        check("Panel server: a sheet is read on the game thread",
            (await client.GetStringAsync("/api/sheet")).Contains($"{{\"player\":{{\"isOnline\":true,\"places\":[{gameThread},{gameThread}]}}}}"));
        jobs.CompleteAdding();
        check("Panel server: a request with a body", (await (await Post(client, "/api/echo", new { text = "żółć" })).Content.ReadAsStringAsync()).Contains("żółć"));
        check("Panel server: a missing field", await Status(Post(client, "/api/echo", new { })) == 400);
        check("Panel server: a post from another site", await Status(client.PostAsJsonAsync("/api/echo", new { text = "x" })) == 403);
        check("Panel server: a too long body", await Status(Post(client, "/api/echo", new { text = new string('x', 3_000_000) })) == 413);
        HttpResponseMessage broken = await client.GetAsync("/api/broken");
        check("Panel server: an error keeps its details", (int)broken.StatusCode == 500 && !(await broken.Content.ReadAsStringAsync()).Contains("secret"));
        await Post(client, "/api/logout", new { });
        check("Panel server: logout", await Status(client.GetAsync("/api/ping")) == 401);
    }

    private static Task<HttpResponseMessage> Post(HttpClient client, string path, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-Requested-With", "panel");
        return client.SendAsync(request);
    }

    private static async Task<int> Status(Task<HttpResponseMessage> answer) => (int)(await answer).StatusCode;

    /// <summary>Through the network address of this computer, claiming to be localhost; null: there is no network or no answer.</summary>
    private static async Task<int?> FromNetwork(int port)
    {
        IPAddress? address = Dns.GetHostAddresses(Dns.GetHostName(), AddressFamily.InterNetwork).FirstOrDefault(found => !IPAddress.IsLoopback(found));
        if (address is null) return null;
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var request = new HttpRequestMessage(HttpMethod.Get, $"http://{address}:{port}/");
        request.Headers.Host = $"localhost:{port}";
        try
        {
            return (int)(await client.SendAsync(request)).StatusCode;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
