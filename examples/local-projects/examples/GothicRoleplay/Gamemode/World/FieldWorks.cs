using GothicRoleplay.Items;
using GothicRoleplay.Missions;

namespace GothicRoleplay;

/// <summary>
/// Work of players on fields: whoever uses the tool of a field on it improves its soil for stamina, and things grow back
/// faster there.
/// </summary>
public sealed partial class Gamemode
{
    /// <summary>Nobody has the stamina for longer.</summary>
    private const double LongestWork = 600;

    private readonly Dictionary<string, FieldSoil> soils = new(StringComparer.OrdinalIgnoreCase);

    private FieldSoil SoilOf(string field)
    {
        if (!soils.TryGetValue(field, out FieldSoil? soil))
        {
            soils[field] = soil = new FieldSoil();
        }

        return soil;
    }

    /// <summary>Lets the soil age and tells how many times faster the field grows.</summary>
    private double AgeSoil(string field, ItemField definition, TimeSpan passed, bool isTended)
    {
        if (definition.Work is not { } work)
        {
            return 1;
        }

        FieldSoil soil = SoilOf(field);
        soil.Age(work, passed, isTended);
        return soil.GrowthIn(work);
    }

    /// <summary>The field whose soil this player would improve with this tool; null: none, the tool is used for show.</summary>
    private FieldJob? JobFor(Player player, string tool)
    {
        if (!IsSameWorld(player.World.Value, director.Content.Settings.World))
        {
            return null;
        }

        Position place = player.Position;
        string? field = Book.Fields
            .Where(entry => entry.Value.Work?.Tool.Equals(tool, StringComparison.OrdinalIgnoreCase) is true && entry.Value.IsWorkedFrom(place))
            .OrderBy(entry => entry.Value.DistanceTo(place))
            .Select(entry => entry.Key)
            .FirstOrDefault();
        return field is null ? null : new FieldJob(field);
    }

    private double RoundCost(Player player, FieldWork work) => work.Stamina * PerksOf(player).WorkCost;

    private void UpdateJob(Player player, ItemUse use, TimeSpan now)
    {
        if (use.Job is not { } job || use.IsAbandoned || now < use.WorkFrom)
        {
            return;
        }

        if (!Book.Fields.TryGetValue(job.Field, out ItemField? field) || field.Work is not { } work)
        {
            EndJob(player, use);
            use.Abandon(now);
            return;
        }

        bool isStarting = job.RoundEndsAt is null;
        if (!job.Advance(now, TimeSpan.FromSeconds(work.Seconds)))
        {
            if (isStarting)
            {
                ShowSoil(player, job, now);
            }

            return;
        }

        FieldSoil soil = SoilOf(job.Field);
        if (TrySpendStamina(player, RoundCost(player, work)))
        {
            soil.Improve(work);
            using var _ = causes.Begin("field", job.Field);
            PayRound(player, work.Pay);
        }

        string? reason = soil.IsBest ? Tr("The soil cannot be any better.")
            : HasStamina(player, RoundCost(player, work)) ? null
            : TooTired;
        ShowSoilToWorkers(job.Field, now);
        if (reason is not null)
        {
            Notify(player, reason);
            EndJob(player, use);
            use.Abandon(now);
        }
    }

    /// <summary>Several players can work on one field, and each of them sees what the others have done.</summary>
    private void ShowSoilToWorkers(string field, TimeSpan now)
    {
        foreach (Player player in server.Players)
        {
            if (sheets.GetValueOrDefault(player.Id)?.Use is { IsAbandoned: false, Job: { RoundEndsAt: not null } job }
                && job.Field.Equals(field, StringComparison.OrdinalIgnoreCase))
            {
                ShowSoil(player, job, now);
            }
        }
    }

    private void ShowSoil(Player player, FieldJob job, TimeSpan now)
    {
        if (Book.Fields.GetValueOrDefault(job.Field)?.Work is not { } work)
        {
            return;
        }

        FieldSoil soil = SoilOf(job.Field);
        server.Network.Send(player, new FieldSoilMessage(
            work.Title,
            (byte)Math.Round(soil.Value),
            (short)Math.Round(soil.GrowthIn(work) * 100),
            (int)Math.Max(1, (job.RoundEndsAt.GetValueOrDefault(now) - now).TotalMilliseconds),
            (int)(work.Seconds * 1000)));
    }

    /// <summary>The client keeps the last state on the screen for a moment.</summary>
    private void EndJob(Player player, ItemUse use)
    {
        if (use.Job is not null)
        {
            server.Network.Send(player, new FieldSoilMessage("", 0, 0, 0, 0));
        }
    }

    private async Task LoadSoils()
    {
        foreach ((string field, double soil) in await store!.LoadSoils())
        {
            soils[field] = new FieldSoil(soil);
        }
    }

    private void SaveSoils()
    {
        // Before the first load the database knows better.
        if (store is not null && gravesLoaded && soils.Count > 0)
        {
            store.SaveSoils(soils.ToDictionary(entry => entry.Key.ToLowerInvariant(), entry => Math.Round(entry.Value.Value, 2)));
        }
    }
}
