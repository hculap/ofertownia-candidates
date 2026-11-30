using System.Globalization;
using Dapper;
using Microsoft.AspNetCore.Mvc.Testing;
using Ofertownia.Candidates.ApiTests.Clients;
using Ofertownia.Candidates.ApiTests.Infrastructure;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.ApiTests;

public sealed class SeedLoaderTests : ApiTestBase
{
    private static readonly DateOnly DataDay = new(2026, 11, 20);

    private static string SeedDirectory => Path.Combine(TestContext.CurrentContext.TestDirectory, "seed");

    [Test]
    public async Task Seed_loads_demo_data_into_empty_database()
    {
        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        seeded.CreateClient();

        Assert.That(await CountAsync("candidates"), Is.EqualTo(150));
        Assert.That(await CountAsync("consents"), Is.EqualTo(204));
        Assert.That(await CountAsync("consent_changes"), Is.EqualTo(213));
    }

    [Test]
    public async Task Seed_resolves_timestamps_against_data_day()
    {
        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        var api = new CandidatesApiClient(seeded.CreateClient());

        var candidate = await Candidates.CandidateAsync(2001);
        var consents = await (await api.GetConsentsAsync()).ReadJsonAsync<ConsentListResponse>();

        Assert.That(candidate.CreatedAt, Is.EqualTo(new DateTimeOffset(2026, 4, 14, 18, 5, 0, TimeSpan.Zero)));
        Assert.That(candidate.LastActivityAt, Is.EqualTo(new DateTimeOffset(2026, 11, 17, 7, 6, 0, TimeSpan.Zero)));
        Assert.That(candidate.UpdatedAt, Is.EqualTo(candidate.LastActivityAt));
        Assert.That(consents.Items[0].ChangedAt, Is.EqualTo(new DateTimeOffset(2026, 5, 4, 18, 30, 0, TimeSpan.Zero)));
    }

    [Test]
    public async Task Seed_loads_skills_as_list()
    {
        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        var api = new CandidatesApiClient(seeded.CreateClient());

        var profile = await (await api.GetProfileAsync()).ReadJsonAsync<ProfileResponse>();

        Assert.That(profile.Skills, Is.EqualTo(new[] { "C#", ".NET", "SQL", "Docker" }));
    }

    [Test]
    public async Task Seed_keeps_identity_of_new_candidates_starting_at_5001()
    {
        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        seeded.CreateClient();

        await using var connection = await Database.OpenConnectionAsync();
        var id = await connection.ExecuteScalarAsync<int>(
            """
            insert into candidates (first_name, last_name, created_at, updated_at, last_activity_at)
            values ('Jan', 'Kowalski', now(), now(), now())
            returning id
            """);

        Assert.That(id, Is.EqualTo(5001));
    }

    [Test]
    public async Task Seed_is_skipped_when_database_is_not_empty()
    {
        await Candidates.GivenCandidateAsync(2001);

        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        seeded.CreateClient();

        Assert.That(await CountAsync("candidates"), Is.EqualTo(1));
        Assert.That(await CountAsync("consents"), Is.Zero);
    }

    [Test]
    public async Task Start_fails_when_seed_is_enabled_without_data_day()
    {
        await using var seeded = WithSeed(dataDay: null);

        Assert.That(() => seeded.CreateClient(), Throws.Exception.With.Message.Contains("Seed:DataDay"));
    }

    private WebApplicationFactory<Program> WithSeed(string? dataDay) =>
        Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:Enabled", "true");
            builder.UseSetting("Seed:Path", SeedDirectory);
            // Always set, so a Seed__DataDay variable from the shell cannot fill in a missing value.
            builder.UseSetting("Seed:DataDay", dataDay ?? "");
        });

    private async Task<long> CountAsync(string table)
    {
        await using var connection = await Database.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<long>($"select count(*) from {table}");
    }
}
