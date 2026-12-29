using GothicRoleplay.WorldData;

namespace GothicRoleplay.Items.Gear;

/// <summary>Lines "text|value" on the card of an equipped item.</summary>
public static class GearText
{
    /// <summary>Beginnings of the game's descriptions that our numbers replace.</summary>
    private static readonly string[] Replaced = [GameWords.Damage, GameWords.ShortDamage, GameWords.Protection, GameWords.Requirement, GameWords.ManaCost, GameWords.Circle];

    public static IReadOnlyList<string> Lines(GearStats stats, IReadOnlyList<string> facts)
    {
        var lines = new List<string>();
        foreach (string fact in facts.Where(fact => !Replaced.Any(start => IsReplaced(fact, start))))
        {
            int at = fact.LastIndexOf(": ", StringComparison.Ordinal);
            lines.Add(at < 0 ? fact : $"{fact[..at]}|{fact[(at + 2)..]}");
        }

        Add(Tr("Damage"), stats.Damage ?? 0);
        Add(Tr("Protection from weapons"), stats.Against(DamageKind.Edge));
        if (stats.Against(DamageKind.Blunt) != stats.Against(DamageKind.Edge))
        {
            Add(Tr("Protection from blunt weapons"), stats.Against(DamageKind.Blunt));
        }

        Add(Tr("Protection from arrows"), stats.Against(DamageKind.Point));
        Add(Tr("Protection from fire"), stats.Against(DamageKind.Fire));
        Add(Tr("Protection from magic"), stats.Against(DamageKind.Magic));
        Add(Tr("Mana cost"), stats.Mana ?? 0);
        foreach ((PlayerAttribute attribute, int value) in stats.Requires)
        {
            Add(Tr($"Requires: {PlayerAttributes.NameOf(attribute)}"), value);
        }

        return lines;

        void Add(string text, int value)
        {
            if (value != 0)
            {
                lines.Add($"{text}|{value}");
            }
        }
    }

    // Damage per second is another number than the one we change.
    private static bool IsReplaced(string fact, string start) =>
        fact.StartsWith(start, StringComparison.Ordinal) && !fact.StartsWith(GameWords.DamagePerSecond, StringComparison.Ordinal);
}
