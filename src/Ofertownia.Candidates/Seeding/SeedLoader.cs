using System.Globalization;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Ofertownia.Candidates.Seeding;

/// <summary>
/// Loads demo data from <c>candidates-seed.json</c> on start, but only into an empty database
/// and only when <c>Seed:Enabled</c> is true. Everything is inserted in one transaction.
/// </summary>
public sealed class SeedLoader(
    NpgsqlDataSource dataSource,
    IOptions<SeedOptions> options,
    IHostEnvironment environment,
    ILogger<SeedLoader> logger)
{
    public const string FileName = "candidates-seed.json";
    private const int SupportedFormat = 1;

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return;
        }

        var time = new SeedTime(SeedTime.ParseDataDay(settings.DataDay));

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var hasCandidates = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "select exists (select 1 from candidates)", cancellationToken: cancellationToken));
        if (hasCandidates)
        {
            logger.LogInformation("Seed skipped: database not empty");
            return;
        }

        var seed = await ReadAsync(Path.Combine(environment.ContentRootPath, settings.Path, FileName), cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await InsertCandidatesAsync(connection, transaction, seed, time, cancellationToken);
        await InsertConsentsAsync(connection, transaction, seed, time, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Seed loaded for data day {DataDay}: {Candidates} candidates, {Consents} consents, {ConsentChanges} consent changes",
            time.DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            seed.Candidates.Count,
            seed.Consents.Count,
            seed.ConsentChanges.Count);
    }

    private static async Task<CandidatesSeedFile> ReadAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var seed = await JsonSerializer.DeserializeAsync<CandidatesSeedFile>(stream, JsonSerializerOptions.Web, cancellationToken)
            ?? throw new InvalidOperationException($"Seed file '{path}' is empty.");

        return seed.Format == SupportedFormat
            ? seed
            : throw new InvalidOperationException($"Seed file '{path}' has unsupported format {seed.Format}.");
    }

    private static async Task InsertCandidatesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CandidatesSeedFile seed,
        SeedTime time,
        CancellationToken cancellationToken)
    {
        var rows = seed.Candidates.Select(candidate => new
        {
            candidate.Id,
            candidate.FirstName,
            candidate.LastName,
            candidate.Email,
            candidate.Phone,
            candidate.City,
            candidate.Headline,
            candidate.Experience,
            Skills = candidate.Skills.ToArray(),
            CreatedAt = time.Resolve(candidate.CreatedAt),
            UpdatedAt = LastChangeOf(candidate, time),
            LastActivityAt = time.Resolve(candidate.LastActivityAt),
            AnonymizedAt = time.ResolveOptional(candidate.AnonymizedAt),
        });

        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into candidates (id, first_name, last_name, email, phone, city, headline, experience, skills,
                                    created_at, updated_at, last_activity_at, anonymized_at)
            values (@Id, @FirstName, @LastName, @Email, @Phone, @City, @Headline, @Experience, @Skills,
                    @CreatedAt, @UpdatedAt, @LastActivityAt, @AnonymizedAt)
            """,
            rows, transaction, cancellationToken: cancellationToken));
    }

    private static async Task InsertConsentsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CandidatesSeedFile seed,
        SeedTime time,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into consents (candidate_id, type, granted, changed_at)
            values (@CandidateId, @Type, @Granted, @ChangedAt)
            """,
            seed.Consents.Select(consent => ToRow(consent, time)), transaction, cancellationToken: cancellationToken));

        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into consent_changes (candidate_id, type, granted, changed_at)
            values (@CandidateId, @Type, @Granted, @ChangedAt)
            """,
            seed.ConsentChanges.Select(change => ToRow(change, time)), transaction, cancellationToken: cancellationToken));
    }

    private static object ToRow(ConsentSeed consent, SeedTime time) => new
    {
        consent.CandidateId,
        consent.Type,
        consent.Granted,
        ChangedAt = time.Resolve(consent.ChangedAt),
    };

    /// <summary>The file has no update time, so the latest timestamp of the record is used.</summary>
    private static DateTimeOffset LastChangeOf(CandidateSeed candidate, SeedTime time)
    {
        DateTimeOffset?[] changes =
        [
            time.Resolve(candidate.CreatedAt),
            time.Resolve(candidate.LastActivityAt),
            time.ResolveOptional(candidate.AnonymizedAt),
        ];
        return changes.Max()!.Value;
    }
}
