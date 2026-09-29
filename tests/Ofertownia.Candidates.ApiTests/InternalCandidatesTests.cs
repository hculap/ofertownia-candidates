using System.Net;
using Ofertownia.Candidates.ApiTests.Clients;
using Ofertownia.Candidates.ApiTests.Infrastructure;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.ApiTests;

public sealed class InternalCandidatesTests : ApiTestBase
{
    [Test]
    public async Task Summary_returns_display_name_and_city()
    {
        await Candidates.GivenCandidateAsync(2001, firstName: "Karolina", lastName: "Wieczorek", city: "Warszawa");

        var response = await Api.WithoutDemoUser().GetSummaryAsync(2001);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.ReadJsonAsync<CandidateSummaryResponse>(), Is.EqualTo(new CandidateSummaryResponse
        {
            Id = 2001,
            DisplayName = "Karolina Wieczorek",
            City = "Warszawa",
            Anonymized = false,
        }));
    }

    [Test]
    public async Task Summary_of_anonymized_candidate_hides_name_and_city()
    {
        await Candidates.GivenAnonymizedCandidateAsync(2004);

        var summary = await (await Api.GetSummaryAsync(2004)).ReadJsonAsync<CandidateSummaryResponse>();

        Assert.That(summary, Is.EqualTo(new CandidateSummaryResponse
        {
            Id = 2004,
            DisplayName = "Kandydat zanonimizowany",
            City = null,
            Anonymized = true,
        }));
    }

    [Test]
    public async Task Summary_of_unknown_candidate_returns_404()
    {
        var response = await Api.GetSummaryAsync(9999);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Detail, Is.EqualTo("Nie znaleziono kandydata."));
    }
}
