using GothicRoleplay.WorldData;
using GothicRoleplay.WorldData.Relief;

namespace GothicRoleplay.Life;

/// <summary>How a pack is doing now.</summary>
/// <param name="ReturnsIn">Until the next one comes back; null: nobody is missing.</param>
public sealed record PackNews(string Id, BeastPack Pack, int Alive, TimeSpan? ReturnsIn);

/// <summary>Keeps the animals of all packs from life.json in the world and brings them back.</summary>
public sealed class BeastPacks(AgentDirector director, Func<HeightMap?> heights)
{
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(5);
    /// <summary>A killed animal or raider lies this long.</summary>
    public static readonly TimeSpan BodyStays = TimeSpan.FromSeconds(90);
    /// <summary>A level further from the middle of the pack (cm) is another storey and not the same slope.</summary>
    private const float SlopeHeight = 500;

    private readonly Dictionary<string, Pack> packs = new(StringComparer.OrdinalIgnoreCase);
    private TimeSpan updatesAt;

    private sealed class Pack(BeastPack definition)
    {
        public BeastPack Definition { get; set; } = definition;
        public NpcAgent?[] Beasts { get; } = new NpcAgent?[definition.Count];
        /// <summary>Null: may stand in the world at once.</summary>
        public TimeSpan?[] DiedAt { get; } = new TimeSpan?[definition.Count];
        public TimeSpan ReturnsAfter => TimeSpan.FromMinutes(Definition.RespawnMinutes);

        /// <summary>Of those who are still dead.</summary>
        public TimeSpan? FirstDeath() => Beasts
            .Select((beast, index) => beast is { State: AgentState.Dead } ? beast.DiedAt : DiedAt[index])
            .Min();
    }

    private Dictionary<string, BeastPack> Definitions => director.Content.Life.Packs;

    public void Update(TimeSpan now)
    {
        if (now < updatesAt)
        {
            return;
        }

        updatesAt = now + Period;
        foreach (string id in packs.Keys.Where(id => !Definitions.ContainsKey(id)).ToArray())
        {
            Dismiss(packs[id]);
            packs.Remove(id);
        }

        foreach ((string id, BeastPack definition) in Definitions)
        {
            Pack pack = PackOf(id, definition);
            for (int i = 0; i < pack.Beasts.Length; i++)
            {
                UpdateBeast(pack, i, now);
            }
        }
    }

    /// <summary>Puts a pack into the loaded content; null removes it. Saving is up to the caller.</summary>
    public void Set(string id, BeastPack? definition)
    {
        if (definition is null)
        {
            Definitions.Remove(id);
        }
        else
        {
            Definitions[id] = definition;
        }

        updatesAt = TimeSpan.Zero;
    }

    /// <summary>The dead ones come back at once.</summary>
    public bool Raise(string id)
    {
        if (!packs.TryGetValue(id, out Pack? pack))
        {
            return false;
        }

        for (int i = 0; i < pack.Beasts.Length; i++)
        {
            if (pack.Beasts[i] is { State: AgentState.Dead } dead && director.Agents.Contains(dead))
            {
                director.Despawn(dead);
            }

            pack.DiedAt[i] = null;
        }

        updatesAt = TimeSpan.Zero;
        return true;
    }

    /// <summary>The id of the pack it belongs to; null: none.</summary>
    public string? PackOf(NpcAgent beast) => packs.FirstOrDefault(pack => pack.Value.Beasts.Contains(beast)).Key;

    public int AliveIn(string id) => packs.GetValueOrDefault(id)?.Beasts.Count(beast => beast is { IsAlive: true }) ?? 0;

    public IReadOnlyList<PackNews> Describe(TimeSpan now) =>
    [
        .. Definitions.Select(entry =>
        {
            Pack? pack = packs.GetValueOrDefault(entry.Key);
            TimeSpan? next = pack?.FirstDeath() is { } died ? died + pack.ReturnsAfter - now : null;
            int alive = pack?.Beasts.Count(beast => beast is { IsAlive: true }) ?? 0;
            return new PackNews(entry.Key, entry.Value, alive, next < TimeSpan.Zero ? TimeSpan.Zero : next);
        }),
    ];

    private Pack PackOf(string id, BeastPack definition)
    {
        if (packs.TryGetValue(id, out Pack? pack))
        {
            if (pack.Definition with { RespawnMinutes = definition.RespawnMinutes } == definition)
            {
                // Another time of return changes nothing in those who stand there.
                pack.Definition = definition;
                return pack;
            }

            Dismiss(pack);
        }

        return packs[id] = new Pack(definition);
    }

    private void UpdateBeast(Pack pack, int index, TimeSpan now)
    {
        NpcAgent? beast = pack.Beasts[index];
        // A rebuilt village removes everybody.
        bool isPresent = beast is not null && director.Agents.Contains(beast);
        if (isPresent && beast!.State != AgentState.Dead)
        {
            return;
        }

        if (isPresent)
        {
            pack.DiedAt[index] = beast!.DiedAt;
            if (now - beast.DiedAt >= (pack.ReturnsAfter < BodyStays ? pack.ReturnsAfter : BodyStays))
            {
                director.Despawn(beast);
            }

            return;
        }

        pack.Beasts[index] = null;
        if (pack.DiedAt[index] + pack.ReturnsAfter > now || director.Content.Khorinis.Find(pack.Definition.Who) is not { } kind)
        {
            return;
        }

        BeastPack definition = pack.Definition;
        NpcAgent born = director.Summon(kind, PlaceOf(definition, index), resident => definition.Fit(resident, director.Content.Blocks));
        born.StaysDead = true;
        if (definition.Angle is { } angle)
        {
            born.Npc?.SetAngle(new Angle(angle), false);
        }

        pack.Beasts[index] = born;
        pack.DiedAt[index] = null;
    }

    /// <summary>Those around the middle stand on the slope and not in it.</summary>
    private Position PlaceOf(BeastPack pack, int index)
    {
        Position flat = pack.PlaceOf(index);
        if (pack.Count == 1 || heights()?.LevelsAt(flat.X, flat.Z) is not { Count: > 0 } levels)
        {
            return flat;
        }

        short ground = levels.MinBy(level => Math.Abs(level - pack.Y));
        return Math.Abs(ground - pack.Y) <= SlopeHeight ? new Position(flat.X, ground + 60, flat.Z) : flat;
    }

    private void Dismiss(Pack pack)
    {
        foreach (NpcAgent? beast in pack.Beasts)
        {
            if (beast is not null && director.Agents.Contains(beast))
            {
                director.Despawn(beast);
            }
        }
    }
}
