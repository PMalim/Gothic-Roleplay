namespace GothicRoleplay.Life;

public enum CompanyRank
{
    Member,
    Officer,
    Leader,
}

public sealed record CompanyMember(string Key, string Name, CompanyRank Rank);

/// <summary>A brotherhood: a guild made by players. Not the same as the guild of the character, which NPCs look at.</summary>
public sealed class Company(long id, string name)
{
    private readonly List<CompanyMember> members = [];
    private readonly Dictionary<string, double> reputation = new(StringComparer.OrdinalIgnoreCase);

    public long Id { get; } = id;
    public string Name { get; } = name;
    public IReadOnlyList<CompanyMember> Members => members;
    /// <summary>What members have earned for the brotherhood (community → points).</summary>
    public IReadOnlyDictionary<string, double> Reputation => reputation;

    public CompanyMember? Find(string player) => members.Find(member => member.Key == player);

    public CompanyRank? RankOf(string player) => Find(player)?.Rank;

    public void Add(CompanyMember member) => members.Add(member);

    public void SetReputation(string community, double points) => reputation[community] = points;

    public void AddReputation(string community, int amount, CompanyRules rules) =>
        reputation[community] = Math.Clamp(reputation.GetValueOrDefault(community) + amount * rules.Share, -rules.Most, rules.Most);

    /// <summary>Points every member has in the community for being one of the brotherhood.</summary>
    public int SupportIn(string community) => (int)Math.Truncate(reputation.GetValueOrDefault(community));

    /// <summary>Officers remove members, the leader everybody but themselves.</summary>
    public bool MayRemove(string who, string whom) =>
        RankOf(who) is { } rank && RankOf(whom) is { } other && rank >= CompanyRank.Officer && rank > other;

    public bool MayInvite(string who) => RankOf(who) >= CompanyRank.Officer;

    /// <summary>A leaving leader passes the lead to the highest and longest member.</summary>
    public bool Remove(string player)
    {
        if (Find(player) is not { } leaving)
        {
            return false;
        }

        members.Remove(leaving);
        if (leaving.Rank == CompanyRank.Leader && members.Count > 0)
        {
            SetRank(members.MaxBy(member => member.Rank)!.Key, CompanyRank.Leader);
        }

        return true;
    }

    public bool SetRank(string player, CompanyRank rank)
    {
        int index = members.FindIndex(member => member.Key == player);
        if (index < 0)
        {
            return false;
        }

        members[index] = members[index] with { Rank = rank };
        return true;
    }
}

/// <summary>All brotherhoods. A player belongs to at most one. Logic only, without the server and the database.</summary>
public sealed class CompanyBook
{
    public const int NameLength = 32;

    private readonly Dictionary<long, Company> companies = [];
    private readonly HashSet<(long Company, string Player)> invitations = [];

    public IReadOnlyCollection<Company> All => companies.Values;

    public Company? Of(string player) => companies.Values.FirstOrDefault(company => company.Find(player) is not null);

    public Company? Find(long id) => companies.GetValueOrDefault(id);

    public void Restore(Company company) => companies[company.Id] = company;

    public bool IsTaken(string name) => companies.Values.Any(company => company.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public Company Found(string name, string player, string nickname)
    {
        var company = new Company(companies.Keys.DefaultIfEmpty().Max() + 1, name);
        company.Add(new CompanyMember(player, nickname, CompanyRank.Leader));
        companies[company.Id] = company;
        return company;
    }

    public void Invite(Company company, string player) => invitations.Add((company.Id, player));

    public IEnumerable<Company> InvitationsOf(string player) =>
        invitations.Where(invitation => invitation.Player == player).Select(invitation => Find(invitation.Company)).OfType<Company>();

    public bool Join(long id, string player, string nickname, CompanyRules rules)
    {
        if (Find(id) is not { } company || !invitations.Contains((id, player)) || Of(player) is not null || company.Members.Count >= rules.Members)
        {
            return false;
        }

        invitations.RemoveWhere(invitation => invitation.Player == player);
        company.Add(new CompanyMember(player, nickname, CompanyRank.Member));
        return true;
    }

    /// <summary>A brotherhood without members is gone.</summary>
    /// <returns>True: that was the last one.</returns>
    public bool Leave(Company company, string player)
    {
        company.Remove(player);
        return company.Members.Count == 0 && companies.Remove(company.Id);
    }
}
