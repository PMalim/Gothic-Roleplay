using System.Text;

namespace GothicRoleplay.WorldData;

/// <summary>Reads all items of the game from GOTHIC.DAT: weapons, armour, runes, scrolls, jewels and all the rest.</summary>
internal static class GothicItemList
{
    private const int DescriptionLines = 6;
    private const string Prototype = "ITEM";

    /// <summary>C_ITEM.MAINFLAG → kind.</summary>
    private static readonly Dictionary<int, ItemKind> Categories = new()
    {
        [1 << 1] = ItemKind.MeleeWeapon,
        [1 << 2] = ItemKind.RangedWeapon,
        [1 << 3] = ItemKind.Ammunition,
        [1 << 4] = ItemKind.Armor,
        [1 << 5] = ItemKind.Food,
        [1 << 6] = ItemKind.Document,
        [1 << 7] = ItemKind.Potion,
        [1 << 9] = ItemKind.Rune,
        [1 << 31] = ItemKind.Jewelry,
    };

    private static readonly Dictionary<string, ItemKind> Prefixes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ITSC"] = ItemKind.Scroll,
        ["ITPL"] = ItemKind.Plant,
        ["ITAT"] = ItemKind.Trophy,
        ["ITKE"] = ItemKind.Key,
        ["ITAM"] = ItemKind.Jewelry,
        ["ITRI"] = ItemKind.Jewelry,
        ["ITBE"] = ItemKind.Jewelry,
    };

    public static Dictionary<string, ItemInfo> Read(ScriptFile script, Encoding encoding)
    {
        var items = new Dictionary<string, ItemInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (string instance in script.Instances.Where(name => name.StartsWith("IT", StringComparison.OrdinalIgnoreCase)))
        {
            IReadOnlyList<ScriptAssignment> body = script.AssignmentsIn(instance);
            if (instance.Equals(Prototype, StringComparison.OrdinalIgnoreCase) || !body.Any(field => field.Field == "C_ITEM.VISUAL"))
            {
                continue;
            }

            string name = Decode(TextOf(body, "C_ITEM.NAME"), encoding);
            string title = Decode(TextOf(body, "C_ITEM.DESCRIPTION"), encoding);
            ItemKind kind = KindOf(instance, NumberOf(body, "C_ITEM.MAINFLAG") ?? 0);
            List<string> facts = FactsOf(body, encoding);
            items[instance.ToUpperInvariant()] = new ItemInfo(
                title.Length > 0 ? title : name.Length > 0 ? name : instance.ToUpperInvariant(),
                Math.Max(0, NumberOf(body, "C_ITEM.VALUE") ?? 0),
                kind,
                facts,
                GothicGear.Read(kind, body, facts, ManaSymbolOf(body, encoding)));
        }

        return items;
    }

    private static ItemKind KindOf(string instance, int category) =>
        Prefixes.TryGetValue(instance.Split('_')[0], out ItemKind known) ? known : Categories.GetValueOrDefault(category);

    /// <summary>The lines the game shows in the inventory, without the price.</summary>
    private static List<string> FactsOf(IReadOnlyList<ScriptAssignment> body, Encoding encoding)
    {
        var facts = new List<string>();
        for (int line = 0; line < DescriptionLines; line++)
        {
            string text = Decode(ValueOf(body, "C_ITEM.TEXT", line)?.Value as string ?? "", encoding).TrimEnd(':', ' ');
            ScriptAssignment? count = ValueOf(body, "C_ITEM.COUNT", line);
            if (text.Length == 0 || count?.From == "C_ITEM.VALUE")
            {
                continue;
            }

            int? number = count?.Value as int? ?? (count?.From is { } field ? NumberOf(body, field, count.FromIndex) : null);
            facts.Add(number is { } known and not 0 ? $"{text}: {known}" : text);
        }

        return facts;
    }

    /// <summary>Where the description takes the cost of the spell from.</summary>
    private static string? ManaSymbolOf(IReadOnlyList<ScriptAssignment> body, Encoding encoding) => Enumerable.Range(0, DescriptionLines)
        .Where(line => Decode(ValueOf(body, "C_ITEM.TEXT", line)?.Value as string ?? "", encoding).StartsWith(GameWords.ManaCost, StringComparison.Ordinal))
        .Select(line => ValueOf(body, "C_ITEM.COUNT", line)?.From)
        .FirstOrDefault();

    private static ScriptAssignment? ValueOf(IReadOnlyList<ScriptAssignment> body, string field, int index = 0) =>
        body.LastOrDefault(assignment => assignment.Field == field && assignment.Index == index);

    private static int? NumberOf(IReadOnlyList<ScriptAssignment> body, string field, int index = 0) =>
        ValueOf(body, field, index)?.Value as int?;

    /// <summary>Some items take their description from another field, usually the name.</summary>
    private static string TextOf(IReadOnlyList<ScriptAssignment> body, string field) =>
        ValueOf(body, field) is not { } assignment ? ""
        : assignment.Value as string is { Length: > 0 } text ? text
        : assignment.From is { } other && other != field ? ValueOf(body, other)?.Value as string ?? "" : "";

    /// <summary>The script file keeps bytes as single characters.</summary>
    private static string Decode(string text, Encoding encoding) => encoding.GetString(Encoding.Latin1.GetBytes(text)).Trim();
}
