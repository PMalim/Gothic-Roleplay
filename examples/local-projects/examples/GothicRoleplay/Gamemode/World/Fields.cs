using GothicOnline.Api;
using GothicRoleplay.Missions;

namespace GothicRoleplay;

/// <summary>Fields where items grow by themselves. They are shared by all players and do not depend on missions.</summary>
public sealed partial class Gamemode
{
    private static readonly TimeSpan FieldPeriod = TimeSpan.FromSeconds(1);

    private readonly Dictionary<string, FieldState> fields = new(StringComparer.OrdinalIgnoreCase);
    private TimeSpan fieldsAt;

    private sealed class FieldState(ItemField definition)
    {
        public FieldGrowth Growth { get; } = new(definition);
        public GroundItem?[] Items { get; } = new GroundItem?[definition.Points.Count];
        public ItemField Definition => Growth.Field;
    }

    private void StartFields()
    {
        fieldsAt = server.Clock.Elapsed;
        server.Events.Tick.Subscribe(e =>
        {
            if (e.Elapsed - fieldsAt >= FieldPeriod)
            {
                UpdateFields(e.Elapsed - fieldsAt);
                fieldsAt = e.Elapsed;
            }
        });
    }

    private void UpdateFields(TimeSpan passed)
    {
        foreach (string id in fields.Keys.Where(id => !Book.Fields.ContainsKey(id)).ToArray())
        {
            Clear(fields[id]);
            fields.Remove(id);
        }

        foreach ((string id, ItemField definition) in Book.Fields)
        {
            FieldState? field = fields.GetValueOrDefault(id);
            if (field?.Definition != definition)
            {
                fields[id] = field = Replace(field, definition);
            }

            bool isTended = definition.NeedsWorkers && WorkersAt(definition).Any();
            double growth = AgeSoil(id, definition, passed, isTended);
            if (!definition.NeedsWorkers || isTended)
            {
                field.Growth.Grow(passed * growth * RainGrowth);
            }

            ShowGrown(field);
        }
    }

    /// <summary>Who tends the field now: alive, in place, with work there in its routine and not disturbed.</summary>
    private IEnumerable<NpcAgent> WorkersAt(ItemField field) => director.Agents.Where(agent =>
        agent.IsAlive
        && !agent.InCombat
        && agent.Task is { IsSleep: false } task
        && field.IsWorker(agent.Key, agent.Spec.Resident.Profession, agent.Faction)
        && field.Covers(task.Position)
        && field.Covers(agent.Position));

    private static FieldState Replace(FieldState? old, ItemField definition)
    {
        var field = new FieldState(definition);
        if (old is not null)
        {
            int[] before = field.Growth.Continue(old.Growth);
            for (int i = 0; i < before.Length; i++)
            {
                if (before[i] >= 0)
                {
                    field.Items[i] = old.Items[before[i]];
                    old.Items[before[i]] = null;
                }
            }

            Clear(old);
        }

        return field;
    }

    private void ShowGrown(FieldState field)
    {
        for (int i = 0; i < field.Items.Length; i++)
        {
            if (field.Items[i] is not null || !field.Growth.IsGrown(i))
            {
                continue;
            }

            float[] point = field.Definition.Points[i];
            try
            {
                field.Items[i] = server.GroundItems.Create(
                    new ItemInstance(field.Definition.Item),
                    new Position(point[0], point[1], point[2]),
                    new WorldName(director.Content.Settings.World),
                    rotation: new EulerAngles(0, Random.Shared.Next(360), 0));
            }
            catch (GothicApiException error)
            {
                field.Growth.Take(i);
                server.Log($"Field: {field.Definition.Item} was not created: {error.Message}");
            }
        }
    }

    private bool IsFromField(GroundItemId item) => fields.Values.Any(field => IndexOf(field, item) >= 0);

    /// <returns>The field it grew on; null: none.</returns>
    private ItemField? Harvest(GroundItemId taken)
    {
        foreach ((string id, FieldState field) in fields)
        {
            int index = IndexOf(field, taken);
            if (index >= 0)
            {
                field.Items[index] = null;
                field.Growth.Take(index);
                if (field.Definition.Work is { } work)
                {
                    SoilOf(id).Gathered(work);
                }

                return field.Definition;
            }
        }

        return null;
    }

    private static int IndexOf(FieldState field, GroundItemId item) => Array.FindIndex(field.Items, grown => grown?.Id == item);

    private static void Clear(FieldState field)
    {
        for (int i = 0; i < field.Items.Length; i++)
        {
            if (field.Items[i] is { Exists: true } item)
            {
                item.Destroy();
            }

            field.Items[i] = null;
        }
    }

    private void StopFields()
    {
        foreach (FieldState field in fields.Values)
        {
            Clear(field);
        }

        fields.Clear();
    }
}
