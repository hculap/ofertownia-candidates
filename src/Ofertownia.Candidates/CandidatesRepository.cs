using Dapper;
using Npgsql;

namespace Ofertownia.Candidates;

public sealed class CandidatesRepository(NpgsqlDataSource dataSource)
{
    private const string CandidateColumns =
        """
        id, first_name, last_name, email, phone, city, headline, experience, skills,
        created_at, updated_at, last_activity_at, anonymized_at
        """;

    /// <summary>Returns the candidate unless the profile does not exist or is anonymized.</summary>
    public async Task<CandidateRow?> FindActiveAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<CandidateRow>(new CommandDefinition(
            $"select {CandidateColumns} from candidates where id = @id and anonymized_at is null",
            new { id },
            cancellationToken: cancellationToken));
    }
}
