using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>The brotherhood: members, the chest and invitations.</summary>
    private sealed class CompanyWindow(Gamemode gamemode, Player player) : LifeWindow(gamemode, player, "")
    {
        public override string Id => "company";

        private CompanyRules Rules => Gamemode.LifeBook.Rules.Guilds;

        public override void Show()
        {
            if (!Gamemode.TryCharacter(Player, out PlayerCharacter? character))
            {
                return;
            }

            if (Gamemode.companies.Of(character.Key) is { } company)
            {
                ShowOwn(company, character.Key);
            }
            else
            {
                ShowFounding(character.Key);
            }
        }

        private void ShowFounding(string me) => Send(
            Tr("Brotherhood"),
            Tr($"You belong to no brotherhood. Founding one costs {Rules.Price} gold and needs level {Rules.Level}. Members share a chest and a good name."),
            Gamemode.companies.InvitationsOf(me).Select(company => new LifeRow(
                company.Id.ToString(), company.Name, Tr($"Members: {company.Members.Count}. You are invited."), [new LifeButton("join", Tr("Join"))])),
            [new LifeButton("found", Tr("Found"))],
            $"{Tr("Name of the brotherhood")}|{CompanyBook.NameLength}");

        private void ShowOwn(Company company, string me)
        {
            string[] fame =
            [
                .. company.Reputation.Keys
                    .Where(community => company.SupportIn(community) != 0 && Gamemode.director.Content.Settings.Communities.ContainsKey(community))
                    .Select(community => $"{Gamemode.director.Content.Settings.Communities[community].Label} {company.SupportIn(community):+0;-0}"),
            ];
            bool mayInvite = company.MayInvite(me);
            var buttons = new List<LifeButton>();
            if (mayInvite)
            {
                buttons.Add(new LifeButton("invite", Tr("Invite")));
            }

            buttons.Add(new LifeButton("leave", Tr("Leave the brotherhood")));
            Send(
                company.Name,
                fame.Length > 0 ? Tr($"Good name: {string.Join(", ", fame)}") : Tr("Nobody has heard of you yet. Work for farms and the city, and the whole brotherhood gains."),
                company.Members.OrderByDescending(member => member.Rank).ThenBy(member => member.Name, StringComparer.CurrentCulture).Select(member => RowOf(company, member, me)),
                buttons,
                mayInvite ? [$"{Tr("Name of the invited")}|32"] : []);
        }

        private LifeRow RowOf(Company company, CompanyMember member, string me)
        {
            var buttons = new List<LifeButton>();
            if (company.RankOf(me) == CompanyRank.Leader && member.Key != me)
            {
                buttons.Add(member.Rank == CompanyRank.Member ? new LifeButton("raise", Tr("Promote")) : new LifeButton("lower", Tr("Demote")));
            }

            if (company.MayRemove(me, member.Key))
            {
                buttons.Add(new LifeButton("expel", Tr("Expel")));
            }

            return new LifeRow(member.Key, member.Name, NameOf(member.Rank), buttons);
        }

        private static string NameOf(CompanyRank rank) => rank switch
        {
            CompanyRank.Leader => Tr("Leader"),
            CompanyRank.Officer => Tr("Right hand"),
            _ => Tr("Member"),
        };

        public override void Act(string action, string key, string[] values)
        {
            if (!Gamemode.TryCharacter(Player, out PlayerCharacter? character))
            {
                return;
            }

            if (Gamemode.companies.Of(character.Key) is { } company)
            {
                ActAsMember(company, character.Key, action, key, values);
            }
            else if (action == "found")
            {
                Gamemode.FoundCompany(Player, character, Value(values, 0, CompanyBook.NameLength));
            }
            else if (action == "join" && long.TryParse(key, out long id) && Gamemode.companies.Join(id, character.Key, character.Nickname, Rules))
            {
                Company joined = Gamemode.companies.Find(id)!;
                Gamemode.store?.SaveCompany(joined);
                Gamemode.TellCompany(joined, Tr($"{character.Nickname} joins the brotherhood."));
            }
        }

        private void ActAsMember(Company company, string me, string action, string key, string[] values)
        {
            bool isLeader = company.RankOf(me) == CompanyRank.Leader;
            switch (action)
            {
                case "invite" when company.MayInvite(me):
                    Gamemode.InviteToCompany(Player, company, Value(values, 0, 32));
                    break;

                case "leave":
                    Gamemode.LeaveCompany(company, me);
                    break;

                case "expel" when company.MayRemove(me, key):
                    Gamemode.LeaveCompany(company, key);
                    break;

                case "raise" or "lower" when isLeader && key != me:
                    company.SetRank(key, action == "raise" ? CompanyRank.Officer : CompanyRank.Member);
                    Gamemode.store?.SaveCompany(company);
                    break;
            }
        }
    }
}
