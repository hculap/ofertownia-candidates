using System.Net;
using Microsoft.AspNetCore.Hosting;
using Ofertownia.Candidates.ApiTests.Clients;
using Ofertownia.Candidates.ApiTests.Infrastructure;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.ApiTests;

public sealed class RetentionTests : ApiTestBase
{
    [Test]
    public async Task Retention_anonymizes_profiles_inactive_for_more_than_24_months()
    {
        var now = Time.GetUtcNow();
        await Candidates.GivenCandidateAsync(2001, lastActivityAt: now.AddMonths(-25));
        await Candidates.GivenCandidateAsync(2002, lastActivityAt: now.AddMonths(-23));

        var response = await Api.RunRetentionAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.ReadJsonAsync<RetentionRunResponse>(), Is.EqualTo(new RetentionRunResponse { Anonymized = 1 }));

        var anonymized = await Candidates.CandidateAsync(2001);
        Assert.That(anonymized.FirstName, Is.EqualTo("Anonim"));
        Assert.That(anonymized.LastName, Is.Empty);
        Assert.That(new[] { anonymized.Email, anonymized.Phone, anonymized.City, anonymized.Headline, anonymized.Experience },
            Is.All.Null);
        Assert.That(anonymized.Skills, Is.Empty);
        Assert.That(anonymized.AnonymizedAt, Is.EqualTo(now));

        var active = await Candidates.CandidateAsync(2002);
        Assert.That(active.FirstName, Is.EqualTo("Karolina"));
        Assert.That(active.AnonymizedAt, Is.Null);
    }

    [Test]
    public async Task Profile_inactive_for_exactly_24_months_is_kept()
    {
        await Candidates.GivenCandidateAsync(2001, lastActivityAt: Time.GetUtcNow().AddMonths(-24));

        var result = await (await Api.RunRetentionAsync()).ReadJsonAsync<RetentionRunResponse>();

        Assert.That(result.Anonymized, Is.Zero);
        Assert.That((await Candidates.CandidateAsync(2001)).AnonymizedAt, Is.Null);
    }

    [Test]
    public async Task Already_anonymized_profiles_are_not_counted_again()
    {
        await Candidates.GivenAnonymizedCandidateAsync(2004);
        var anonymizedAt = (await Candidates.CandidateAsync(2004)).AnonymizedAt;

        var result = await (await Api.RunRetentionAsync()).ReadJsonAsync<RetentionRunResponse>();

        Assert.That(result.Anonymized, Is.Zero);
        Assert.That((await Candidates.CandidateAsync(2004)).AnonymizedAt, Is.EqualTo(anonymizedAt));
    }

    [Test]
    public async Task Anonymized_profile_is_no_longer_available_to_the_candidate()
    {
        await Candidates.GivenCandidateAsync(2001, lastActivityAt: Time.GetUtcNow().AddMonths(-30));

        await Api.RunRetentionAsync();

        Assert.That((await Api.GetProfileAsync()).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var summary = await (await Api.GetSummaryAsync(2001)).ReadJsonAsync<CandidateSummaryResponse>();
        Assert.That(summary.DisplayName, Is.EqualTo("Kandydat zanonimizowany"));
    }

    [Test]
    public async Task Retention_uses_configured_number_of_months()
    {
        await Candidates.GivenCandidateAsync(2001, lastActivityAt: Time.GetUtcNow().AddMonths(-7));
        await using var factory = Factory.WithWebHostBuilder(builder => builder.UseSetting("Retention:InactiveMonths", "6"));
        var api = new CandidatesApiClient(factory.CreateClient());

        var result = await (await api.RunRetentionAsync()).ReadJsonAsync<RetentionRunResponse>();

        Assert.That(result.Anonymized, Is.EqualTo(1));
    }
}
