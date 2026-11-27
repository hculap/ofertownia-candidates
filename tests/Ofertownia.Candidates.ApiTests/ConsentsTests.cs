using System.Net;
using Ofertownia.Candidates.ApiTests.Clients;
using Ofertownia.Candidates.ApiTests.Infrastructure;
using Ofertownia.Candidates.Consents;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.ApiTests;

public sealed class ConsentsTests : ApiTestBase
{
    [Test]
    public async Task Consents_never_set_are_returned_as_not_granted()
    {
        await Candidates.GivenCandidateAsync(2001);

        var response = await Api.GetConsentsAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var consents = await response.ReadJsonAsync<ConsentListResponse>();
        Assert.That(consents.Items, Is.EqualTo(new[]
        {
            new ConsentItem { Type = "current_recruitment", Granted = false, ChangedAt = null },
            new ConsentItem { Type = "future_recruitment", Granted = false, ChangedAt = null },
        }));
    }

    [Test]
    public async Task Consents_return_current_state_of_both_types()
    {
        var changedAt = Time.GetUtcNow().AddDays(-3);
        await Candidates.GivenCandidateAsync(2001);
        await Candidates.GivenConsentAsync(2001, ConsentTypes.FutureRecruitment, granted: true, changedAt);

        var consents = await (await Api.GetConsentsAsync()).ReadJsonAsync<ConsentListResponse>();

        Assert.That(consents.Items, Is.EqualTo(new[]
        {
            new ConsentItem { Type = "current_recruitment", Granted = false, ChangedAt = null },
            new ConsentItem { Type = "future_recruitment", Granted = true, ChangedAt = changedAt },
        }));
    }

    [Test]
    public async Task Granting_consent_saves_state_history_and_activity()
    {
        await Candidates.GivenCandidateAsync(2001, lastActivityAt: Time.GetUtcNow().AddDays(-10));

        var response = await Api.UpdateConsentAsync(new ConsentRequest { Type = "current_recruitment", Granted = true });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var consents = await response.ReadJsonAsync<ConsentListResponse>();
        Assert.That(consents.Items[0], Is.EqualTo(
            new ConsentItem { Type = "current_recruitment", Granted = true, ChangedAt = Time.GetUtcNow() }));
        Assert.That(await Candidates.ConsentChangesAsync(2001), Is.EqualTo(new[]
        {
            new ConsentRow { Type = "current_recruitment", Granted = true, ChangedAt = Time.GetUtcNow() },
        }));
        Assert.That((await Candidates.CandidateAsync(2001)).LastActivityAt, Is.EqualTo(Time.GetUtcNow()));
    }

    [Test]
    public async Task Withdrawing_consent_records_the_change()
    {
        await Candidates.GivenCandidateAsync(2001);
        await Candidates.GivenConsentAsync(2001, ConsentTypes.CurrentRecruitment, granted: true);

        var response = await Api.UpdateConsentAsync(new ConsentRequest { Type = "current_recruitment", Granted = false });

        var consents = await response.ReadJsonAsync<ConsentListResponse>();
        Assert.That(consents.Items[0].Granted, Is.False);
        Assert.That(consents.Items[0].ChangedAt, Is.EqualTo(Time.GetUtcNow()));
        Assert.That((await Candidates.ConsentChangesAsync(2001)).Single().Granted, Is.False);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Sending_current_value_changes_nothing(bool granted)
    {
        var lastActivityAt = Time.GetUtcNow().AddDays(-10);
        var changedAt = Time.GetUtcNow().AddDays(-20);
        await Candidates.GivenCandidateAsync(2001, lastActivityAt: lastActivityAt);
        if (granted)
        {
            await Candidates.GivenConsentAsync(2001, ConsentTypes.FutureRecruitment, granted: true, changedAt);
        }

        var response = await Api.UpdateConsentAsync(new ConsentRequest { Type = "future_recruitment", Granted = granted });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var consents = await response.ReadJsonAsync<ConsentListResponse>();
        Assert.That(consents.Items[1].ChangedAt, Is.EqualTo(granted ? changedAt : null));
        Assert.That(await Candidates.ConsentChangesAsync(2001), Is.Empty);
        Assert.That((await Candidates.CandidateAsync(2001)).LastActivityAt, Is.EqualTo(lastActivityAt));
    }

    [Test]
    public async Task Unknown_consent_type_returns_400()
    {
        await Candidates.GivenCandidateAsync(2001);

        var response = await Api.UpdateConsentAsync(new ConsentRequest { Type = "newsletter", Granted = true });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nieprawidłowe dane"));
        Assert.That(problem.Errors!.Keys, Is.EquivalentTo(new[] { "type" }));
    }

    [Test]
    public async Task Consents_of_anonymized_profile_return_saved_state()
    {
        var changedAt = Time.GetUtcNow().AddDays(-40);
        await Candidates.GivenAnonymizedCandidateAsync(2004);
        await Candidates.GivenConsentAsync(2004, ConsentTypes.CurrentRecruitment, granted: true, changedAt);

        var response = await Api.AsCandidate(2004).GetConsentsAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var consents = await response.ReadJsonAsync<ConsentListResponse>();
        Assert.That(consents.Items[0], Is.EqualTo(
            new ConsentItem { Type = "current_recruitment", Granted = true, ChangedAt = changedAt }));
    }

    [Test]
    public async Task Changing_consent_of_anonymized_profile_returns_404()
    {
        await Candidates.GivenAnonymizedCandidateAsync(2004);

        var response = await Api.AsCandidate(2004)
            .UpdateConsentAsync(new ConsentRequest { Type = "current_recruitment", Granted = true });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await Candidates.ConsentChangesAsync(2004), Is.Empty);
    }

    [Test]
    public async Task Consents_of_unknown_candidate_return_404()
    {
        var get = await Api.AsCandidate(9999).GetConsentsAsync();
        var put = await Api.AsCandidate(9999)
            .UpdateConsentAsync(new ConsentRequest { Type = "current_recruitment", Granted = true });

        Assert.That(get.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(put.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Consents_without_demo_header_return_401()
    {
        var response = await Api.WithoutDemoUser().GetConsentsAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}
