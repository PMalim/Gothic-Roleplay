using GothicRoleplay.Players;

namespace GothicRoleplay.Persistence;

/// <summary>Rows of the tables.</summary>
public sealed partial class PlayerRepository
{
    private sealed class PlayerRow
    {
        public long Id { get; init; }
        public string Nickname { get; init; } = "";
        public string Guild { get; init; } = "";
        public string World { get; init; } = "";
        public float X { get; init; }
        public float Y { get; init; }
        public float Z { get; init; }
        public float Angle { get; init; }
        public int Health { get; init; }
        public float? Stamina { get; init; }
        public long PlaySeconds { get; init; }
        public string Description { get; init; } = "";
        public string? Home { get; init; }
        public string? Calling { get; init; }
        public long? AccountId { get; init; }
        public bool HasInventory { get; init; }
        public bool? IsFemale { get; init; }
        public short? Skin { get; init; }
        public string? Head { get; init; }
        public short? Face { get; init; }
        public short? Height { get; init; }
        public short? Build { get; init; }
    }

    private sealed class BondRow
    {
        public string Key { get; init; } = "";
        public string Name { get; init; } = "";
        public string Label { get; init; } = "";
        public string Community { get; init; } = "";
        public short Affinity { get; init; }
        public int Talks { get; init; }
        public int Hits { get; init; }
        public int Kills { get; init; }
        public DateTime? LastTalkAt { get; init; }

        public NpcBond ToBond() => new()
        {
            Key = Key,
            Name = Name,
            Label = Label,
            Community = Community,
            Affinity = Affinity,
            Talks = Talks,
            Hits = Hits,
            Kills = Kills,
            LastTalkAt = LastTalkAt is { } at ? new DateTimeOffset(DateTime.SpecifyKind(at, DateTimeKind.Utc)) : null,
        };
    }

    private sealed class PersonRow
    {
        public string Key { get; init; } = "";
        public string Name { get; init; } = "";
        public string Relation { get; init; } = "";
        public string Note { get; init; } = "";
    }

    private sealed class CommunityRow
    {
        public string Community { get; init; } = "";
        public short Reputation { get; init; }
    }

    private sealed class MissionRow
    {
        public string Mission { get; init; } = "";
        public bool IsDone { get; init; }
    }

    private sealed class MemoryRow
    {
        public string Fact { get; init; } = "";
        public int Value { get; init; }
        public DateTime ChangedAt { get; init; }

        public MemoryEntry ToEntry() => new(Fact, Value, new DateTimeOffset(DateTime.SpecifyKind(ChangedAt, DateTimeKind.Utc)));
    }

    private sealed class AttributeRow
    {
        public string Attribute { get; init; } = "";
        public int Raised { get; init; }
    }

    private sealed class GrudgeRow
    {
        public string Community { get; init; } = "";
        public double HoursLeft { get; init; }
    }
}
