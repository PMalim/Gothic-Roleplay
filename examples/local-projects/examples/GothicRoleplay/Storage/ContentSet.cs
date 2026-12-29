using GothicRoleplay.Npcs.Authoring;

namespace GothicRoleplay.Storage;

/// <summary>
/// The whole content of the world in memory: a path with "/" → JSON text. The gamemode loads from it, no matter whether it
/// came from the database or from files.
/// </summary>
public sealed class ContentSet(IReadOnlyDictionary<string, string> texts)
{
    public IEnumerable<string> Paths => texts.Keys.Order(StringComparer.Ordinal);

    public string? Find(string path) => texts.GetValueOrDefault(path);

    /// <summary>Files directly in this folder: the name without the extension, and the text.</summary>
    public IEnumerable<(string Name, string Text)> In(string folder) => Paths
        .Where(path => path.StartsWith(folder + "/", StringComparison.Ordinal) && path.IndexOf('/', folder.Length + 1) < 0)
        .Select(path => (Path.GetFileNameWithoutExtension(path), texts[path]));

    /// <summary>Kopia z nowym tekstem; null usuwa.</summary>
    public ContentSet With(string path, string? text)
    {
        var changed = new Dictionary<string, string>(texts, StringComparer.Ordinal);
        if (text is null)
        {
            changed.Remove(path);
        }
        else
        {
            changed[path] = text;
        }

        return new ContentSet(changed);
    }

    public static ContentSet FromDirectory(string directory) => new(Directory
        .EnumerateFiles(directory, "*.json", SearchOption.AllDirectories)
        .Select(file => (Path: Path.GetRelativePath(directory, file).Replace('\\', '/'), File: file))
        // Hints for editors, written from the code.
        .Where(found => found.Path != NpcSchema.FileName)
        .ToDictionary(found => found.Path, found => File.ReadAllText(found.File), StringComparer.Ordinal));

    /// <summary>Writes it as files, only those that differ.</summary>
    public void WriteTo(string directory)
    {
        Directory.CreateDirectory(directory);
        foreach (string old in FromDirectory(directory).Paths.Where(path => !texts.ContainsKey(path)))
        {
            File.Delete(Path.Combine(directory, old));
        }

        foreach ((string path, string text) in texts)
        {
            string file = Path.Combine(directory, path);
            if (!File.Exists(file) || File.ReadAllText(file) != text)
            {
                TextFile.Write(file, text);
            }
        }
    }
}
