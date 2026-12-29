using System.Text;

namespace GothicRoleplay.Storage;

internal static class TextFile
{
    /// <summary>Through a file next to it, so nobody reads half a text.</summary>
    public static void Write(string file, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file + ".tmp", text, new UTF8Encoding(false));
        File.Move(file + ".tmp", file, overwrite: true);
    }
}
