using System.Globalization;
using System.Xml.Linq;
using GothicOnline.Api;

namespace GothicRoleplay.WorldData;

/// <summary>Instances of characters the server knows (data.xml). G2O cannot create others.</summary>
public sealed class InstanceCatalog(IEnumerable<string> names, IReadOnlyDictionary<string, PlayerVisual>? humans = null)
{
    private const string HumanModel = "HUMANS.MDS";
    private const string HumanBody = "HUM_BODY";

    private readonly Dictionary<string, PlayerVisual> humans = new(humans ?? new Dictionary<string, PlayerVisual>(), StringComparer.OrdinalIgnoreCase);
    private readonly string[] all = [.. names.Order(StringComparer.OrdinalIgnoreCase)];

    public int Count => all.Length;

    public static InstanceCatalog Load(string file) => Read(XDocument.Load(file));

    public static InstanceCatalog Read(XDocument data)
    {
        var names = new List<string>();
        var humans = new Dictionary<string, PlayerVisual>(StringComparer.OrdinalIgnoreCase);
        foreach (XElement npc in data.Root?.Element("npcs")?.Elements("npc") ?? [])
        {
            string name = npc.Element("instance")?.Value.Trim() ?? "";
            if (name.Length == 0)
            {
                continue;
            }

            names.Add(name);
            if (ReadHuman(npc) is { } look)
            {
                humans[name] = look;
            }
        }

        return new InstanceCatalog(names, humans);
    }

    /// <summary>Body and head of a human from the game; null: an animal, a monster or an unknown instance.</summary>
    public PlayerVisual? HumanLook(string instance) => humans.GetValueOrDefault(instance);

    private static PlayerVisual? ReadHuman(XElement npc)
    {
        XElement? visual = npc.Element("visual");
        string body = visual?.Element("body_model")?.Value.Trim() ?? "";
        string head = visual?.Element("head_model")?.Value.Trim() ?? "";
        bool isHuman = HumanModel.Equals(npc.Element("mds")?.Value.Trim(), StringComparison.OrdinalIgnoreCase)
            && body.StartsWith(HumanBody, StringComparison.OrdinalIgnoreCase)
            && head.Length > 0;

        return isHuman ? new PlayerVisual(body, Number(visual!, "body_tex"), head, Number(visual!, "head_tex"), 0, 0) : null;
    }

    private static int Number(XElement visual, string name) =>
        int.TryParse(visual.Element(name)?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;

    /// <summary>An exact name in any letter case; a hyphen and a space mean the same as an underscore.</summary>
    public string? Find(string text)
    {
        string wanted = Normalize(text);
        return all.FirstOrDefault(name => name.Equals(wanted, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Names that contain a text, the shortest first.</summary>
    public IReadOnlyList<string> Search(string text, int limit)
    {
        string wanted = Normalize(text);
        return wanted.Length == 0
            ? []
            : [.. all
                .Where(name => name.Contains(wanted, StringComparison.OrdinalIgnoreCase))
                .OrderBy(name => name.Length)
                .Take(limit)];
    }

    private static string Normalize(string text) => text.Trim().Replace('-', '_').Replace(' ', '_');
}
