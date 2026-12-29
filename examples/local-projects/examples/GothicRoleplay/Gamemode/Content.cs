namespace GothicRoleplay;

/// <summary>The behaviors/ folder: finding it, watching changes and reloading on the fly.</summary>
public sealed partial class Gamemode
{
    private static string FindContent()
    {
        // Next to the DLL (publish / Debug copy), otherwise the server's gamemodes folder (hot reload loads the DLL from memory).
        string? location = Path.GetDirectoryName(typeof(Gamemode).Assembly.Location);
        foreach (string candidate in new[] { location is { Length: > 0 } ? Path.Combine(location, "behaviors") : "", Path.Combine("gamemodes", "GothicRoleplay", "behaviors") })
            if (candidate.Length > 0 && Directory.Exists(candidate)) return Path.GetFullPath(candidate);
        throw new DirectoryNotFoundException("The folder behaviors/ is missing next to GothicRoleplay.dll (gamemodes/GothicRoleplay/behaviors).");
    }

    private void Watch()
    {
        try
        {
            watcher = new FileSystemWatcher(contentDirectory, "*.json") { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size };
            watcher.Changed += (_, _) => ScheduleReload();
            watcher.Created += (_, _) => ScheduleReload();
            watcher.Renamed += (_, _) => ScheduleReload();
            watcher.Deleted += (_, _) => ScheduleReload();
            watcher.EnableRaisingEvents = true;
        }
        catch (Exception error) when (error is IOException or ArgumentException or PlatformNotSupportedException)
        {
            server.Log($"Gothic Roleplay: no automatic reload of JSON ({error.Message}); use /reload.");
        }
    }

    // Editors write a file in several steps: reload once, 400 ms after the last change (background thread -> Post).
    private void ScheduleReload()
    {
        int version = Interlocked.Increment(ref reloadVersion);
        _ = Task.Delay(400).ContinueWith(_ =>
        {
            if (version == Volatile.Read(ref reloadVersion)) server.Post(_ => LoadContent(version));
        }, TaskScheduler.Default);
    }

    /// <summary>
    /// Loads the content anew; an error keeps the previous version and goes to the log and the chat of players.
    /// </summary>
    private void ReloadContent() => LoadContent(Interlocked.Increment(ref reloadVersion));

    private void LoadContent(int version) => server.Run(async () =>
    {
        string result;
        bool isLoaded = false;
        try
        {
            BehaviorContent content = await Task.Run(async () => BehaviorContent.Load(await contentStore.Refresh()));
            if (director is null || version != Volatile.Read(ref reloadVersion))
            {
                // A newer change is already on its way.
                return;
            }

            int nodes = AgentDirector.Validate(content, registry);
            director.Reload(content);
            WarnAbout(content);
            foreach (Player player in server.Players)
            {
                SendCatalog(player);
            }

            SendPlacesToAll();
            built.SendAllToEverybody();
            foreach (Player player in server.Players)
            {
                LeaveShrine(player);
                ApplyFaith(player);
            }

            isLoaded = true;
            result = Tr($"Content reloaded: {content.Khorinis.Residents.Count} characters, {content.Blocks.Blocks.Count} behaviour blocks, {content.Trees.Names.Count()} trees, {nodes} nodes; {director.Agents.Count} NPCs have new trees.");
        }
        catch (Exception error) when (error is TreeDefinitionException or InvalidDataException or IOException or System.Text.Json.JsonException or FormatException or Npgsql.NpgsqlException or TimeoutException)
        {
            result = Tr("Error in the content (the previous version still works): ") + error.Message;
        }

        server.Log(result);
        foreach (Player player in server.Players)
        {
            player.SendMessage(isLoaded ? Texts.Info : Texts.Error, Trim(result));
        }

        editor?.ContentReloaded(result, isLoaded);
    });

    private void WarnAbout(BehaviorContent content)
    {
        foreach (string warning in content.Warnings)
        {
            server.Log(warning);
        }
    }

    private static string Trim(string text) => text.Length <= 400 ? text : text[..397] + "...";
}
