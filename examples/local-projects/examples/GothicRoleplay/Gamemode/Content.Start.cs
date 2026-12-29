using GothicRoleplay.Panel.Http;
using GothicRoleplay.Persistence;
using GothicRoleplay.Storage;

namespace GothicRoleplay;

/// <summary>Where the content of the world comes from: the database, or files without one.</summary>
public sealed partial class Gamemode
{
    private ContentStore contentStore = null!;
    private string contentSource = "";

    private BehaviorContent StartContent()
    {
        void Log(string text) => server.Post(s => s.Log(text));
        string gamemode = Path.GetDirectoryName(contentDirectory)!;
        string data = Path.Combine(gamemode, "player-data");
        string backups = Path.Combine(data, "panel-backups");

        if (DatabaseSettings.ConnectionString() is not { } connection)
        {
            contentStore = new ContentStore(new FileStorage(contentDirectory), backups, CheckContent, ScheduleReload);
            contentSource = $"files {contentDirectory} ({DatabaseSettings.DefaultFile} is missing)";
            return BehaviorContent.Load(Wait(contentStore.Refresh));
        }

        var database = new DatabaseStorage(new ContentRepository(connection), contentDirectory, Path.Combine(data, "content-copy"), content => CheckContent(content), Log);
        contentStore = new ContentStore(database, backups, CheckContent, ScheduleReload);
        try
        {
            ContentSet content = Wait(contentStore.Refresh);
            contentSource = "PostgreSQL";
            return BehaviorContent.Load(content);
        }
        catch (Exception error) when (error is Npgsql.NpgsqlException or TimeoutException)
        {
            server.Log($"Content: the database does not answer ({error.Message}). The world starts from the last copy, and saving returns with the database.");
            contentSource = "copy on the disk";
            contentStore.Use(database.LoadCopy());
            return BehaviorContent.Load(contentStore.Current);
        }
    }

    /// <summary>The world cannot be made without content at the start, so the game thread waits.</summary>
    private static T Wait<T>(Func<Task<T>> work) => Task.Run(work).GetAwaiter().GetResult();

    private static IReadOnlyList<string> CheckContent(ContentSet source)
    {
        BehaviorContent content = BehaviorContent.Load(source);
        AgentDirector.Validate(content, CreateRegistry(_ => { }));
        return content.Warnings;
    }

    /// <summary>
    /// A content change from a command in the game: saved in the background, the result goes to the author's chat.
    /// </summary>
    private string Author(Player caller, string done, Func<Task<SavedFile>> save)
    {
        server.Run(async () =>
        {
            string result = done;
            try
            {
                await Task.Run(save);
            }
            catch (Exception error) when (error is PanelException or InvalidDataException or IOException)
            {
                result = Tr($"Not saved: {error.Message}");
            }

            if (caller.IsConnected)
            {
                caller.SendMessage(Texts.Info, Trim(result));
            }
        });
        return Tr("Saving...");
    }
}
