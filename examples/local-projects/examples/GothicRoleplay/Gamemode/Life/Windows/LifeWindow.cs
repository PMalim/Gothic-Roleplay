using GothicOnline.Network;
using GothicRoleplay.Players.Diary;

namespace GothicRoleplay;

/// <summary>Windows of everyday life. The server says what is in them, the client only draws and sends back the button.</summary>
public sealed partial class Gamemode
{
    /// <summary>More rows would not fit in one message.</summary>
    private const int MostRows = 60;

    private static readonly PacketLimits LifeWindowLimits = new(maximumBytes: 4096, messagesPerSecond: 5);

    private readonly Dictionary<PlayerId, LifeWindow> openWindows = [];

    private void StartLifeWindows()
    {
        server.Network.Register<LifeWindowMessage>();
        server.Network.On<LifeActionMessage>(ActInWindow, LifeWindowLimits);
    }

    private void Open(Player player, LifeWindow window)
    {
        openWindows[player.Id] = window;
        window.Show();
    }

    private void CloseWindow(Player player)
    {
        if (openWindows.Remove(player.Id))
        {
            server.Network.Send(player, new LifeWindowMessage("", "", "", [], [], [], [], [], [], [], []));
        }
    }

    private void ActInWindow(Player player, LifeActionMessage message)
    {
        if (!openWindows.TryGetValue(player.Id, out LifeWindow? window) || window.Id != message.Window)
        {
            return;
        }

        if (!CanWork(player, out _) || !window.IsAtPlace)
        {
            CloseWindow(player);
            return;
        }

        using DiaryCauses.Scope cause = causes.Begin("window", window.Id);
        window.Act(message.Action, message.Key, message.Values);
        if (openWindows.GetValueOrDefault(player.Id) == window)
        {
            window.Show();
        }
    }

    private sealed record LifeButton(string Action, string Caption)
    {
        public override string ToString() => $"{Action}|{Caption}";
    }

    private sealed record LifeRow(string Key, string Name, string Note, IReadOnlyList<LifeButton> Buttons, string Item = "", int Amount = 0);

    /// <summary>One open window of one player.</summary>
    private abstract class LifeWindow(Gamemode gamemode, Player player, string spot)
    {
        protected Gamemode Gamemode { get; } = gamemode;
        protected Player Player { get; } = player;
        /// <summary>The place it was opened at; empty: it works everywhere.</summary>
        protected string Spot { get; } = spot;

        public abstract string Id { get; }

        public virtual bool IsAtPlace => Spot.Length == 0 || (Gamemode.LifeBook.Spots.TryGetValue(Spot, out GothicRoleplay.Life.Spot? place) && Gamemode.IsAt(Player, place));

        public abstract void Show();

        public abstract void Act(string action, string key, string[] values);

        protected void Send(string title, string text, IEnumerable<LifeRow> rows, IEnumerable<LifeButton> buttons, params string[] fields)
        {
            LifeRow[] shown = [.. rows.Take(MostRows)];
            Gamemode.server.Network.Send(Player, new LifeWindowMessage(
                Id,
                title,
                text,
                [.. shown.Select(row => row.Key)],
                [.. shown.Select(row => row.Name)],
                [.. shown.Select(row => row.Note)],
                [.. shown.Select(row => row.Item)],
                [.. shown.Select(row => row.Amount)],
                [.. shown.Select(row => string.Join('\n', row.Buttons))],
                fields,
                [.. buttons.Select(button => button.ToString())]));
        }

        protected static string Value(string[] values, int index, int limit) => index < values.Length ? PlainText.Clean(values[index], limit) : "";

        protected static int Number(string[] values, int index) =>
            int.TryParse(Value(values, index, 9), out int number) && number > 0 ? number : 0;
    }
}
