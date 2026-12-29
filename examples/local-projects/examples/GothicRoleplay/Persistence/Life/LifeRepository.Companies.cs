using Dapper;
using GothicRoleplay.Life;
using Npgsql;

namespace GothicRoleplay.Persistence.Life;

public sealed partial class LifeRepository
{
    private static async Task<IReadOnlyList<Company>> LoadCompaniesAsync(NpgsqlConnection connection)
    {
        Dictionary<long, Company> companies = (await connection.QueryAsync<(long Id, string Name)>("SELECT id, name FROM company").ConfigureAwait(false))
            .ToDictionary(row => row.Id, row => new Company(row.Id, row.Name));
        foreach ((long company, string key, string name, string rank) in await connection.QueryAsync<(long, string, string, string)>(
            "SELECT company_id, player_key, name, rank FROM company_member").ConfigureAwait(false))
        {
            companies[company].Add(new CompanyMember(key, name, Enum.Parse<CompanyRank>(rank)));
        }

        foreach ((long company, string community, double points) in await connection.QueryAsync<(long, string, double)>(
            "SELECT company_id, community, reputation FROM company_reputation").ConfigureAwait(false))
        {
            companies[company].SetReputation(community, points);
        }

        return [.. companies.Values];
    }

    /// <summary>The whole brotherhood at once: there are few members and they rarely change.</summary>
    public async Task SaveCompanyAsync(long id, string name, IReadOnlyList<CompanyMember> members, IReadOnlyDictionary<string, double> reputation)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync().ConfigureAwait(false);
        await connection.ExecuteAsync("INSERT INTO company (id, name) VALUES (@id, @name) ON CONFLICT (id) DO NOTHING", new { id, name }, transaction).ConfigureAwait(false);
        await connection.ExecuteAsync("DELETE FROM company_member WHERE company_id = @id", new { id }, transaction).ConfigureAwait(false);
        await connection.ExecuteAsync(
            "INSERT INTO company_member (player_key, company_id, name, rank) VALUES (@Key, @id, @Name, @Rank)",
            members.Select(member => new { member.Key, id, member.Name, Rank = member.Rank.ToString() }),
            transaction).ConfigureAwait(false);
        await connection.ExecuteAsync(
            """
            INSERT INTO company_reputation (company_id, community, reputation) VALUES (@id, @Community, @Points)
            ON CONFLICT (company_id, community) DO UPDATE SET reputation = excluded.reputation
            """,
            reputation.Select(entry => new { id, Community = entry.Key, Points = entry.Value }),
            transaction).ConfigureAwait(false);
        await transaction.CommitAsync().ConfigureAwait(false);
    }

    /// <summary>Also empties its common chest.</summary>
    public async Task DeleteCompanyAsync(long id, string chest)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(
            "DELETE FROM company WHERE id = @id; DELETE FROM chest_item WHERE chest = @chest",
            new { id, chest }).ConfigureAwait(false);
    }
}
