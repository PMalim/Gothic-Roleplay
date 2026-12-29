using GothicRoleplay.Characters.Day;

namespace GothicRoleplay.Agents;

/// <summary>Pora dnia, plan dnia i potrzeby.</summary>
public sealed partial class AgentDirector
{
    /// <summary>Minute of the day on this character's clock: not everybody gets up at the same minute.</summary>
    private int MinuteFor(NpcAgent agent)
    {
        GameTime time = server.Time;
        return ((time.Hour * 60 + time.Minute - agent.Spec.ScheduleShift) % 1440 + 1440) % 1440;
    }

    private void FollowDay(NpcAgent agent)
    {
        WorldData.ResidentTask task = agent.Spec.Resident.TaskAt(MinuteFor(agent));
        if (task != agent.Task)
        {
            agent.Tree?.Abort();
            agent.Task = task;
            PostTask(agent);
        }

        agent.Activity = task.Activity;
    }

    private static void PostTask(NpcAgent agent)
    {
        if (agent.Task is { } task)
        {
            agent.Board.Set("post", task.Position);
            agent.Board.Set("post.ahead", task.Ahead);
            agent.Board.Set(DayTree.TaskKey, (double)agent.Spec.Resident.Day.IndexOf(task));
            agent.Board.Set("asleep", task.IsSleep);
            agent.Board.Set("trains", task.IsTraining);
        }
    }

    public double HoursIn(TimeSpan time) => time / dayLength * 24;

    public TimeSpan GameHours(double hours) => dayLength * (hours / 24);

    private void UpdateWorld()
    {
        GameTime time = server.Time;
        int minute = time.Hour * 60 + time.Minute;
        Global.Set("minute", (double)minute);
        Global.Set("hour", Math.Round(time.Hour + time.Minute / 60.0, 2));
        Global.Set("time", time.ToString());
        Settings settings = Content.Settings;
        Global.Set("night", Schedule.InRange(minute, Schedule.ParseMinutes(settings.NightFrom) % 1440, Schedule.ParseMinutes(settings.NightTo) % 1440));
        if (Global.Get("alarm.at") is TimeSpan raised && now - raised > AlarmMemory)
        {
            Global.Remove("alarm");
            Global.Remove("alarm.at");
            Global.Remove("alarm.by");
        }
        if (now >= nextDayLength)
        {
            nextDayLength = now + TimeSpan.FromMinutes(1);
            try { dayLength = server.DayLength; } catch (GothicApiException) { }
        }
    }

    private void UpdateNeeds(NpcAgent agent)
    {
        double hours = (now - agent.LastNeedsUpdate).TotalMilliseconds / Math.Max(1, dayLength.TotalMilliseconds / 24);
        agent.LastNeedsUpdate = now;
        if (hours <= 0) return;
        foreach ((string need, double rate) in agent.Spec.Resident.Needs)
            agent.Board.Set("need." + need, Math.Round(Math.Clamp(agent.Need(need) + rate * hours, 0, 1), 3));
    }
}
