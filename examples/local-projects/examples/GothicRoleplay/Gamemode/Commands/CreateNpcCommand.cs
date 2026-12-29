using GothicRoleplay.Characters.Day;
using GothicOnline.Commands;
using GothicRoleplay.Npcs;
using GothicRoleplay.Npcs.Authoring;
using GothicRoleplay.Storage;

namespace GothicRoleplay;

/// <summary>The command /create: makes the file of a new character where the author stands.</summary>
public sealed partial class Gamemode
{
    private static string CreateUsage =>
        Tr("/create <id> <name>: a new character where you stand, with your look and gear. /create here <id>: moves it to you (the entry of its day for this hour).");

    [Command("create", Permission = Accounts.AdminList.Permission, Description = "a new own character: /create <id> <name>, /create here <id>")]
    private string CreateNpc(Player caller, string id = "", [Rest] string name = "")
    {
        if (id.Length == 0 || name.Length == 0)
        {
            return CreateUsage;
        }

        return id.Equals("here", StringComparison.OrdinalIgnoreCase)
            ? MoveNpc(caller, name.Trim().ToLowerInvariant())
            : WriteNpc(caller, id.ToLowerInvariant(), name.Trim());
    }

    private string WriteNpc(Player caller, string id, string name)
    {
        if (!id.All(sign => char.IsAsciiLetterOrDigit(sign) || sign is '-' or '_'))
        {
            return Tr("The id can only have plain letters, digits, '-' and '_', e.g. john-wanderer.");
        }

        if (contentStore.Find(PathOf(id)) is not null)
        {
            return Tr($"The character {id} already exists. Move it with /create here {id}.");
        }

        var draft = new NpcDraft(
            name,
            FactionNear(caller.Position),
            caller.Visual,
            caller.Equipment.MeleeWeapon?.Value,
            caller.Equipment.Armor?.Value,
            caller.Position,
            caller.Angle.Degrees);
        server.Log($"{caller.Name} creates the character {id} ({name})");
        return Author(caller, Tr($"{name} will appear in a moment. Add conversations in the panel, on the Dialogues tab."), () => contentStore.Save(PathOf(id), "", _ => NpcTemplate.Write(id, draft)));
    }

    private string MoveNpc(Player caller, string id)
    {
        if (!director.Content.Npcs.Files.TryGetValue(id, out NpcDefinition? npc))
        {
            return Tr($"There is no own character {id}. There are: {string.Join(", ", director.Content.Npcs.Files.Keys)}");
        }

        int minute = server.Time.Hour * 60 + server.Time.Minute;
        int task = npc.Day.FindIndex(task => Schedule.InRange(minute, Schedule.ParseMinutes(task.From) % 1440, Schedule.ParseMinutes(task.To)));
        task = Math.Max(0, task);
        Position place = caller.Position;
        float angle = caller.Angle.Degrees;
        NpcTask moved = npc.Day[task];
        return Author(caller, Tr($"{npc.Name} has a new place for {moved.From}-{moved.To} ({DayThings.NameOf(NpcFactory.TaskOf(moved).Activity)})."), () => contentStore.Save(
            PathOf(id),
            null,
            text => NpcFileEdit.Move(text ?? "{}", task, place, angle) ?? throw new InvalidDataException(Tr($"The entry in the day of {id} has no fields x, y, z and angle."))));
    }

    /// <summary>The faction of the nearest resident, so the new character belongs to the group it stands in.</summary>
    private string FactionNear(Position position) =>
        director.Agents
            .Where(agent => director.CommunityOf(agent.Faction).Length > 0)
            .MinBy(agent => agent.Position.DistanceSquared(position))?.Faction
        ?? director.Content.Settings.Communities.Values.First().Factions[0];
}
