using Dapper;
using Npgsql;
using Ofertownia.Candidates.Consents;

namespace Ofertownia.Candidates.ApiTests.Steps;

public sealed class CandidateSteps(NpgsqlDataSource database, TimeProvider time)
{
    /// <summary>
    /// Inserts a candidate directly into the database. Dates that are not given are derived from the
    /// current (fake) time: the profile was created a year ago and last used yesterday.
    /// </summary>
    public async Task GivenCandidateAsync(
        int id = 2001,
        string firstName = "Karolina",
        string lastName = "Wieczorek",
        string? email = "karolina.wieczorek@example.test",
        string? phone = "+48601234567",
        string? city = "Warszawa",
        string? headline = "Programistka .NET",
        string? experience = "6 lat doświadczenia jako programistka .NET.",
        string[]? skills = null,
        DateTimeOffset? lastActivityAt = null,
        DateTimeOffset? anonymizedAt = null)
    {
        var now = time.GetUtcNow();
        var createdAt = now.AddYears(-1);

        await using var connection = await database.OpenConnectionAsync();
        await connection.ExecuteAsync(
            """
            insert into candidates (id, first_name, last_name, email, phone, city, headline, experience, skills,
                                    created_at, updated_at, last_activity_at, anonymized_at)
            values (@id, @firstName, @lastName, @email, @phone, @city, @headline, @experience, @skills,
                    @createdAt, @createdAt, @lastActivityAt, @anonymizedAt)
            """,
            new
            {
                id, firstName, lastName, email, phone, city, headline, experience,
                skills = skills ?? ["C#", ".NET", "SQL"],
                createdAt,
                lastActivityAt = lastActivityAt ?? now.AddDays(-1),
                anonymizedAt,
            });
    }

    /// <summary>Inserts a profile in the state left by anonymization.</summary>
    public async Task GivenAnonymizedCandidateAsync(int id)
    {
        var now = time.GetUtcNow();
        await GivenCandidateAsync(id, firstName: "Anonim", lastName: "", email: null, phone: null, city: null,
            headline: null, experience: null, skills: [], lastActivityAt: now.AddMonths(-25), anonymizedAt: now.AddDays(-10));
    }

    public async Task<CandidateRow> CandidateAsync(int id)
    {
        await using var connection = await database.OpenConnectionAsync();
        return await connection.QuerySingleAsync<CandidateRow>(
            """
            select id, first_name, last_name, email, phone, city, headline, experience, skills,
                   created_at, updated_at, last_activity_at, anonymized_at
            from candidates
            where id = @id
            """,
            new { id });
    }

    /// <summary>Sets the current state of one consent (without a history entry).</summary>
    public async Task GivenConsentAsync(
        int candidateId, string type, bool granted, DateTimeOffset? changedAt = null)
    {
        await using var connection = await database.OpenConnectionAsync();
        await connection.ExecuteAsync(
            "insert into consents (candidate_id, type, granted, changed_at) values (@candidateId, @type, @granted, @changedAt)",
            new { candidateId, type, granted, changedAt = changedAt ?? time.GetUtcNow().AddDays(-30) });
    }

    public async Task<IReadOnlyList<ConsentRow>> ConsentChangesAsync(int candidateId)
    {
        await using var connection = await database.OpenConnectionAsync();
        var rows = await connection.QueryAsync<ConsentRow>(
            "select type, granted, changed_at from consent_changes where candidate_id = @candidateId order by id",
            new { candidateId });
        return rows.AsList();
    }
}
