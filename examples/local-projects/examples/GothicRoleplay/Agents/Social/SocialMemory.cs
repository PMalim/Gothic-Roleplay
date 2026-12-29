namespace GothicRoleplay.Agents;

/// <summary>
/// What groups remember about players. Hitting one member concerns the whole group and has two stages:
/// <list type="bullet">
/// <item><b>fight</b> (<see cref="Attitude.Attack"/>): everybody beats the culprit until it has been calm for a while;</item>
/// <item><b>grudge</b> (<see cref="Attitude.Hostile"/>): for a long time they refuse to talk and tell the culprit to leave.</item>
/// </list>
/// A group is a community (settings.json → communities) or a faction outside all of them. A player is known by name.
/// Plain logic, without the server.
/// </summary>
public sealed class SocialMemory
{
    private sealed class Record
    {
        public TimeSpan FightUntil = TimeSpan.MinValue;
        public TimeSpan GrudgeUntil = TimeSpan.MinValue;
    }

    private readonly Dictionary<(string Group, string Player), Record> records = [];

    /// <summary>The player hit or killed a member. True: this starts a new fight.</summary>
    public bool Offend(string group, string player, TimeSpan now, TimeSpan fight, TimeSpan grudge)
    {
        Record record = RecordOf(group, player);
        bool isNew = record.FightUntil <= now;
        record.FightUntil = Later(record.FightUntil, now + fight);
        record.GrudgeUntil = Later(record.GrudgeUntil, now + grudge);
        return isNew;
    }

    /// <summary>The fight goes on (the player still stands there armed). Starts nothing.</summary>
    public void KeepFighting(string group, string player, TimeSpan now, TimeSpan fight)
    {
        if (IsFighting(group, player, now))
        {
            records[Key(group, player)].FightUntil = now + fight;
        }
    }

    /// <summary>The player died: all fights end, grudges stay.</summary>
    public void StopFighting(string player, TimeSpan now)
    {
        foreach (((string _, string who), Record record) in records)
        {
            if (who == player.ToLowerInvariant() && record.FightUntil > now)
            {
                record.FightUntil = now;
            }
        }
    }

    public bool IsFighting(string group, string player, TimeSpan now) =>
        records.TryGetValue(Key(group, player), out Record? record) && record.FightUntil > now;

    /// <param name="usual">What the group thinks of the player without fights and grudges.</param>
    public Attitude Of(string group, string player, TimeSpan now, Attitude usual)
    {
        if (!records.TryGetValue(Key(group, player), out Record? record))
        {
            return usual;
        }

        if (record.FightUntil > now)
        {
            return Attitude.Attack;
        }

        return record.GrudgeUntil > now && usual < Attitude.Hostile ? Attitude.Hostile : usual;
    }

    public void Forgive(string player)
    {
        foreach ((string Group, string Player) key in records.Keys.Where(key => key.Player == player.ToLowerInvariant()).ToArray())
        {
            records.Remove(key);
        }
    }

    /// <summary>Grudges still held against the player: group → time left.</summary>
    public IEnumerable<(string Group, TimeSpan Left)> GrudgesOf(string player, TimeSpan now)
    {
        foreach (((string group, string who), Record record) in records)
        {
            if (who == player.ToLowerInvariant() && record.GrudgeUntil > now)
            {
                yield return (group, record.GrudgeUntil - now);
            }
        }
    }

    /// <summary>A grudge from the player's previous visit. Never shortens one that is already held.</summary>
    public void RestoreGrudge(string group, string player, TimeSpan until)
    {
        Record record = RecordOf(group, player);
        record.GrudgeUntil = Later(record.GrudgeUntil, until);
    }

    public void Clear() => records.Clear();

    private Record RecordOf(string group, string player)
    {
        if (!records.TryGetValue(Key(group, player), out Record? record))
        {
            records[Key(group, player)] = record = new Record();
        }

        return record;
    }

    private static (string, string) Key(string group, string player) => (group.ToLowerInvariant(), player.ToLowerInvariant());

    private static TimeSpan Later(TimeSpan a, TimeSpan b) => a > b ? a : b;
}
