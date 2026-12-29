using GothicOnline.Commands;

namespace GothicRoleplay;

/// <summary>Commands to create and change NPCs.</summary>
public sealed partial class Gamemode
{
    [Command("wolf", Permission = Accounts.AdminList.Permission, Description = "shows a move of the nearest stone wolf: /wolf jump|attack|back|dodge|double|combo")]
    private string PreviewWolf(Player caller, string? move = null)
    {
        // Lengths of clips in frames at 25 per second. It returns to its post only after the move ends.
        var (clip, frames) = move?.ToLowerInvariant() switch
        {
            "jump" => ("T_LAB_POUNCE", 24),
            "attack" => ("T_LAB_ATTACK", 20),
            "back" => ("T_LAB_BITE_BACK", 36),
            "dodge" => ("T_LAB_BACKSTEP", 17),
            "double" => ("T_LAB_DOUBLE", 28),
            "combo" => ("T_LAB_CHAIN", 86),
            _ => (null, 0)
        };
        if (clip is null) return Tr("/wolf jump | attack | back | dodge | double | combo");
        var here = caller.Position;
        var wolf = director.Agents
            .Where(a => a.IsAlive && a.Spec.Instance.Value == "LAB_STONEWOLF" && a.Position.DistanceTo(here).Centimeters < 1500)
            .MinBy(a => a.Position.DistanceSquared(here));
        if (wolf?.Npc is not { } npc) return Tr("Come closer to a stone wolf or use /tp PLACE_FARM_KITCHEN_01.");
        if (!wolf.Hosted) return Tr("The wolf is waiting for the client. Try again in a moment.");
        if (wolf.PreviewUntil > director.Now) return Tr("Wait until the previous move ends.");
        wolf.Tree?.Abort();
        npc.PlayAnimation(new AnimationName(clip));
        wolf.PreviewUntil = director.Now + TimeSpan.FromSeconds(frames / 25.0 + 0.35);
        return Tr($"Stone wolf: showing {clip}");
    }

    [Command("village", Permission = Accounts.AdminList.Permission, Description = "places all NPCs anew")]
    private string Village(Player caller)
    {
        director.Populate();
        return Tr($"Everybody was placed anew: {director.Agents.Count} NPCs.");
    }

    [Command("spawn", Permission = Accounts.AdminList.Permission, Description = "summons a copy of a character next to you: /spawn <id of an own character or a key> [amount]")]
    private string Spawn(Player caller, string who, int count = 1)
    {
        BehaviorContent content = director.Content;
        if ((content.Khorinis.Find(Npcs.NpcBook.KeyOf(who)) ?? content.Khorinis.Find(who.ToLowerInvariant())) is not { } resident)
        {
            return Tr("Own characters: ") + string.Join(", ", content.Npcs.Files.Keys);
        }

        Position at = caller.Position;
        int amount = Math.Clamp(count, 1, 20);
        for (int i = 0; i < amount; i++)
        {
            double angle = Random.Shared.NextDouble() * 2 * Math.PI;
            director.Summon(resident, new Position(at.X + (float)Math.Sin(angle) * 250, at.Y, at.Z + (float)Math.Cos(angle) * 250));
        }

        return Tr($"Summoned {amount} x {resident.Name}. They disappear after a restart or /village.");
    }

    [Command("kill", Permission = Accounts.AdminList.Permission, Description = "kills the nearest NPC (respawn test)")]
    private string Kill(Player caller, string? id = null)
    {
        NpcAgent? agent = id is null ? Selected(caller) : ById(id);
        if (agent?.Npc is not { IsValid: true } npc) return Tr("No NPC nearby.");
        npc.Health = 0;
        director.Kill(agent, null, caller);
        return Tr($"{agent.Name} died and will be back in {director.Content.Settings.RespawnSeconds:0} s.");
    }

    [Command("need", Permission = Accounts.AdminList.Permission, Description = "sets a need of the nearest NPC (or of all: *): /need <need> <0..1> [*]")]
    private string Need(Player caller, string need, double value, string? who = null)
    {
        IEnumerable<NpcAgent> targets = who == "*" ? director.Agents : Selected(caller) is { } one ? [one] : [];
        int count = 0;
        foreach (NpcAgent agent in targets.Where(a => a.Spec.Resident.Needs.ContainsKey(need)))
        {
            agent.Board.Set("need." + need, Math.Clamp(value, 0, 1));
            count++;
        }
        return count == 0 ? Tr("Nobody nearby has this need.") : Tr($"need.{need} = {value:0.##} for {count} NPCs.");
    }

    [Command("time", Permission = Accounts.AdminList.Permission, Description = "game time: /time 22:00 (schedules and night)")]
    private string Time(Player caller, string time)
    {
        int minutes = Schedule.ParseMinutes(time);
        server.SetTime(new GameTime(minutes / 60 % 24, minutes % 60));
        return Tr($"Game time: {time}.");
    }
}
