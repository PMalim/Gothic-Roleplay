using GothicRoleplay.Life;
using GothicRoleplay.Persistence.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>What players share: chests, notices, letters and brotherhoods. Read once, saved with every change.</summary>
public sealed partial class Gamemode
{
    private readonly ChestBook chests = new();
    private readonly CompanyBook companies = new();
    private readonly SortedDictionary<long, Notice> notices = [];
    private readonly SortedDictionary<long, Letter> letters = [];

    /// <summary>False: the database has not answered yet, and changes now would replace what it holds.</summary>
    private bool isLifeLoaded;

    private async Task LoadLife()
    {
        SavedLife saved = await store!.LoadLife();
        foreach ((string chest, string item, int amount) in saved.Chests)
        {
            chests.Change(chest, item, amount);
        }

        foreach (Notice notice in saved.Notices)
        {
            notices[notice.Id] = notice;
        }

        foreach (Letter letter in saved.Letters)
        {
            letters[letter.Id] = letter;
        }

        foreach (Company company in saved.Companies)
        {
            companies.Restore(company);
        }

        foreach (Lease lease in saved.Leases)
        {
            leases.Restore(lease);
        }

        foreach ((string owner, string item, int price) in saved.Prices)
        {
            leases.SetPrice(owner, item, price);
        }

        isLifeLoaded = true;
    }

    private static long NextId<T>(SortedDictionary<long, T> entries) => entries.Count == 0 ? 1 : entries.Keys.Max() + 1;

    /// <summary>Reputation earned by a member also builds the good name of the brotherhood.</summary>
    private void GainReputation(PlayerCharacter character, string community, int amount)
    {
        if (amount == 0 || community.Length == 0)
        {
            return;
        }

        character.Relations.ChangeReputation(community, amount, director.Content.Settings);
        ShareReputation(character, community, amount);
    }

    private void ShareReputation(PlayerCharacter character, string community, int amount)
    {
        if (amount != 0 && community.Length > 0 && companies.Of(character.Key) is { } company)
        {
            company.AddReputation(community, amount, LifeBook.Rules.Guilds);
            store?.SaveCompany(company);
        }
    }

    private int SupportOf(string nickname, string community)
    {
        PlayerCharacter? character = characters.Values.FirstOrDefault(character => character.Nickname == nickname);
        return character is null ? 0 : companies.Of(character.Key)?.SupportIn(community) ?? 0;
    }

    /// <summary>Takes gold from the inventory; false: there is not enough.</summary>
    private bool TryPay(Player player, int gold)
    {
        if (gold == 0)
        {
            return true;
        }

        if (!ledgers.TryGetValue(player.Id, out ItemLedger? ledger) || !ledger.TryTake(Gold, gold))
        {
            Notify(player, Tr($"You need {gold} gold."));
            return false;
        }

        player.Inventory.Remove(new ItemInstance(Gold), gold);
        return true;
    }

    private void SaveNow(Player player)
    {
        if (TryCharacter(player, out PlayerCharacter? character))
        {
            SavePlayer(player, character);
        }
    }
}
