namespace GothicRoleplay.WorldData;

/// <summary>Gear, walk, build and goods.</summary>
public sealed partial class KhorinisMapper
{
    private const int TwoHandedFlags = 1 << 16 | 1 << 17;

    private (string? Melee, string? Armor) ReadGear(string instance)
    {
        string? melee = null;
        string? armor = null;
        foreach (ScriptCall call in script.CallsIn(instance))
        {
            if (call.Arguments is not [.., int symbol] || script.NameOf(symbol) is not { } item)
            {
                continue;
            }

            if (call.Function == "EQUIPITEM" && item.StartsWith("ITMW_", StringComparison.OrdinalIgnoreCase))
            {
                melee = item;
            }

            if (call.Function == "B_SETNPCVISUAL" && item.StartsWith("ITAR_", StringComparison.OrdinalIgnoreCase))
            {
                armor = item;
            }
        }

        return (melee, armor);
    }

    /// <summary>Style of walking, e.g. HUMANS_MILITIA.MDS; an empty text: ordinary.</summary>
    private string ReadOverlay(string instance) =>
        script.CallsIn(instance).LastOrDefault(call => call.Function == "MDL_APPLYOVERLAYMDS")?.Arguments is [.., string overlay]
            ? overlay.ToUpperInvariant()
            : "";

    /// <summary>The build. The compiler of Gothic writes a float constant as an int with the same bits.</summary>
    private float ReadFatness(string instance) =>
        script.CallsIn(instance).LastOrDefault(call => call.Function == "MDL_SETMODELFATNESS")?.Arguments is [.., int bits]
            ? BitConverter.Int32BitsToSingle(bits)
            : 0;

    private WeaponMode FightWith(string? melee)
    {
        if (melee is null)
        {
            return WeaponMode.Fists;
        }

        object? flags = script.AssignmentsIn(melee).LastOrDefault(assignment => assignment.Field == "C_ITEM.FLAGS")?.Value;
        return flags is int value && (value & TwoHandedFlags) != 0 ? WeaponMode.TwoHandedSword : WeaponMode.OneHandedSword;
    }
}
