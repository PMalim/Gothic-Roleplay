using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace GothicRoleplay.Localization;

/// <summary>
/// Texts people see. The code holds them in English, and lang/&lt;language&gt;.json, section "server", gives the translation
/// (docs/translation.md). A text without one stays English.
/// </summary>
public static class Translation
{
    private static readonly JsonSerializerOptions Readable = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static IReadOnlyDictionary<string, string> texts = new Dictionary<string, string>();

    /// <summary>What Editor/web/TRANSLATE.JS needs to translate the web pages.</summary>
    public static string PageScript { get; private set; } = "";

    /// <summary>"Hello" → the translation of "Hello".</summary>
    public static string Tr(string text) => texts.GetValueOrDefault(text, text);

    /// <summary>$"Hello {name}" → the translation of "Hello {0}" with the name in the place it has there.</summary>
    public static string Tr(ref TranslatedText text) => text.Finish();

    public static void Load(string file)
    {
        texts = Read(file, "server");
        var page = new { language = Path.GetFileNameWithoutExtension(file), texts = Read(file, "panel") };
        PageScript = $"window.TRANSLATION = {JsonSerializer.Serialize(page, Readable)};";
    }

    public static void Clear()
    {
        texts = new Dictionary<string, string>();
        PageScript = "";
    }

    /// <summary>One section of a language file: English text → translation.</summary>
    public static IReadOnlyDictionary<string, string> Read(string file, string section)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(file));
        return document.RootElement.TryGetProperty(section, out JsonElement found)
            ? found.Deserialize<Dictionary<string, string>>() ?? []
            : new Dictionary<string, string>();
    }
}

/// <summary>Made by the compiler from an interpolated string: keeps the text and its values apart until it is translated.</summary>
[InterpolatedStringHandler]
public ref struct TranslatedText(int literalLength, int valueCount)
{
    private readonly StringBuilder key = new(literalLength + valueCount * 3);
    private readonly List<string> values = new(valueCount);

    public readonly void AppendLiteral(string text) => key.Append(text);

    public readonly void AppendFormatted<T>(T value, string? format = null)
    {
        key.Append('{').Append(values.Count).Append('}');
        values.Add(value is IFormattable number ? number.ToString(format, null) : value?.ToString() ?? "");
    }

    internal readonly string Finish()
    {
        string text = Translation.Tr(key.ToString());
        var result = new StringBuilder(text.Length + 32);
        for (int i = 0; i < text.Length; i++)
        {
            bool isValue = text[i] == '{' && i + 2 < text.Length && text[i + 2] == '}' && char.IsAsciiDigit(text[i + 1]) && text[i + 1] - '0' < values.Count;
            if (!isValue)
            {
                result.Append(text[i]);
                continue;
            }

            result.Append(values[text[i + 1] - '0']);
            i += 2;
        }

        return result.ToString();
    }
}
