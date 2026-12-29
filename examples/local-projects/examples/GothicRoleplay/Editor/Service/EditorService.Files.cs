using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using GothicRoleplay.Editor.Clients;
using GothicRoleplay.Panel.Http;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Editor;

/// <summary>Saving trees and their layout to files.</summary>
public sealed partial class EditorService
{
    /// <summary>Where the nodes of trees lie on the canvas.</summary>
    private const string LayoutFile = "editor-layout.json";

    private sealed record LayoutBook(Dictionary<string, double[][]> Layouts);

    [GeneratedRegex(@"\[#([^\]]+)\]")]
    private static partial Regex EditorIdPattern();

    private void Save(IEditorClient client, Session session, JsonElement payload)
    {
        string name = Text(payload, "name") ?? "";
        if (!TreeName().IsMatch(name)) { Result(client, "bte.save", false, Tr("Name of the tree: letters, digits, dots, hyphens (e.g. wolf.custom).")); return; }
        NodeDefinition root;
        try { root = RootOf(payload); }
        catch (TreeDefinitionException error) { Result(client, "bte.save", false, error.Message, NodeId(error)); return; }
        if (EditorDocs.Walk(root).Any(d => d.Type.Equals("Use", StringComparison.OrdinalIgnoreCase) && d.Args.TryGetValue("tree", out JsonElement t) && t.ValueKind == JsonValueKind.String && t.GetString()!.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            Result(client, "bte.save", false, Tr($"The tree {name} cannot use itself (Use {name})."));
            return;
        }
        // Parameterised subtrees ($target, $lines...) are fine: they get their values where they are used.
        NpcAgent? agent = Agent(session.Agent);
        if (director.TryBuild(root, agent, out TreeDefinitionException? failure) is null && !failure!.IsMissingParameter)
        {
            Result(client, "bte.save", false, failure.Message, NodeId(failure));
            return;
        }
        string relative = director.Content.Trees.SourceOf(name) ?? "trees/" + (Text(payload, "file") is { Length: > 0 } file && TreeName().IsMatch(file) ? file.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? file : file + ".json" : "editor.json");
        JsonObject json = EditorDocs.ToFile(root, registry);
        double[][] layout = EditorDocs.Layout(root);
        server.Run(async () =>
        {
            try
            {
                await Task.Run(() => contentStore.Save(relative, null, text => TreeFiles.Upsert(text ?? TreeFiles.NewFileText, name, json)));
                await Task.Run(() => SaveLayout(name, layout));
            }
            catch (Exception error) when (error is PanelException or InvalidDataException or IOException)
            {
                Result(client, "bte.save", false, error.Message);
                return;
            }

            session.DocKind = "tree";
            session.DocKey = name;
            Result(client, "bte.save", true, Tr($"Saved {name}. It reloads in a moment."));
            server.Log($"Editor: {client.Name} saved the tree {name} ({relative})");
        });
    }

    /// <summary>
    /// The content folder of the server and, when the deployment left editor-source.txt next to the DLL, the behaviors/
    /// folder in the project sources, so files made by mapping the game survive the next deployment.
    /// </summary>
    public static IEnumerable<string> ContentDirectoriesOf(string contentDirectory)
    {
        yield return contentDirectory;
        string marker = Path.Combine(Path.GetDirectoryName(contentDirectory)!, "editor-source.txt");
        if (!File.Exists(marker)) yield break;
        string source = File.ReadAllText(marker).Trim();
        if (source.Length > 0 && Directory.Exists(source) && !Path.GetFullPath(source).Equals(Path.GetFullPath(contentDirectory), StringComparison.OrdinalIgnoreCase))
            yield return source;
    }

    private Dictionary<string, double[][]> LoadLayout() => ReadLayout(contentStore.Current.Find(LayoutFile));

    private static Dictionary<string, double[][]> ReadLayout(string? text)
    {
        try
        {
            return text is null ? [] : JsonSerializer.Deserialize<LayoutBook>(text, Json.Options)?.Layouts ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private Task<SavedFile> SaveLayout(string name, double[][] layout) => contentStore.Save(LayoutFile, null, text =>
    {
        Dictionary<string, double[][]> all = ReadLayout(text);
        all[name] = layout;
        var book = new LayoutBook(all.OrderBy(entry => entry.Key, StringComparer.Ordinal).ToDictionary());
        return JsonSerializer.Serialize(book, Json.Options) + "\n";
    });
}
