using GothicRoleplay.Panel.Http;
using GothicRoleplay.Players;

/// <summary>Who gets in: panel sessions and bans.</summary>
static class AccessChecks
{
    public static void Run(string directory, Action<string, bool> check)
    {
        Sessions(check);
        Bans(Path.Combine(directory, "bans.json"), check);
    }

    private static void Sessions(Action<string, bool> check)
    {
        var clock = new FakeClock();
        var sessions = new PanelSessions("correct-password", clock);
        string token = sessions.Open("a", "correct-password")!;
        check("Panel: a session opens and closes", sessions.IsOpen(token) && !sessions.IsOpen("") && !sessions.IsOpen(token.ToLowerInvariant()));
        clock.Now += TimeSpan.FromMinutes(110);
        check("Panel: a used session stays", sessions.IsOpen(token));
        clock.Now += TimeSpan.FromMinutes(121);
        check("Panel: an idle session ends", !sessions.IsOpen(token));

        for (int i = 0; i < 4; i++) sessions.Open("b", "wrong");
        check("Panel: four mistakes are fine", sessions.LockOf("b") == TimeSpan.Zero);
        sessions.Open("b", "wrong");
        check("Panel: the fifth mistake locks only that address", sessions.LockOf("b") > TimeSpan.Zero && sessions.LockOf("a") == TimeSpan.Zero);
        clock.Now += TimeSpan.FromSeconds(61);
        check("Panel: the lock ends", sessions.LockOf("b") == TimeSpan.Zero && sessions.Open("b", "correct-password") is not null);
        string closed = sessions.Open("a", "correct-password")!;
        sessions.Close(closed);
        check("Panel: logging out ends the session", !sessions.IsOpen(closed));
    }

    private static void Bans(string file, Action<string, bool> check)
    {
        var now = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
        BanBook book = BanBook.Load(file);
        book.Add(new Ban { Id = "one", Nickname = "Zły", Key = "key", CreatedAt = now, Until = now.AddHours(1) });
        check("Ban: strangers come in", book.Find(new PlayerTrace("other", "uid", "serial", "1.1.1.1"), now) is null);
        check("Ban: the character is stopped", book.Find(new PlayerTrace("key", "uid", "serial", "1.1.1.1"), now) is not null);
        book = BanBook.Load(file);
        check("Ban: a new nickname on the same computer is stopped, also after a restart", book.Find(new PlayerTrace("new", "", "serial", ""), now) is not null);
        check("Ban: unknown data never matches", book.Find(new PlayerTrace("new", "", "", ""), now) is null);
        check("Ban: it ends", book.Find(new PlayerTrace("key", "uid", "serial", ""), now.AddHours(2)) is null);
        check("Ban: it can be lifted", book.Remove("one") is not null && BanBook.Load(file).All.Count == 0);
        File.WriteAllText(file, "[{");
        check("Ban: a broken file is not ignored", PanelChecks.Throws<InvalidDataException>(() => BanBook.Load(file)));
    }
}
