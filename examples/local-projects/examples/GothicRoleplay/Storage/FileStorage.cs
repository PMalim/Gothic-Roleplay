using GothicRoleplay.Editor;

namespace GothicRoleplay.Storage;

/// <summary>Without a database: the behaviors/ files of the server and, while working on the project, its sources too.</summary>
public sealed class FileStorage(string directory) : IContentStorage
{
    public Task<ContentSet> Load() => Task.FromResult(ContentSet.FromDirectory(directory));

    public Task<IReadOnlyList<string>> Save(string path, string? before, string? text)
    {
        var notes = new List<string>();
        foreach (string target in EditorService.ContentDirectoriesOf(directory))
        {
            string file = Path.Combine(target, path);
            string? known = File.Exists(file) ? File.ReadAllText(file) : null;
            if (target != directory && known?.ReplaceLineEndings("\n") != before?.ReplaceLineEndings("\n"))
            {
                notes.Add(Tr($"The project sources have another version of {path}, so it was not changed there. The next deployment will overwrite the one from the panel."));
            }
            else if (text is null)
            {
                File.Delete(file);
            }
            else
            {
                TextFile.Write(file, text);
            }
        }

        return Task.FromResult<IReadOnlyList<string>>(notes);
    }
}
