using Dapper;
using Npgsql;
using Ofertownia.Candidates.Consents;
using Ofertownia.Candidates.Profiles;

namespace Ofertownia.Candidates;

public sealed class CandidatesRepository(NpgsqlDataSource dataSource)
{
    public const string AnonymousFirstName = "Anonim";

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

    public async Task<CandidateSummaryRow?> FindSummaryAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<CandidateSummaryRow>(new CommandDefinition(
            "select id, first_name, last_name, city, anonymized_at from candidates where id = @id",
            new { id },
            cancellationToken: cancellationToken));
    }

    /// <summary>Summaries of the candidates that exist, ordered by id, in one query.</summary>
    public async Task<IReadOnlyList<CandidateSummaryRow>> ListSummariesAsync(
        IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<CandidateSummaryRow>(new CommandDefinition(
            """
            select id, first_name, last_name, city, anonymized_at
            from candidates
            where id = any(@ids)
            order by id
            """,
            new { ids = ids.Distinct().ToArray() },
            cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<CandidateContactRow?> FindContactAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<CandidateContactRow>(new CommandDefinition(
            """
            select c.id as candidate_id, c.email, c.anonymized_at, coalesce(s.granted, false) as consent_active
            from candidates c
            left join consents s on s.candidate_id = c.id and s.type = @consentType
            where c.id = @id
            """,
            new { id, consentType = ConsentTypes.CurrentRecruitment },
            cancellationToken: cancellationToken));
    }

    /// <summary>
    /// Anonymizes every profile that is not anonymized yet and was last active before
    /// <paramref name="inactiveBefore"/>. Returns the number of anonymized profiles.
    /// </summary>
    public async Task<int> AnonymizeInactiveAsync(
        DateTimeOffset inactiveBefore, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteAsync(new CommandDefinition(
            """
            update candidates
            set first_name = @anonymousFirstName, last_name = '', email = null, phone = null, city = null,
                headline = null, experience = null, skills = '{}', anonymized_at = @now, updated_at = @now
            where anonymized_at is null and last_activity_at < @inactiveBefore
            """,
            new { inactiveBefore, now, anonymousFirstName = AnonymousFirstName },
            cancellationToken: cancellationToken));
    }

    /// <summary>
    /// Saves the profile together with the consents sent with it and marks the candidate as active now.
    /// Returns <c>null</c> when the profile does not exist or is anonymized.
    /// </summary>
    public async Task<CandidateRow?> UpdateProfileAsync(
        int id, ProfileContent content, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var updated = await connection.QuerySingleOrDefaultAsync<CandidateRow>(new CommandDefinition(
            $"""
            update candidates
            set first_name = @FirstName, last_name = @LastName, email = @Email, phone = @Phone, city = @City,
                headline = @Headline, experience = @Experience, skills = @Skills,
                updated_at = @now, last_activity_at = @now
            where id = @id and anonymized_at is null
            returning {CandidateColumns}
            """,
            new
            {
                id, content.FirstName, content.LastName, content.Email, content.Phone, content.City,
                content.Headline, content.Experience, content.Skills, now,
            },
            transaction,
            cancellationToken: cancellationToken));
        if (updated is null)
        {
            return null;
        }

        foreach (var consent in content.Consents)
        {
            await ConsentsRepository.ApplyAsync(connection, transaction, id, consent, now, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return updated;
    }
}
