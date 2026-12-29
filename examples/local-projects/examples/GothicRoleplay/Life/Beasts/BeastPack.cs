using System.Text.Json;
using System.Text.Json.Serialization;
using GothicRoleplay.Characters;
using GothicRoleplay.Rules;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Life;

/// <summary>Animals or monsters that live in a place and come back some time after they were killed.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BeastPack
{
    public const int MostBeasts = 12;

    /// <summary>A character from npcs/, e.g. npc:wolf.</summary>
    public string Who { get; init; } = "";
    /// <summary>A block of the kind Mob used instead of the behaviours of that character; empty: its own ones.</summary>
    public string Scheme { get; init; } = "";
    /// <summary>Empty: the name of that character.</summary>
    public string Name { get; init; } = "";
    /// <summary>The farm whose herd it is: players can lead, feed and slaughter it. Empty: wild animals.</summary>
    public string Community { get; init; } = "";
    public int Count { get; init; } = 1;
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    /// <summary>Where they look (degrees); null: each one somewhere else.</summary>
    public float? Angle { get; init; }
    /// <summary>They stand this far (cm) from the middle.</summary>
    public float Spread { get; init; } = 300;
    public double RespawnMinutes { get; init; } = 30;
    /// <summary>Zero: as that character.</summary>
    public int Health { get; init; }
    /// <summary>Zero: as that character.</summary>
    public int Strength { get; init; }

    public Position PlaceOf(int index)
    {
        double angle = Math.Tau * index / Math.Max(1, Count);
        float distance = Count > 1 ? Spread : 0;
        return new Position(X + (float)Math.Sin(angle) * distance, Y + 40, Z + (float)Math.Cos(angle) * distance);
    }

    /// <summary>The character with what this place changes in it.</summary>
    public Resident Fit(Resident kind, BlockBook blocks) => kind with
    {
        Name = Name.Length > 0 ? Name : kind.Name,
        Health = Health > 0 ? Health : kind.Health,
        Strength = Strength > 0 ? Strength : kind.Strength,
        Behaviors = Scheme.Length > 0 ? [SchemeFor(kind, blocks)] : kind.Behaviors,
    };

    /// <summary>
    /// Another scheme keeps what the character set for its own one and the new one also knows, e.g. the idle animations of
    /// its body.
    /// </summary>
    private CharacterBehavior SchemeFor(Resident kind, BlockBook blocks)
    {
        Dictionary<string, JsonElement> known = blocks.Find(Scheme)?.With ?? [];
        Dictionary<string, JsonElement> own = kind.Behaviors
            .Where(behavior => blocks.Find(behavior.Block ?? "")?.Kind == BehaviorKind.Mob)
            .SelectMany(behavior => behavior.With ?? [])
            .Where(parameter => known.ContainsKey(parameter.Key))
            .DistinctBy(parameter => parameter.Key)
            .ToDictionary();
        return new CharacterBehavior { Block = Scheme, With = own.Count > 0 ? own : null };
    }

    internal void Check(RuleCatalog catalog, BlockBook blocks)
    {
        LifeCheck.Demand(Who.Length > 0, Tr("needs 'who'"));
        catalog.DemandNpc(Who);
        RuleCatalog.Demand(Community.Length > 0 ? [Community] : [], catalog.Communities, Tr("community"));
        Check(blocks);
    }

    /// <summary>Everything except whether the character exists.</summary>
    internal void Check(BlockBook blocks)
    {
        LifeCheck.Demand(Count is >= 1 and <= MostBeasts, Tr($"'count' must be from 1 to {MostBeasts}"));
        LifeCheck.Demand(RespawnMinutes > 0, Tr("'respawnMinutes' must be greater than zero"));
        LifeCheck.Demand(Spread >= 0 && Health >= 0 && Strength >= 0, Tr("'spread', 'health' and 'strength' cannot be negative"));
        LifeCheck.Demand(Scheme.Length == 0 || blocks.Find(Scheme)?.Kind == BehaviorKind.Mob, Tr($"there is no fight scheme '{Scheme}' (blocks.json, kind Mob)"));
    }
}
