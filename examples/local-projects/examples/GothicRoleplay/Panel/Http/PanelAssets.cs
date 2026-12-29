using System.Collections.Concurrent;
using System.Reflection;
using System.Text;

namespace GothicRoleplay.Panel.Http;

/// <summary>Files of the page built into the DLL: Panel/Web, and the tree editor from Editor/web under trees/.</summary>
internal static class PanelAssets
{
    private const string Prefix = "panel/";
    private const string Texts = "trees/TEXTS.JS";
    private static readonly Dictionary<string, string> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8",
        [".svg"] = "image/svg+xml",
    };

    private static readonly ConcurrentDictionary<string, PanelFile?> Loaded = new(StringComparer.Ordinal);

    public static PanelFile? Find(string path) => Loaded.Count > 200 ? Read(path) : Loaded.GetOrAdd(path, Read);

    private static PanelFile? Read(string path)
    {
        string name = path is "/" ? "index.html" : path.TrimStart('/');
        if (name == Texts)
        {
            return new PanelFile(Encoding.UTF8.GetBytes(Translation.PageScript), Types[".js"]);
        }

        using Stream? resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(Prefix + name);
        if (resource is null || !Types.TryGetValue(Path.GetExtension(name), out string? type))
        {
            return null;
        }

        var content = new byte[resource.Length];
        resource.ReadExactly(content);
        return new PanelFile(content, type);
    }
}
