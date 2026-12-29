using System.Globalization;

namespace GothicRoleplay.BehaviorTree;

/// <summary>
/// The values of an agent (like the Blackboard of Unity Behavior): a text key → a value of any type. Senses and the schedule
/// write here what the agent knows ("enemy", "activity", "need.hunger") and nodes read it. Every agent has its own; the
/// shared one of the world (time of day, alarm) is <see cref="BtContext.Global"/>, reached in definitions with the prefix
/// "global.".
/// </summary>
public sealed class Blackboard
{
    private readonly Dictionary<string, object?> values = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Grows with every change (debugger and tests).</summary>
    public long Version { get; private set; }

    public IReadOnlyDictionary<string, object?> Values => values;

    public bool Has(string key) => values.TryGetValue(key, out object? value) && value is not null;

    public object? Get(string key) => values.GetValueOrDefault(key);

    public T? Get<T>(string key) => values.TryGetValue(key, out object? value) && value is T typed ? typed : default;

    public bool TryGet<T>(string key, out T value)
    {
        if (values.TryGetValue(key, out object? raw) && raw is T typed) { value = typed; return true; }
        value = default!;
        return false;
    }

    public double Number(string key, double fallback = 0) => ToNumber(Get(key)) ?? fallback;

    public void Set(string key, object? value)
    {
        if (value is null) { Remove(key); return; }
        if (values.TryGetValue(key, out object? old) && Equals(old, value)) return;
        values[key] = value;
        Version++;
    }

    public void Remove(string key)
    {
        if (values.Remove(key)) Version++;
    }

    public void Clear()
    {
        if (values.Count == 0) return;
        values.Clear();
        Version++;
    }

    public static double? ToNumber(object? value) => value switch
    {
        null => null,
        double d => d,
        float f => f,
        int i => i,
        long l => l,
        bool b => b ? 1 : 0,
        TimeSpan t => t.TotalSeconds,
        string s when double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) => parsed,
        _ => null,
    };

    public static string Format(object? value) => value switch
    {
        null => "-",
        double d => d.ToString("0.##", CultureInfo.InvariantCulture),
        float f => f.ToString("0.##", CultureInfo.InvariantCulture),
        Position p => FormattableString.Invariant($"({p.X:0},{p.Y:0},{p.Z:0})"),
        TimeSpan t => t.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture) + "s",
        Character c => c.IsValid ? (c is Npc npc ? $"npc {npc.Id.Value}" : c is Player player ? Tr($"player {player.Id.Value}") : c.ToString()) : Tr("(does not exist)"),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "",
    };
}
