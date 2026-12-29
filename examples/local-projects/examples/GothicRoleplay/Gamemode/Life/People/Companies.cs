using GothicOnline.Commands;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Brotherhoods: guilds founded by players at the notice board.</summary>
public sealed partial class Gamemode
{
    private void StartCompanies()
    {
        isLifeLoaded = store is null;
        director.Support = SupportOf;
        server.Network.On<CompanyRequestMessage>((player, _) => OpenCompany(player), RequestLimits);
    }

    [Command("brotherhood", Description = "the window of your brotherhood (also key K)")]
    private string Brotherhood(Player caller)
    {
        OpenCompany(caller);
        return "";
    }

    private void OpenCompany(Player player)
    {
        if (isLifeLoaded && CanWork(player, out _) && TryCharacter(player, out _))
        {
            Open(player, new CompanyWindow(this, player));
        }
    }

    private void FoundCompany(Player player, PlayerCharacter character, string name)
    {
        CompanyRules rules = LifeBook.Rules.Guilds;
        if (name.Length < 3)
        {
            Notify(player, Tr("The name needs at least 3 letters."));
            return;
        }

        if (companies.IsTaken(name))
        {
            Notify(player, Tr("There is already a brotherhood with this name."));
            return;
        }

        if (LifeOf(character).Level < rules.Level)
        {
            Notify(player, Tr($"Nobody will follow you yet. Required level: {rules.Level}."));
            return;
        }

        if (!TryPay(player, rules.Price))
        {
            return;
        }

        store?.SaveCompany(companies.Found(name, character.Key, character.Nickname));
        SavePlayer(player, character);
        TellCompany(companies.Of(character.Key)!, Tr($"The brotherhood {name} has been founded."));
    }

    private void InviteToCompany(Player player, Company company, string nickname)
    {
        Player? guest = server.Players.FirstOrDefault(other =>
            TryCharacter(other, out PlayerCharacter? known) && known.Nickname.Equals(nickname, StringComparison.OrdinalIgnoreCase));
        if (guest is null || !TryCharacter(guest, out PlayerCharacter? character))
        {
            Notify(player, Tr("There is nobody with this name on the server."));
            return;
        }

        if (companies.Of(character.Key) is not null)
        {
            Notify(player, Tr("This person already belongs to a brotherhood."));
            return;
        }

        companies.Invite(company, character.Key);
        Notify(player, Tr($"Invited: {character.Nickname}."));
        Notify(guest, Tr($"You are invited to the brotherhood {company.Name}. Press K."));
    }

    private void LeaveCompany(Company company, string member)
    {
        string name = company.Find(member)?.Name ?? "";
        if (companies.Leave(company, member))
        {
            chests.Empty(ChestBook.Common(company.Id));
            store?.DeleteCompany(company.Id, ChestBook.Common(company.Id));
            return;
        }

        store?.SaveCompany(company);
        TellCompany(company, Tr($"{name} no longer belongs to the brotherhood."));
    }

    private void TellCompany(Company company, string text)
    {
        foreach (Player player in server.Players)
        {
            if (TryCharacter(player, out PlayerCharacter? character) && company.Find(character.Key) is not null)
            {
                Notify(player, text);
            }
        }
    }
}
