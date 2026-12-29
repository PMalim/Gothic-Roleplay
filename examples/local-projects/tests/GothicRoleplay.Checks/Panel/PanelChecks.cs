using GothicRoleplay.Generation;

/// <summary>The web panel: everything that works without a running game.</summary>
static class PanelChecks
{
    public static async Task Run(string behaviors, BehaviorContent content, Action<string, bool> check)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("gothic-panel-checks-");
        try
        {
            MergeChecks.Run(behaviors, check);
            PlayerEditChecks.Run(content, check);
            AccessChecks.Run(directory.FullName, check);
            StorageChecks.Rows(behaviors, check);
            await StoreChecks.Run(behaviors, directory.FullName, content, check);
            await EntryChecks.Run(behaviors, directory.FullName, content, check);
            await ServerChecks.Run(check);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    public static bool Throws<TError>(Action work) where TError : Exception
    {
        try
        {
            work();
            return false;
        }
        catch (TError)
        {
            return true;
        }
    }

    public static async Task<int> StatusOf(Func<Task> work)
    {
        try
        {
            await work();
            return 200;
        }
        catch (GothicRoleplay.Panel.Http.PanelException error)
        {
            return error.Status;
        }
    }
}

sealed class FakeClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}
