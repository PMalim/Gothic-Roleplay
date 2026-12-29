namespace GothicRoleplay.Missions;

/// <summary>What has grown on a field and what still has to be waited for. Logic only, without the server.</summary>
public sealed class FieldGrowth(ItemField field)
{
    private readonly double[] secondsLeft = new double[field.Points.Count];

    public ItemField Field { get; } = field;
    public int Count => secondsLeft.Length;
    public int Grown => secondsLeft.Count(left => left <= 0);

    public bool IsGrown(int point) => secondsLeft[point] <= 0;

    public void Take(int point) => secondsLeft[point] = Field.RespawnSeconds;

    /// <summary>Time passes in which the field may grow.</summary>
    public void Grow(TimeSpan passed)
    {
        for (int i = 0; i < secondsLeft.Length; i++)
        {
            secondsLeft[i] = Math.Max(0, secondsLeft[i] - passed.TotalSeconds);
        }
    }

    /// <summary>After a change of content the same item in the same place goes on growing instead of growing at once.</summary>
    /// <returns>For every point its former number or -1.</returns>
    public int[] Continue(FieldGrowth old)
    {
        bool isSameItem = Field.Item.Equals(old.Field.Item, StringComparison.OrdinalIgnoreCase);
        var before = new int[secondsLeft.Length];
        for (int i = 0; i < before.Length; i++)
        {
            float[] point = Field.Points[i];
            before[i] = isSameItem ? old.Field.Points.FindIndex(place => place.AsSpan().SequenceEqual(point)) : -1;
            if (before[i] >= 0)
            {
                secondsLeft[i] = Math.Min(old.secondsLeft[before[i]], Field.RespawnSeconds);
            }
        }

        return before;
    }
}
