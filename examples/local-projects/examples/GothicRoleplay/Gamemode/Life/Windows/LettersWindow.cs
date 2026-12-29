using System.Globalization;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    private sealed class LettersWindow(Gamemode gamemode, Player player, string spot) : LifeWindow(gamemode, player, spot)
    {
        public override string Id => "letters";

        private string Me => Gamemode.TryCharacter(Player, out PlayerCharacter? character) ? character.Key : "";

        public override void Show()
        {
            Letter[] mine = [.. Gamemode.LettersOf(Me).Reverse()];
            Send(
                Tr("Letters"),
                mine.Length == 0 ? Tr("There are no letters for you.") : "",
                mine.Select(RowOf),
                [new("write", Tr("Write a letter")), new("back", Tr("Back"))]);
        }

        private static LifeRow RowOf(Letter letter)
        {
            var buttons = new List<LifeButton>();
            if (letter.Gold > 0)
            {
                buttons.Add(new LifeButton("gold", Tr($"Take {letter.Gold} gold")));
            }
            else
            {
                buttons.Add(new LifeButton("burn", Tr("Throw away")));
            }

            string sent = letter.SentAt.ToLocalTime().ToString("d MMM, HH:mm", CultureInfo.CurrentCulture);
            return new LifeRow(letter.Id.ToString(), Tr($"From: {letter.From}"), $"{letter.Text}\n{sent}", buttons);
        }

        public override void Act(string action, string key, string[] values)
        {
            switch (action)
            {
                case "write":
                    Gamemode.Open(Player, new LetterWindow(Gamemode, Player, Spot));
                    return;

                case "back":
                    Gamemode.Open(Player, new BoardWindow(Gamemode, Player, Spot));
                    return;
            }

            if (!long.TryParse(key, out long id) || !Gamemode.letters.TryGetValue(id, out Letter? letter) || letter.ToKey != Me)
            {
                return;
            }

            if (action == "gold" && letter.Gold > 0)
            {
                Gamemode.TakeGold(Player, letter);
            }
            else if (action == "burn" && letter.Gold == 0)
            {
                Gamemode.Burn(letter);
            }
        }
    }

    /// <summary>Writing a letter.</summary>
    private sealed class LetterWindow(Gamemode gamemode, Player player, string spot) : LifeWindow(gamemode, player, spot)
    {
        public override string Id => "letter";

        public override void Show() => Send(
            Tr("Write a letter"),
            Tr($"The messenger takes {Gamemode.LifeBook.Rules.Board.Stamp} gold. The receiver does not have to be nearby."),
            [],
            [new("send", Tr("Send")), new("back", Tr("Back"))],
            $"{Tr("To whom (name)")}|32",
            $"{Tr("Letter")}|{Letter.TextLength}",
            $"{Tr("Gold to enclose")}|6");

        public override void Act(string action, string key, string[] values)
        {
            if (action == "send")
            {
                Gamemode.SendLetter(Player, Value(values, 0, 32), Value(values, 1, Letter.TextLength), Number(values, 2));
            }

            Gamemode.Open(Player, new LettersWindow(Gamemode, Player, Spot));
        }
    }
}
