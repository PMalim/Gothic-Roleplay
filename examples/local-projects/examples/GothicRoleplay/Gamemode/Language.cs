namespace GothicRoleplay;

/// <summary>Loads the language of the texts players see.</summary>
public sealed partial class Gamemode
{
    private const string LanguageFile = "pl.json";

    private void LoadLanguage()
    {
        string file = Path.Combine(contentDirectory, "..", "lang", LanguageFile);
        try
        {
            Translation.Load(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Translation.Clear();
            server.Log($"Texts stay in English: {file}: {error.Message}");
        }
    }
}
