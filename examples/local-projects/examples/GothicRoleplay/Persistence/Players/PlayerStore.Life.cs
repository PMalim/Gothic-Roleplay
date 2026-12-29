using GothicRoleplay.Life;
using GothicRoleplay.Persistence.Life;

namespace GothicRoleplay.Persistence;

/// <summary>Chests, notices, letters, brotherhoods, houses and stalls in the same queue as players, so nothing is saved twice or lost between them.</summary>
public sealed partial class PlayerStore
{
    private readonly LifeRepository life = new(repository);

    public Task<SavedLife> LoadLife() => Enqueue(life.LoadAsync);

    public void SaveChest(string chest, string item, int amount) => InBackground(() => life.SaveChestAsync(chest, item, amount), "a chest was not saved");

    public void SaveNotice(Notice notice) => InBackground(() => life.SaveNoticeAsync(notice), "a notice was not saved");

    public void DeleteNotice(long id) => InBackground(() => life.DeleteNoticeAsync(id), "a notice was not removed");

    public void SaveLetter(Letter letter) => InBackground(() => life.SaveLetterAsync(letter), "a letter was not saved");

    public void DeleteLetter(long id) => InBackground(() => life.DeleteLetterAsync(id), "a letter was not removed");

    public void SaveCompany(Company company)
    {
        // The game goes on before the database gets to it.
        CompanyMember[] members = [.. company.Members];
        var reputation = new Dictionary<string, double>(company.Reputation);
        InBackground(() => life.SaveCompanyAsync(company.Id, company.Name, members, reputation), "a brotherhood was not saved");
    }

    public void DeleteCompany(long id, string chest) => InBackground(() => life.DeleteCompanyAsync(id, chest), "a brotherhood was not removed");

    public void SaveLease(Lease lease) => InBackground(() => life.SaveLeaseAsync(lease), "a house or a stall was not saved");

    public void DeleteLease(string place) => InBackground(() => life.DeleteLeaseAsync(place), "a house was not removed");

    public void SaveGoodPrice(string owner, string item, int price) => InBackground(() => life.SavePriceAsync(owner, item, price), "a price was not saved");

    private void InBackground(Func<Task> save, string failure) => _ = Enqueue(() => Retry(save, failure));
}
