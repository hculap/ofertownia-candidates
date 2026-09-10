using System.Net;
using Ofertownia.Candidates.ApiTests.Clients;
using Ofertownia.Candidates.ApiTests.Infrastructure;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.ApiTests;

public sealed class ProfileTests : ApiTestBase
{
    [Test]
    public async Task Profile_returns_data_of_candidate_from_demo_header()
    {
        await Candidates.GivenCandidateAsync(2001);
        await Candidates.GivenCandidateAsync(2002, firstName: "Justyna", lastName: "Krajewska",
            email: "justyna.krajewska@example.test", phone: null, city: "Kraków", headline: null, experience: null,
            skills: []);

        var response = await Api.AsCandidate(2002).GetProfileAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var profile = await response.ReadJsonAsync<ProfileResponse>();
        Assert.That(profile.Id, Is.EqualTo(2002));
        Assert.That(profile.FirstName, Is.EqualTo("Justyna"));
        Assert.That(profile.LastName, Is.EqualTo("Krajewska"));
        Assert.That(profile.Email, Is.EqualTo("justyna.krajewska@example.test"));
        Assert.That(profile.Phone, Is.Null);
        Assert.That(profile.City, Is.EqualTo("Kraków"));
        Assert.That(profile.Headline, Is.Null);
        Assert.That(profile.Experience, Is.Null);
        Assert.That(profile.Skills, Is.Empty);
    }

    [Test]
    public async Task Profile_returns_skills_in_saved_order()
    {
        await Candidates.GivenCandidateAsync(2001, skills: ["SQL", "C#", "Docker"]);

        var profile = await (await Api.GetProfileAsync()).ReadJsonAsync<ProfileResponse>();

        Assert.That(profile.Skills, Is.EqualTo(new[] { "SQL", "C#", "Docker" }));
    }

    [Test]
    public async Task Reading_profile_keeps_last_activity_unchanged()
    {
        var lastActivityAt = Time.GetUtcNow().AddDays(-5);
        await Candidates.GivenCandidateAsync(2001, lastActivityAt: lastActivityAt);

        await Api.GetProfileAsync();

        Assert.That((await Candidates.CandidateAsync(2001)).LastActivityAt, Is.EqualTo(lastActivityAt));
    }

    [Test]
    public async Task Profile_of_anonymized_candidate_returns_404()
    {
        await Candidates.GivenAnonymizedCandidateAsync(2004);

        var response = await Api.AsCandidate(2004).GetProfileAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nie znaleziono"));
        Assert.That(problem.Detail, Is.EqualTo("Nie znaleziono profilu kandydata."));
    }

    [Test]
    public async Task Profile_of_unknown_candidate_returns_404()
    {
        var response = await Api.AsCandidate(9999).GetProfileAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Candidate_endpoints_return_401_without_demo_header()
    {
        var response = await Api.WithoutDemoUser().GetProfileAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Brak użytkownika demo"));
    }

    [TestCase("abc")]
    [TestCase("")]
    [TestCase("-2001")]
    public async Task Candidate_endpoints_return_401_for_non_numeric_demo_header(string candidateId)
    {
        var response = await Api.WithDemoHeader(candidateId).GetProfileAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Brak użytkownika demo"));
    }
}
