using System.Text.Json;
using GothicRoleplay.Rules;
using GothicRoleplay.Storage;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Npcs;

/// <summary>All own characters from the folder behaviors/npcs/. The name of the file is the id of the character.</summary>
public sealed class NpcBook(IReadOnlyDictionary<string, NpcDefinition> files)
{
    public const string DirectoryName = "npcs";
    public const string KeyPrefix = "npc:";

    public static readonly NpcBook Empty = new(new Dictionary<string, NpcDefinition>());

    /// <summary>Id of the file → character.</summary>
    public IReadOnlyDictionary<string, NpcDefinition> Files { get; } = files;

    public static string KeyOf(string id) => KeyPrefix + id.ToLowerInvariant();

    public static NpcBook Load(ContentSet content)
    {
        var files = new SortedDictionary<string, NpcDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach ((string id, string text) in content.In(DirectoryName))
        {
            files[id] = Read(id, text);
        }

        return new NpcBook(files);
    }

    public static NpcDefinition Read(string id, string json)
    {
        try
        {
            return JsonSerializer.Deserialize<NpcDefinition>(json, Json.Options)
                ?? throw new InvalidDataException(Tr($"{NameOf(id)}: the file is empty."));
        }
        catch (JsonException error)
        {
            string line = error.LineNumber is { } number ? Tr($", line {number + 1}") : "";
            throw new InvalidDataException($"{NameOf(id)}{line}: {ProblemOf(error)}", error);
        }
    }

    /// <summary>.NET describes a wrong kind of value with type names, so the path of the field is enough.</summary>
    private static string ProblemOf(JsonException error) =>
        error.Message.StartsWith("The JSON value could not", StringComparison.Ordinal)
            ? Tr($"the field '{error.Path?.TrimStart('$', '.')}' has a value of a wrong type")
            : error.Message;

    public IEnumerable<Resident> Residents(KhorinisMap khorinis) => Files
        .Select(file => NpcFactory.Create(KeyOf(file.Key), file.Value, khorinis));

    public void Check(RuleCatalog catalog, IReadOnlyCollection<string> professions, IReadOnlyCollection<string> factions, IReadOnlyCollection<string> communityFactions)
    {
        foreach ((string id, NpcDefinition npc) in Files)
        {
            Within(id, () =>
            {
                Demand(id.All(sign => char.IsAsciiLetterOrDigit(sign) || sign is '-' or '_'), Tr("the file name can only have plain letters, digits, '-' and '_'"));
                NpcFactory.Check(npc, catalog, professions, factions, communityFactions);
            });
        }
    }

    private static string NameOf(string id) => $"{DirectoryName}/{id}.json";

    private static void Within(string id, Action check)
    {
        try
        {
            check();
        }
        catch (Exception error) when (error is InvalidDataException or FormatException)
        {
            throw new InvalidDataException($"{NameOf(id)}: {error.Message}", error);
        }
    }

    private static void Demand(bool isMet, string problem)
    {
        if (!isMet)
        {
            throw new InvalidDataException(problem);
        }
    }
}
