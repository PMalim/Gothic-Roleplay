using GothicRoleplay.Items;

namespace GothicRoleplay.WorldData;

/// <summary>
/// Reads from GOTHIC.DAT what items do after use: healing, mana, lasting raises, speeding up, contents of purses. Effects
/// that depend on a condition in the script (e.g. every 25th apple) are skipped.
/// </summary>
public static class GothicItemReader
{
    private const string Gold = "ITMI_GOLD";
    private const string SealedScheme = "MAPSEALED";
    private const string SprintOverlay = "HUMANS_SPRINT.MDS";
    private const string AnimationPrefix = "ANI_";
    private const string SprintBonus = "BONUS_SPRINT";

    /// <summary>
    /// Ways of use in which the game takes the item. Letters and books (MAP) are left alone: the game opens them itself.
    /// </summary>
    private static readonly HashSet<string> Eaten = new(StringComparer.OrdinalIgnoreCase)
    {
        "FOOD", "FOODHUGE", "MEAT", "RICE", "POTION", "POTIONFAST", "JOINT",
    };

    private static readonly PlayerAttribute?[] Raised =
    [
        null, PlayerAttribute.MaxHealth, null, PlayerAttribute.MaxMana, PlayerAttribute.Strength, PlayerAttribute.Dexterity,
    ];

    public static ItemBook Read(string gothicDirectory)
    {
        string path = Path.Combine(gothicDirectory, KhorinisMapper.ScriptPath);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(Tr($"There are no Gothic scripts here: {path}"), path);
        }

        return Read(new ScriptFile(File.ReadAllBytes(path)));
    }

    private static ItemBook Read(ScriptFile script)
    {
        var book = new ItemBook();
        foreach (string instance in script.Instances.Where(name => name.StartsWith("IT", StringComparison.OrdinalIgnoreCase)))
        {
            IReadOnlyList<ScriptAssignment> body = script.AssignmentsIn(instance);
            string scheme = body.LastOrDefault(field => field.Field == "C_ITEM.SCEMENAME")?.Value as string ?? "";
            List<ItemEffect> effects = [.. body
                .Where(field => field.Field == "C_ITEM.ON_STATE")
                .Select(field => field.Value is int symbol ? script.NameOf(symbol) : field.Value as string)
                .OfType<string>()
                .SelectMany(function => script.CallsIn(function))
                .Where(call => call.Block == 0)
                .Select(call => EffectOf(call, script))
                .OfType<ItemEffect>()];

            bool isParcel = scheme.Equals(SealedScheme, StringComparison.OrdinalIgnoreCase) && effects.Exists(effect => effect is GiveEffect);
            if (Eaten.Contains(scheme) || isParcel)
            {
                book.Items[instance.ToUpperInvariant()] = new ItemDefinition
                {
                    Animation = AnimationPrefix + scheme.ToUpperInvariant(),
                    Effects = effects,
                };
            }
        }

        return book;
    }

    private static ItemEffect? EffectOf(ScriptCall call, ScriptFile script) => (call.Function.ToUpperInvariant(), call.Arguments) switch
    {
        ("NPC_CHANGEATTRIBUTE", [_, 0, int amount]) when amount != 0 => new HealthEffect { Amount = amount },
        ("NPC_CHANGEATTRIBUTE", [_, 2, int amount]) when amount != 0 => new ManaEffect { Amount = amount },
        ("NPC_CHANGEATTRIBUTE" or "B_RAISEATTRIBUTE", [_, int index, int amount])
            when amount != 0 && index >= 0 && index < Raised.Length && Raised[index] is { } attribute =>
            new RaiseEffect { Attribute = attribute, Amount = amount },
        ("MDL_APPLYOVERLAYMDSTIMED", [_, string overlay, var time]) when overlay.Equals(SprintOverlay, StringComparison.OrdinalIgnoreCase)
            && Milliseconds(time) is { } millis => new BonusEffect { Bonus = SprintBonus, Seconds = millis / 1000 },
        ("CREATEINVITEMS", [_, int symbol, int amount]) => Give(symbol, amount, script),
        ("B_PLAYERFINDITEM", [int symbol, int amount]) => Give(symbol, amount, script),
        _ => null,
    };

    private static double? Milliseconds(object? time) => time switch
    {
        int whole and > 0 => whole,
        float real and > 0 => real,
        _ => null,
    };

    private static GiveEffect? Give(int symbol, int amount, ScriptFile script) =>
        amount > 0 && script.NameOf(symbol) is { Length: > 0 } item
            ? new GiveEffect { Item = item.Equals(Gold, StringComparison.OrdinalIgnoreCase) ? Gold : item.ToUpperInvariant(), Amount = amount }
            : null;
}
