using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>The notice board: jobs from other players, and the way to letters and the brotherhood.</summary>
    private sealed class BoardWindow(Gamemode gamemode, Player player, string spot) : LifeWindow(gamemode, player, spot)
    {
        private const string EventKey = "event";
        private const string WantedKey = "wanted/";

        public override string Id => "board";

        private string Me => Gamemode.TryCharacter(Player, out PlayerCharacter? character) ? character.Key : "";

        public override void Show()
        {
            Gamemode.DropOldNotices();
            int waiting = Gamemode.LettersOf(Me).Count();
            Send(
                Tr("Notice board"),
                Gamemode.notices.Count == 0 && Gamemode.LifeBook.Wanted.Count == 0 ? Tr("Nobody has pinned anything here yet.") : "",
                EventRows().Concat(WantedRows()).Concat(Gamemode.notices.Values.Reverse().Select(RowOf)),
                [
                    new("write", Tr("New notice")),
                    new("letters", waiting > 0 ? Tr($"Letters ({waiting})") : Tr("Letters")),
                    new("company", Tr("Brotherhood")),
                ]);
        }

        private IEnumerable<LifeRow> EventRows()
        {
            if (Gamemode.happening is not { } state)
            {
                yield break;
            }

            int minutes = Math.Max(0, (int)(state.EndsAt - Gamemode.server.Clock.Elapsed).TotalMinutes);
            bool isOpen = state.Definition.Kind == EventKind.Tournament && state.Bracket is null;
            bool isListed = state.Names.ContainsKey(Me);
            string note = !isOpen ? Tr($"It lasts for {minutes} more minutes.")
                : isListed ? Tr($"You are on the list. It starts in {minutes} minutes.")
                : Tr($"Sign up here. It starts in {minutes} minutes. First prize: {state.Definition.Gold} gold.");
            yield return new LifeRow(EventKey, state.Definition.Name, note, isOpen && !isListed ? [new("signup", Tr("Sign up"))] : []);
        }

        private IEnumerable<LifeRow> WantedRows()
        {
            if (!Gamemode.TryCharacter(Player, out PlayerCharacter? character))
            {
                yield break;
            }

            foreach ((string id, Wanted wanted) in Gamemode.LifeBook.Wanted.Where(entry => IsWanted(character, entry.Key, entry.Value)))
            {
                int killed = character.Memory.Recall(Wanted.KilledFact(id));
                yield return new LifeRow(
                    WantedKey + id,
                    Tr($"Wanted: {wanted.Title}"),
                    $"{wanted.Text}\n{Tr($"Killed: {killed} of {wanted.Count}. Reward: {wanted.Gold} gold.")}",
                    killed >= wanted.Count ? [new("reward", Tr("Take the reward"))] : []);
            }
        }

        private LifeRow RowOf(Notice notice)
        {
            string reward = notice.Reward > 0 ? Tr($"Reward: {notice.Reward} gold.") : Tr("No reward.");
            string state = notice.IsTaken ? " " + Tr($"Taken by {notice.Taker}.") : "";
            return new LifeRow(notice.Id.ToString(), notice.Title, $"{notice.Text}\n{notice.Author}. {reward}{state}", ButtonsOf(notice));
        }

        private List<LifeButton> ButtonsOf(Notice notice)
        {
            var buttons = new List<LifeButton>();
            if (notice.AuthorKey == Me)
            {
                if (notice.IsTaken)
                {
                    buttons.Add(new LifeButton("pay", Tr("Pay")));
                }

                buttons.Add(new LifeButton("remove", Tr("Take down")));
            }
            else if (notice.TakerKey == Me)
            {
                buttons.Add(new LifeButton("leave", Tr("Give up")));
            }
            else if (!notice.IsTaken)
            {
                buttons.Add(new LifeButton("take", Tr("Take")));
            }

            return buttons;
        }

        public override void Act(string action, string key, string[] values)
        {
            switch (action)
            {
                case "write":
                    Gamemode.Open(Player, new NoticeWindow(Gamemode, Player, Spot));
                    return;

                case "letters":
                    Gamemode.Open(Player, new LettersWindow(Gamemode, Player, Spot));
                    return;

                case "company":
                    Gamemode.OpenCompany(Player);
                    return;

                case "signup":
                    Gamemode.SignUp(Player);
                    return;

                case "reward" when key.StartsWith(WantedKey, StringComparison.Ordinal):
                    Gamemode.PayWanted(Player, key[WantedKey.Length..]);
                    return;
            }

            if (long.TryParse(key, out long id) && Gamemode.notices.TryGetValue(id, out Notice? notice) && ButtonsOf(notice).Exists(button => button.Action == action))
            {
                Gamemode.ChangeNotice(Player, notice, action);
            }
        }
    }

    /// <summary>Writing a notice.</summary>
    private sealed class NoticeWindow(Gamemode gamemode, Player player, string spot) : LifeWindow(gamemode, player, spot)
    {
        public override string Id => "notice";

        public override void Show() => Send(
            Tr("New notice"),
            Tr("The reward is taken from you now and waits until you pay whoever does the job. It returns when you take the notice down."),
            [],
            [new("pin", Tr("Pin it")), new("back", Tr("Back"))],
            $"{Tr("Title")}|{Notice.TitleLength}",
            $"{Tr("What is to be done")}|{Notice.TextLength}",
            $"{Tr("Reward in gold")}|6");

        public override void Act(string action, string key, string[] values)
        {
            if (action == "pin" && !Gamemode.PinNotice(Player, Value(values, 0, Notice.TitleLength), Value(values, 1, Notice.TextLength), Number(values, 2)))
            {
                return;
            }

            Gamemode.Open(Player, new BoardWindow(Gamemode, Player, Spot));
        }
    }
}
