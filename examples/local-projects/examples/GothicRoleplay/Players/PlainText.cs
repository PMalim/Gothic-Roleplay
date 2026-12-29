namespace GothicRoleplay;

/// <summary>A text from a client, before it is shown to others and saved.</summary>
public static class PlainText
{
    public static string Clean(string text, int limit)
    {
        string clean = string.Concat(text.Select(letter => char.IsControl(letter) ? ' ' : letter)).Trim();
        return clean.Length <= limit ? clean : clean[..limit].TrimEnd();
    }

    /// <summary>Keeps the lines, but at most one empty line in a row.</summary>
    public static string CleanLines(string text, int limit, int lineLimit)
    {
        var lines = new List<string>();
        foreach (string line in text.ReplaceLineEndings("\n").Split('\n').Select(line => Clean(line, limit)))
        {
            bool isRepeated = line.Length == 0 && (lines.Count == 0 || lines[^1].Length == 0);
            if (!isRepeated && lines.Count < lineLimit)
            {
                lines.Add(line);
            }
        }

        string clean = string.Join('\n', lines).Trim();
        return clean.Length <= limit ? clean : clean[..limit].TrimEnd();
    }
}
