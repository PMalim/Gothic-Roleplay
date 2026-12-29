using GothicRoleplay.Life;
using GothicRoleplay.WorldData.Relief;

namespace GothicRoleplay.Areas;

/// <summary>How a visit goes now.</summary>
public sealed record VisitNews(string Id, int Alive, int Count, TimeSpan LeavesIn);

/// <summary>Brings beasts to areas at their hours and takes them away.</summary>
/// <param name="playersNear">How many players are on this land or near it.</param>
public sealed class BeastVisits(AgentDirector director, Func<HeightMap?> heights, Func<Area, int> playersNear)
{
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(2);
    /// <summary>A level further from the usual height of the area (cm) is a roof, a tree or a cave.</summary>
    private const float SlopeHeight = 600;
    /// <summary>They stand this far (cm) from each other.</summary>
    private const float Spread = 180;
    private const int Tries = 60;
    private const int SpiralSteps = 200;

    private readonly Dictionary<string, VisitPlan> plans = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Visit> present = new(StringComparer.OrdinalIgnoreCase);
    private TimeSpan updatesAt;

    private sealed record Visit(BeastVisit Definition, IReadOnlyList<NpcAgent> Beasts, TimeSpan LeavesAt);

    /// <summary>They have just come.</summary>
    public event Action<string, BeastVisit, Area>? Came;

    private AreaBook Book => director.Content.Areas;

    /// <summary>At least one is alive.</summary>
    public bool AreHere(string id) => present.GetValueOrDefault(id)?.Beasts.Any(beast => beast.IsAlive) is true;

    /// <summary>The visit this beast came with; null: it lives here.</summary>
    public string? VisitOf(NpcAgent beast) => present.FirstOrDefault(visit => visit.Value.Beasts.Contains(beast)).Key;

    public IReadOnlyList<VisitNews> Describe(TimeSpan now) =>
        [.. present.Select(visit => new VisitNews(visit.Key, visit.Value.Beasts.Count(beast => beast.IsAlive), visit.Value.Beasts.Count, visit.Value.LeavesAt - now))];

    public void Update(TimeSpan now, int minute)
    {
        if (now < updatesAt)
        {
            return;
        }

        updatesAt = now + Period;
        foreach (string id in present.Keys.ToArray())
        {
            Tidy(id, now);
        }

        foreach ((string id, BeastVisit visit, Area area) in Book.Visits.ToArray())
        {
            if (!plans.TryGetValue(id, out VisitPlan? plan))
            {
                plans[id] = plan = new VisitPlan(Random.Shared.NextDouble);
            }

            if (plan.IsTime(visit, minute) && !present.ContainsKey(id) && playersNear(area) >= visit.Players && Bring(id, now))
            {
                plan.Done();
            }
        }
    }

    /// <summary>They come now, whatever the hour.</summary>
    public bool Bring(string id, TimeSpan now)
    {
        (string known, BeastVisit? visit, Area? area) = Book.Visits.FirstOrDefault(visit => visit.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (visit is null || area is null || present.ContainsKey(id) || PlaceIn(area) is not { } middle)
        {
            return false;
        }

        var beasts = new List<NpcAgent>();
        var fit = new BeastPack { Scheme = visit.Scheme };
        using IEnumerator<Position> spots = SpotsAround(area, middle).GetEnumerator();
        foreach (string who in visit.Who.SelectMany(who => Enumerable.Repeat(who.Key, who.Value)))
        {
            if (director.Content.Khorinis.Find(who) is { } kind)
            {
                Position spot = spots.MoveNext() ? spots.Current : middle;
                NpcAgent beast = director.Summon(kind, spot, resident => fit.Fit(resident, director.Content.Blocks));
                beast.StaysDead = true;
                beasts.Add(beast);
            }
        }

        present[known] = new Visit(visit, beasts, now + TimeSpan.FromMinutes(visit.Minutes));
        Came?.Invoke(known, visit, area);
        return true;
    }

    private void Tidy(string id, TimeSpan now)
    {
        Visit visit = present[id];
        bool isOver = now >= visit.LeavesAt || Book.FindVisit(id) is null;
        bool isAnybodyLeft = false;
        foreach (NpcAgent beast in visit.Beasts.Where(director.Agents.Contains))
        {
            bool leaves = beast.State == AgentState.Dead ? now - beast.DiedAt >= BeastPacks.BodyStays : isOver && !beast.InCombat;
            if (leaves)
            {
                director.Despawn(beast);
            }
            else
            {
                isAnybodyLeft = true;
            }
        }

        if (!isAnybodyLeft)
        {
            present.Remove(id);
        }
    }

    /// <summary>A random point of the area one can stand on; null: there is none.</summary>
    private Position? PlaceIn(Area area)
    {
        float left = area.Shape.Min(point => point[0]);
        float right = area.Shape.Max(point => point[0]);
        float bottom = area.Shape.Min(point => point[1]);
        float top = area.Shape.Max(point => point[1]);
        for (int i = 0; i < Tries; i++)
        {
            float x = left + (right - left) * Random.Shared.NextSingle();
            float z = bottom + (top - bottom) * Random.Shared.NextSingle();
            if (AreaShape.Contains(area.Shape, x, z) && GroundAt(area, x, z) is { } y)
            {
                return new Position(x, y, z);
            }
        }

        return null;
    }

    /// <summary>A spiral from the middle; what lies outside of the area is left out.</summary>
    private IEnumerable<Position> SpotsAround(Area area, Position middle)
    {
        for (int i = 0; i < SpiralSteps; i++)
        {
            double angle = i * 2.4;
            float distance = Spread * MathF.Sqrt(i);
            float x = middle.X + (float)Math.Sin(angle) * distance;
            float z = middle.Z + (float)Math.Cos(angle) * distance;
            if (AreaShape.Contains(area.Shape, x, z) && GroundAt(area, x, z) is { } y)
            {
                yield return new Position(x, y, z);
            }
        }
    }

    private float? GroundAt(Area area, float x, float z)
    {
        if (heights() is not { } map)
        {
            return area.Ground + 60;
        }

        IReadOnlyList<short> levels = map.LevelsAt(x, z);
        if (levels.Count == 0)
        {
            return null;
        }

        short level = levels.MinBy(level => Math.Abs(level - area.Ground));
        return Math.Abs(level - area.Ground) <= SlopeHeight ? level + 60 : null;
    }
}
