using GothicOnline.Commands;

namespace GothicRoleplay;

/// <summary>Shared parts of commands.</summary>
public sealed partial class Gamemode
{
    /// <summary>The NPC under the cursor (focus) or the nearest living one within 20 m.</summary>
    private NpcAgent? Selected(Player player)
    {
        if (player.Focus is Npc focused && director.AgentOf(focused) is { } agent) return agent;
        Position here = player.Position;
        return director.Agents.Where(a => a.IsAlive && a.Position.DistanceTo(here).Centimeters < 2000).MinBy(a => a.Position.DistanceSquared(here));
    }

    /// <summary>By the id of the NPC in G2O or by the "#number" of the agent.</summary>
    private NpcAgent? ById(string text)
    {
        if (text.StartsWith('#') && int.TryParse(text[1..], out int index)) return director.Agents.FirstOrDefault(a => a.Index == index);
        return int.TryParse(text, out int id) ? director.Agents.FirstOrDefault(a => a.Npc?.Id.Value == id) : null;
    }

    private string Global() =>
        $"godz. {director.Global.Get("time") ?? "-"}{(director.Global.Get("night") is true ? " (noc)" : "")}" +
        (director.Global.Get("alarm") is Position alarm ? Tr($", ALARM by {director.Global.Get("alarm.by")} {Blackboard.Format(alarm)}") : "");

    private static ColorRgb Color(string line) =>
        line.Contains("[R]") ? Texts.Running : line.Contains("[+]") ? Texts.Success : line.Contains("[-]") ? Texts.Failure : Texts.Idle;

    private static string Safe(string name) => string.Concat(name.Select(c => char.IsLetterOrDigit(c) ? c : '_'));

    private static class Texts
    {
        public static readonly ColorRgb Title = new(255, 215, 120), Info = new(220, 220, 220), Error = new(255, 120, 120);
        public static readonly ColorRgb Running = new(255, 230, 90), Success = new(130, 230, 130), Failure = new(240, 120, 120), Idle = new(150, 150, 150);

        public static CommandMessages Commands => new()
        {
            Usage = Tr("Usage: {0}"),
            InvalidArgument = Tr("Wrong argument. {1}"),
            NoPermission = Tr("You are not allowed to use /{0}."),
            Failed = Tr("The command /{0} failed (details in the server log)."),
            UnknownHelp = Tr("There is no command /{0}."),
            HelpHeader = Tr("Commands:"),
            TranslateDescription = Tr,
            HelpEntry = "{0}",
            HelpEntryWithDescription = "{0} - {1}",
            HelpAliases = Tr("Aliases: {0}"),
            ArgumentErrors =
            {
                [CommandArgumentError.TooManyArguments] = Tr("Too many arguments."),
                [CommandArgumentError.MissingValue] = Tr("Give a value for '{1}'."),
                [CommandArgumentError.InvalidValue] = Tr("Wrong value for '{1}'."),
                [CommandArgumentError.ExpectedInt32] = Tr("'{1}' must be a whole number."),
                [CommandArgumentError.ExpectedNumber] = Tr("'{1}' must be a number."),
            },
        };
    }
}
