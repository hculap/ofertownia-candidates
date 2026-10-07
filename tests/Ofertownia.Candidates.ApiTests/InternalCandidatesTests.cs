using System.Net;
using Ofertownia.Candidates.ApiTests.Clients;
using Ofertownia.Candidates.ApiTests.Infrastructure;
using Ofertownia.Candidates.Consents;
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
    public async Task Summaries_return_existing_candidates_once_ordered_by_id()
    {
        await Candidates.GivenCandidateAsync(2001, firstName: "Karolina", lastName: "Wieczorek", city: "Warszawa");
        await Candidates.GivenCandidateAsync(2002, firstName: "Justyna", lastName: "Krajewska", city: "Kraków");
        await Candidates.GivenAnonymizedCandidateAsync(2004);

        var response = await Api.ListSummariesAsync([2004, 9999, 2002, 2001, 2002]);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var summaries = await response.ReadJsonAsync<CandidateSummariesResponse>();
        Assert.That(summaries.Items, Is.EqualTo(new[]
        {
            new CandidateSummaryResponse { Id = 2001, DisplayName = "Karolina Wieczorek", City = "Warszawa", Anonymized = false },
            new CandidateSummaryResponse { Id = 2002, DisplayName = "Justyna Krajewska", City = "Kraków", Anonymized = false },
            new CandidateSummaryResponse { Id = 2004, DisplayName = "Kandydat zanonimizowany", City = null, Anonymized = true },
        }));
    }

    [Test]
    public async Task Summaries_of_empty_list_are_empty()
    {
        var summaries = await (await Api.ListSummariesAsync([])).ReadJsonAsync<CandidateSummariesResponse>();

        Assert.That(summaries.Items, Is.Empty);
    }

    [Test]
    public async Task Summaries_accept_500_ids_and_reject_more()
    {
        var accepted = await Api.ListSummariesAsync(Enumerable.Range(2001, 500).ToList());
        var rejected = await Api.ListSummariesAsync(Enumerable.Range(2001, 501).ToList());

        Assert.That(accepted.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(rejected.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await rejected.ReadProblemAsync();
        Assert.That(problem.Errors, Is.EqualTo(new Dictionary<string, string[]>
        {
            ["ids"] = ["Można podać najwyżej 500 identyfikatorów."],
        }));
    }

    [Test]
    public async Task Summaries_without_ids_return_400()
    {
        var response = await Api.ListSummariesAsync(null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Contact_returns_email_when_current_recruitment_consent_is_granted()
    {
        await Candidates.GivenCandidateAsync(2001, email: "karolina.wieczorek@example.test");
        await Candidates.GivenConsentAsync(2001, ConsentTypes.CurrentRecruitment, granted: true);

        var response = await Api.GetContactAsync(2001);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.ReadJsonAsync<CandidateContactResponse>(), Is.EqualTo(new CandidateContactResponse
        {
            CandidateId = 2001,
            Email = "karolina.wieczorek@example.test",
            ConsentActive = true,
        }));
    }

    [Test]
    public async Task Contact_hides_email_when_consent_is_withdrawn()
    {
        await Candidates.GivenCandidateAsync(2003);
        await Candidates.GivenConsentAsync(2003, ConsentTypes.CurrentRecruitment, granted: false);
        await Candidates.GivenConsentAsync(2003, ConsentTypes.FutureRecruitment, granted: true);

        var contact = await (await Api.GetContactAsync(2003)).ReadJsonAsync<CandidateContactResponse>();

        Assert.That(contact, Is.EqualTo(new CandidateContactResponse { CandidateId = 2003, Email = null, ConsentActive = false }));
    }

    [Test]
    public async Task Contact_hides_email_when_consent_was_never_given()
    {
        await Candidates.GivenCandidateAsync(2001);

        var contact = await (await Api.GetContactAsync(2001)).ReadJsonAsync<CandidateContactResponse>();

        Assert.That(contact.Email, Is.Null);
        Assert.That(contact.ConsentActive, Is.False);
    }

    [Test]
    public async Task Contact_of_anonymized_candidate_has_no_email()
    {
        await Candidates.GivenAnonymizedCandidateAsync(2004);
        await Candidates.GivenConsentAsync(2004, ConsentTypes.CurrentRecruitment, granted: true);

        var contact = await (await Api.GetContactAsync(2004)).ReadJsonAsync<CandidateContactResponse>();

        Assert.That(contact, Is.EqualTo(new CandidateContactResponse { CandidateId = 2004, Email = null, ConsentActive = true }));
    }

    [Test]
    public async Task Contact_of_unknown_candidate_returns_404()
    {
        var response = await Api.GetContactAsync(9999);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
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
