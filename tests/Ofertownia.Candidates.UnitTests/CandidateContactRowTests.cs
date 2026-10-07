namespace Ofertownia.Candidates.UnitTests;

public sealed class CandidateContactRowTests
{
    private static readonly DateTimeOffset AnonymizedAt = new(2026, 11, 5, 3, 0, 0, TimeSpan.Zero);

    [TestCase(true, false, "karolina.wieczorek@example.test")]
    [TestCase(false, false, null)]
    [TestCase(true, true, null)]
    [TestCase(false, true, null)]
    public void Email_is_visible_only_with_consent_and_not_anonymized(bool consentActive, bool anonymized, string? expected)
    {
        var row = new CandidateContactRow
        {
            CandidateId = 2001,
            Email = "karolina.wieczorek@example.test",
            ConsentActive = consentActive,
            AnonymizedAt = anonymized ? AnonymizedAt : null,
        };

        Assert.That(row.VisibleEmail, Is.EqualTo(expected));
    }
}
