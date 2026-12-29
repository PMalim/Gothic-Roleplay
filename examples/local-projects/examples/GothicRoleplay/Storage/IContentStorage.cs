namespace GothicRoleplay.Storage;

/// <summary>Where the world content is kept.</summary>
public interface IContentStorage
{
    Task<ContentSet> Load();

    /// <summary>Writes one file (null: removes it) and returns remarks for the author.</summary>
    Task<IReadOnlyList<string>> Save(string path, string? before, string? text);
}
