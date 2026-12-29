using GothicRoleplay.Players.Diary;

namespace GothicRoleplay.Missions;

/// <summary>
/// Missions of one player: taken and finished (keys from missions.json). Logic only, without the server and the database.
/// </summary>
public sealed class MissionLog
{
    private readonly List<string> active = [];
    private readonly HashSet<string> done = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A mission and what happened to it (a kind from <see cref="DiaryKinds"/>).</summary>
    public event Action<string, string>? Changed;

    /// <summary>In the order they were taken.</summary>
    public IReadOnlyList<string> Active => active;
    public IReadOnlySet<string> Done => done;

    public bool IsActive(string mission) => active.Contains(mission, StringComparer.OrdinalIgnoreCase);

    public bool IsDone(string mission) => done.Contains(mission);

    /// <param name="again">The mission repeats, so a finished one can be taken again. For other missions and for trade it is still finished.</param>
    public bool Accept(string mission, bool again = false)
    {
        if (IsActive(mission) || (IsDone(mission) && !again))
        {
            return false;
        }

        active.Add(mission);
        Changed?.Invoke(mission, DiaryKinds.MissionStarted);
        return true;
    }

    public bool Complete(string mission)
    {
        if (!Remove(mission))
        {
            return false;
        }

        done.Add(mission);
        Changed?.Invoke(mission, DiaryKinds.MissionFinished);
        return true;
    }

    public bool Abandon(string mission) => Drop(mission, Remove(mission));

    /// <summary>As if the player had never heard of this mission.</summary>
    public bool Forget(string mission) => Drop(mission, Remove(mission) | done.Remove(mission));

    private bool Remove(string mission) =>
        active.RemoveAll(taken => taken.Equals(mission, StringComparison.OrdinalIgnoreCase)) > 0;

    private bool Drop(string mission, bool isDropped)
    {
        if (isDropped)
        {
            Changed?.Invoke(mission, DiaryKinds.MissionDropped);
        }

        return isDropped;
    }

    /// <summary>Adds the state from the database to what the player managed to do before it was loaded.</summary>
    public void Restore(IReadOnlyDictionary<string, bool> saved)
    {
        foreach ((string mission, bool isDone) in saved)
        {
            if (isDone)
            {
                Abandon(mission);
                done.Add(mission);
            }
            else
            {
                Accept(mission);
            }
        }
    }

    /// <summary>Missions being done once more: the save only says they are in progress.</summary>
    public void RestoreDone(IEnumerable<string> missions) => done.UnionWith(missions);

    /// <summary>Key of a mission → whether it is finished. One done once more is saved as in progress.</summary>
    public IReadOnlyDictionary<string, bool> Save() =>
        active.Select(mission => (mission, false)).Concat(done.Where(mission => !IsActive(mission)).Select(mission => (mission, true)))
            .ToDictionary(item => item.mission, item => item.Item2, StringComparer.OrdinalIgnoreCase);

    public void Clear()
    {
        active.Clear();
        done.Clear();
    }
}
