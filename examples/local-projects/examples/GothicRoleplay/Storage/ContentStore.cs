using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using GothicRoleplay.Panel.Content;
using GothicRoleplay.Panel.Http;

namespace GothicRoleplay.Storage;

/// <summary>A content file and a hash of its text, which shows that somebody changed it in the meantime.</summary>
internal sealed record ContentFile(string Path, string Text, string Version);

internal sealed record SavedFile(string Version, IReadOnlyList<string> Notes);

/// <summary>
/// The only way to the world content: the panel, the F4 editor and commands. A new version is first loaded on trial together
/// with all the rest, so a broken one never gets into the game. The previous one stays in the backup folder.
/// </summary>
/// <param name="check">Loads the content on trial and returns warnings; throws when it is wrong.</param>
/// <param name="changed">Called after saving.</param>
internal sealed class ContentStore(IContentStorage storage, string backups, Func<ContentSet, IReadOnlyList<string>> check, Action changed)
{
    private const int BackupsPerFile = 20;
    /// <summary>Made from the game files, so a manual change would be lost.</summary>
    private static readonly string[] Generated = ["khorinis.json", "gothic-items.json", "gothic-stations.json", "gothic-chests.json"];

    private readonly SemaphoreSlim turn = new(1);
    private ContentSet current = new(new Dictionary<string, string>());

    public ContentSet Current => Volatile.Read(ref current);

    public static bool IsGenerated(string path) => Generated.Contains(path, StringComparer.OrdinalIgnoreCase);

    /// <summary>Without asking the storage, e.g. the copy from a start without a database.</summary>
    public void Use(ContentSet content) => Volatile.Write(ref current, content);

    /// <summary>Reads the storage anew.</summary>
    public async Task<ContentSet> Refresh()
    {
        await turn.WaitAsync().ConfigureAwait(false);
        try
        {
            Use(await storage.Load().ConfigureAwait(false));
            return Current;
        }
        finally
        {
            turn.Release();
        }
    }

    public IReadOnlyList<object> List() =>
    [
        .. Current.Paths.OrderBy(path => path.Count(sign => sign == '/')).ThenBy(path => path, StringComparer.Ordinal)
            .Select(path => new { path, size = Current.Find(path)!.Length, isGenerated = IsGenerated(path) }),
    ];

    public ContentFile? Find(string path)
    {
        Demand(path);
        return Current.Find(path) is { } text ? new ContentFile(path, text, VersionOf(text)) : null;
    }

    /// <param name="version">Hash of the version the author changed; empty: the file is to be created; null: the change checks by itself.</param>
    /// <param name="change">Gets the present text (null: no file) and returns the new one; null removes the file.</param>
    /// <param name="isApplied">The caller puts the change into the game by itself, so nothing has to be loaded anew.</param>
    public async Task<SavedFile> Save(string path, string? version, Func<string?, string?> change, bool isApplied = false)
    {
        Demand(path);
        if (IsGenerated(path))
        {
            throw new PanelException(Tr($"{path} is made automatically, so it cannot be changed here."));
        }

        await turn.WaitAsync().ConfigureAwait(false);
        try
        {
            SavedFile saved = await Replace(path, version, change).ConfigureAwait(false);
            if (!isApplied)
            {
                changed();
            }

            return saved;
        }
        catch (Exception error) when (error is Npgsql.NpgsqlException or TimeoutException)
        {
            throw new PanelException(Tr($"The database does not answer, so nothing was saved ({error.Message})."), 503);
        }
        finally
        {
            turn.Release();
        }
    }

    public IReadOnlyList<string> Check(string path, string? text)
    {
        Demand(path);
        return Check(Current.With(path, text));
    }

    private IReadOnlyList<string> Check(ContentSet content)
    {
        try
        {
            return check(content);
        }
        catch (Exception error) when (error is InvalidDataException or TreeDefinitionException or System.Text.Json.JsonException or FormatException)
        {
            throw new PanelException(error.Message, 422);
        }
    }

    private async Task<SavedFile> Replace(string path, string? version, Func<string?, string?> change)
    {
        // Somebody may have changed the storage behind our back.
        Use(await storage.Load().ConfigureAwait(false));
        string? before = Current.Find(path);
        if (version is not null && VersionOf(before) != version)
        {
            throw new PanelException(
                before is null ? Tr($"{path}: somebody removed it in the meantime.") : Tr($"{path}: somebody changed it in the meantime. Load it again so that their changes are not lost."),
                409);
        }

        string? text = change(before);
        ContentSet wanted = Current.With(path, text);
        var notes = new List<string>(Check(wanted));
        notes.AddRange(await storage.Save(path, before, text).ConfigureAwait(false));
        Use(wanted);
        Backup(path, before);
        return new SavedFile(VersionOf(text), notes);
    }

    private void Backup(string path, string? text)
    {
        if (text is null)
        {
            return;
        }

        string name = path.Replace('/', '~');
        Directory.CreateDirectory(backups);
        File.WriteAllText(Path.Combine(backups, $"{name}.{DateTime.Now:yyyyMMdd-HHmmss-fff}"), text);
        foreach (string old in Directory.EnumerateFiles(backups, name + ".*").OrderDescending(StringComparer.Ordinal).Skip(BackupsPerFile))
        {
            File.Delete(old);
        }
    }

    private static void Demand(string path)
    {
        bool isSafe = path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            && path.Split('/').All(part => part.Length > 0 && part[0] != '.' && part.All(sign => char.IsAsciiLetterOrDigit(sign) || sign is '-' or '_' or '.'));
        if (!isSafe)
        {
            throw new PanelException(Tr($"The file name '{path}' is not allowed."));
        }
    }

    /// <summary>Line endings do not count as a change.</summary>
    internal static string VersionOf(string? text) =>
        text is null ? "" : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ReplaceLineEndings("\n"))))[..16];
}
