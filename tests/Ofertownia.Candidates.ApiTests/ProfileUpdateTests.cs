using System.Net;
using Microsoft.Extensions.Logging;
using Ofertownia.Candidates.ApiTests.Clients;
using Ofertownia.Candidates.ApiTests.Infrastructure;
using Ofertownia.Candidates.Consents;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.ApiTests;

public sealed class ProfileUpdateTests : ApiTestBase
{
    private static ProfileRequest NewProfile() => new()
    {
        FirstName = "Karolina",
        LastName = "Nowak",
        Email = "karolina.nowak@example.test",
        Phone = "600100200",
        City = "Gdańsk",
        Headline = "Starsza programistka .NET",
        Experience = "7 lat doświadczenia, w tym 3 lata w zespole płatności.",
        Skills = ["C#", "PostgreSQL", "Kubernetes"],
    };

    [Test]
    public async Task Update_saves_all_fields_and_returns_profile()
    {
        await Candidates.GivenCandidateAsync(2001);

        var response = await Api.UpdateProfileAsync(NewProfile());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var expected = new ProfileResponse
        {
            Id = 2001,
            FirstName = "Karolina",
            LastName = "Nowak",
            Email = "karolina.nowak@example.test",
            Phone = "600100200",
            City = "Gdańsk",
            Headline = "Starsza programistka .NET",
            Experience = "7 lat doświadczenia, w tym 3 lata w zespole płatności.",
            Skills = ["C#", "PostgreSQL", "Kubernetes"],
        };
        AssertProfile(await response.ReadJsonAsync<ProfileResponse>(), expected);
        AssertProfile(await (await Api.GetProfileAsync()).ReadJsonAsync<ProfileResponse>(), expected);
    }

    [Test]
    public async Task Update_marks_profile_as_changed_and_candidate_as_active_now()
    {
        await Candidates.GivenCandidateAsync(2001, lastActivityAt: Time.GetUtcNow().AddDays(-30));
        Time.Advance(TimeSpan.FromHours(2));

        await Api.UpdateProfileAsync(NewProfile());

        var row = await Candidates.CandidateAsync(2001);
        Assert.That(row.UpdatedAt, Is.EqualTo(Time.GetUtcNow()));
        Assert.That(row.LastActivityAt, Is.EqualTo(Time.GetUtcNow()));
    }

    [Test]
    public async Task Update_with_invalid_phone_returns_400_with_phone_message()
    {
        await Candidates.GivenCandidateAsync(2001);

        var response = await Api.UpdateProfileAsync(NewProfile() with { Phone = "+48abc100200" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nieprawidłowe dane"));
        Assert.That(problem.Errors, Is.EqualTo(new Dictionary<string, string[]>
        {
            ["phone"] = ["Nieprawidłowy numer telefonu"],
        }));
    }

    [Test]
    public async Task Update_without_required_fields_returns_400_and_keeps_profile()
    {
        await Candidates.GivenCandidateAsync(2001);

        var response = await Api.UpdateProfileAsync(new ProfileRequest());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Errors!.Keys, Is.EquivalentTo(new[] { "firstName", "lastName", "email", "city" }));
        Assert.That((await Candidates.CandidateAsync(2001)).LastName, Is.EqualTo("Wieczorek"));
    }

    [Test]
    public async Task Update_applies_consents_sent_with_profile()
    {
        await Candidates.GivenCandidateAsync(2001);
        await Candidates.GivenConsentAsync(2001, ConsentTypes.FutureRecruitment, granted: true);

        var response = await Api.UpdateProfileAsync(NewProfile() with
        {
            Consents =
            [
                new ConsentRequest { Type = "current_recruitment", Granted = true },
                new ConsentRequest { Type = "future_recruitment", Granted = false },
            ],
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var consents = await (await Api.GetConsentsAsync()).ReadJsonAsync<ConsentListResponse>();
        Assert.That(consents.Items, Is.EqualTo(new[]
        {
            new ConsentItem { Type = "current_recruitment", Granted = true, ChangedAt = Time.GetUtcNow() },
            new ConsentItem { Type = "future_recruitment", Granted = false, ChangedAt = Time.GetUtcNow() },
        }));
        Assert.That(await Candidates.ConsentChangesAsync(2001), Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Update_with_repeated_consent_type_returns_400_and_changes_nothing()
    {
        await Candidates.GivenCandidateAsync(2001);

        var response = await Api.UpdateProfileAsync(NewProfile() with
        {
            Consents =
            [
                new ConsentRequest { Type = "current_recruitment", Granted = true },
                new ConsentRequest { Type = "current_recruitment", Granted = false },
            ],
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Errors, Is.EqualTo(new Dictionary<string, string[]>
        {
            ["consents"] = ["Każdy rodzaj zgody można podać tylko raz."],
        }));
        Assert.That(await Candidates.ConsentChangesAsync(2001), Is.Empty);
        Assert.That((await Candidates.CandidateAsync(2001)).LastName, Is.EqualTo("Wieczorek"));
    }

    [Test]
    public async Task Update_logs_request_status_and_failed_rule_without_values()
    {
        await Candidates.GivenCandidateAsync(2001);

        await Api.UpdateProfileAsync(NewProfile() with { City = null });

        var started = Logs.Entries.Single(entry => entry.Message == "PUT /candidate/profile started");
        Assert.That(started.Category, Does.EndWith(".ProfileEndpoints"));
        Assert.That(started.Level, Is.EqualTo(LogLevel.Information));

        var messages = Logs.Entries.Select(entry => entry.Message).ToList();
        Assert.That(messages, Has.Some.StartsWith("PUT /candidate/profile finished status=400 elapsed="));
        Assert.That(messages, Has.Some.EqualTo("rules loaded: Required, MaxLength, PhoneFormat, Consents"));
        Assert.That(messages, Has.Some.EqualTo("Validation failed: field=city rule=Required"));
        Assert.That(messages, Has.None.Contains("karolina.nowak@example.test"));
        Assert.That(messages, Has.None.Contains("Nowak"));
    }

    [Test]
    public async Task Update_of_anonymized_profile_returns_404()
    {
        await Candidates.GivenAnonymizedCandidateAsync(2004);

        var response = await Api.AsCandidate(2004).UpdateProfileAsync(NewProfile());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await Candidates.CandidateAsync(2004)).FirstName, Is.EqualTo("Anonim"));
    }

    [Test]
    public async Task Update_without_demo_header_returns_401()
    {
        var response = await Api.WithoutDemoUser().UpdateProfileAsync(NewProfile());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>Records compare lists by reference, so skills are compared separately.</summary>
    private static void AssertProfile(ProfileResponse actual, ProfileResponse expected)
    {
        Assert.That(actual.Skills, Is.EqualTo(expected.Skills));
        Assert.That(actual with { Skills = expected.Skills }, Is.EqualTo(expected));
    }
}
