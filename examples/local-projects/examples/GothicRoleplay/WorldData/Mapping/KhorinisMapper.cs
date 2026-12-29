using System.Text;
using GothicRoleplay.Items;

namespace GothicRoleplay.WorldData;

/// <summary>The result of mapping, with the characters that could not be placed.</summary>
public sealed record MappingResult(KhorinisMap Map, StationMap Stations, Life.ChestMap Chests, int Waypoints, int Freepoints, IReadOnlyList<string> Skipped);

/// <summary>
/// Maps Khorinis from an installed Gothic: who is placed where and with what day (GOTHIC.DAT), and where those places lie
/// (NEWWORLD.ZEN). Animals and monsters are skipped.
/// </summary>
public sealed partial class KhorinisMapper
{
    private const string WorldName = "NEWWORLD.ZEN";
    internal const string ScriptPath = "_work/Data/Scripts/_compiled/GOTHIC.DAT";
    private const string StartupPrefix = "STARTUP_NEWWORLD_PART_";
    private const string DragonPart = "_DRAGON_";
    private const int FirstMonsterGuild = 17;

    private readonly ScriptFile script;
    private readonly ZenWorld world;
    private readonly GroupRules rules;
    private readonly IReadOnlyDictionary<string, NpcStats> stats;
    private readonly Dictionary<string, List<(int From, int To)>> taken = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> skipped = [];
    private readonly Encoding encoding;

    private sealed record NpcStats(int Health, int Strength, int Skill);

    private KhorinisMapper(ScriptFile script, ZenWorld world, GroupRules rules, IReadOnlyDictionary<string, NpcStats> stats)
    {
        this.script = script;
        this.world = world;
        this.rules = rules;
        this.stats = stats;
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        encoding = Encoding.GetEncoding(1250);
    }

    /// <param name="gothicDirectory">The game folder with Data and _work.</param>
    /// <param name="dataFile">data.xml of the G2O server: health and strength of characters. No file: default values.</param>
    public static MappingResult Map(string gothicDirectory, string dataFile, GroupRules rules)
    {
        string scripts = Path.Combine(gothicDirectory, ScriptPath);
        if (!File.Exists(scripts))
        {
            throw new FileNotFoundException(Tr($"There are no Gothic scripts here: {scripts}"), scripts);
        }

        var script = new ScriptFile(File.ReadAllBytes(scripts));
        ZenWorld world = ZenWorld.Read(ReadWorld(gothicDirectory));
        var mapper = new KhorinisMapper(script, world, rules, ReadStats(dataFile));
        return mapper.Build();
    }

    /// <summary>Only items, without residents and the world.</summary>
    public static Dictionary<string, ItemInfo> ReadItems(string gothicDirectory)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var script = new ScriptFile(File.ReadAllBytes(Path.Combine(gothicDirectory, ScriptPath)));
        return GothicItemList.Read(script, Encoding.GetEncoding(1250));
    }

    internal static byte[] ReadWorld(string gothicDirectory)
    {
        // The add-on version of the world replaces the original one, like in the game.
        foreach (string archive in new[] { "Worlds_Addon.vdf", "Worlds.vdf" })
        {
            string path = Path.Combine(gothicDirectory, "Data", archive);
            if (!File.Exists(path))
            {
                continue;
            }

            using var files = new VdfArchive(path);
            if (files.Contains(WorldName))
            {
                return files.Read(WorldName);
            }
        }

        throw new FileNotFoundException(Tr($"There is no world {WorldName} in {Path.Combine(gothicDirectory, "Data")}."));
    }

    private string Decode(string text) => encoding.GetString(Encoding.Latin1.GetBytes(text));
}
