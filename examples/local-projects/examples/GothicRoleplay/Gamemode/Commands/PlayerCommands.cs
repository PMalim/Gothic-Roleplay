using GothicOnline.Commands;

namespace GothicRoleplay;

/// <summary>Commands for guilds and relations of a player.</summary>
public sealed partial class Gamemode
{
    [Command("ghost", Permission = Accounts.AdminList.Permission, Description = "NPCs do not see you (watching without influence)")]
    private string Ghost(Player caller)
    {
        bool on = director.Ghosts.Add(caller.Id) || !director.Ghosts.Remove(caller.Id);
        return on ? Tr("Ghost mode: NPCs do not notice you.") : Tr("Ghost mode is off.");
    }

    [Command("guild", Permission = Accounts.AdminList.Permission, Description = "the player's guild (NPCs look at it): /guild shows the list, /guild <id> sets yours")]
    private string Guild(Player caller, string? id = null)
    {
        Settings settings = director.Content.Settings;
        string known = string.Join(", ", settings.Guilds.Select(g => $"{g.Key} ({g.Value.Label})"));
        if (id is null) return Tr($"Your guild: {director.GuildOf(caller.Name)}. To choose from: {known}");
        id = id.ToLowerInvariant();
        if (!settings.Guilds.TryGetValue(id, out GuildDef? guild)) return Tr("Guilds: ") + known;
        director.Guilds[caller.Name] = id;
        if (TryCharacter(caller, out Players.PlayerCharacter? character))
        {
            using var _ = causes.Begin("command", "/guild");
            NoteGuild(character, id);
        }

        return Tr($"You now belong to: {guild.Label}. {Attitudes(caller)}");
    }

    [Command("attitude", Description = "how the factions of NPCs treat you now")]
    private string Attitudes(Player caller) =>
        Tr("Attitude towards you: ") + string.Join(", ", director.Agents.Select(a => a.Faction).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(faction => $"{faction} = {AttitudeText(director.AttitudeOf(faction, caller.Name))}"));

    [Command("forgive", Permission = Accounts.AdminList.Permission, Description = "NPCs forget what you did to them (test)")]
    private string Forgive(Player caller)
    {
        director.Social.Forgive(caller.Name);
        director.RelationsOf(caller.Name)?.Forgive();
        foreach (NpcAgent agent in director.Agents) agent.Attackers.Remove(caller);
        return Tr("Forgiven. ") + Attitudes(caller);
    }

    private static string AttitudeText(Attitude attitude) => attitude switch
    {
        Attitude.Friend => Tr("friendly"),
        Attitude.Cold => Tr("distrustful"),
        Attitude.Hostile => Tr("hostile (they do not talk)"),
        Attitude.Attack => Tr("they attack"),
        _ => Tr("neutral"),
    };
}
