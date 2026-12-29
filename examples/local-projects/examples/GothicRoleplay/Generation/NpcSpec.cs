using System.Globalization;
using GothicRoleplay.Characters;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Generation;

/// <summary>A character ready to be placed in the world: its sheet, tools for its activities and its place.</summary>
public sealed record NpcSpec
{
    private const double TwoHandedReach = 240;
    private const double Reach = 200;

    public required Resident Resident { get; init; }
    public required IReadOnlyDictionary<ItemInstance, int> Items { get; init; }
    /// <summary>How many minutes the character differs from the clock: not everybody gets up at the same minute.</summary>
    public required int ScheduleShift { get; init; }
    public required Position Home { get; init; }

    /// <summary>Summoned on trial, so it stands where it was placed and not where its sheet says.</summary>
    public bool IsSummoned { get; init; }

    public string Name => Resident.Name;
    public string Label => Resident.Label;
    public string Faction => Resident.Faction;
    public NpcInstance Instance => new(Resident.Instance);
    public WeaponMode Fight => Resident.Fight;
    public ItemInstance? Melee => Resident.Melee is { } melee ? new ItemInstance(melee) : null;
    public ItemInstance? Armor => Resident.Armor is { } armor ? new ItemInstance(armor) : null;
    public double AttackRange => Resident.AttackRange ?? (Fight == WeaponMode.TwoHandedSword ? TwoHandedReach : Reach);

    /// <summary>The sheet of a character for /npc.</summary>
    public string Card(BlockBook blocks) => $"""
        {Name}: {Label} [{Faction}], {Instance.Value}, HP {Resident.Health}
        {Tr($"day moved by {ScheduleShift:+0;-0;0} min; gear: ")}{string.Join(", ", new[] { Resident.Melee, Resident.Armor }.OfType<string>())}
        {Tr("behaviours: ")}{string.Join("; ", Resident.Behaviors.Select(behavior => CharacterTree.NameOf(behavior, blocks)))}
        """.ReplaceLineEndings("\n");
}
