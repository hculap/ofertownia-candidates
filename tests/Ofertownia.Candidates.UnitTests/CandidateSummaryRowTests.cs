namespace Ofertownia.Candidates.UnitTests;

public sealed class CandidateSummaryRowTests
{
    [Test]
    public void Display_name_is_first_and_last_name()
    {
        var row = new CandidateSummaryRow { Id = 2001, FirstName = "Karolina", LastName = "Wieczorek", City = "Warszawa" };

        Assert.That(row.DisplayName, Is.EqualTo("Karolina Wieczorek"));
        Assert.That(row.VisibleCity, Is.EqualTo("Warszawa"));
        Assert.That(row.Anonymized, Is.False);
    }

    [Test]
    public void Anonymized_candidate_has_fixed_name_and_no_city()
    {
        var row = new CandidateSummaryRow
        {
            Id = 2004,
            FirstName = "Anonim",
            LastName = "",
            City = "Warszawa",
            AnonymizedAt = new DateTimeOffset(2026, 11, 5, 3, 0, 0, TimeSpan.Zero),
        };

        Assert.That(row.DisplayName, Is.EqualTo("Kandydat zanonimizowany"));
        Assert.That(row.VisibleCity, Is.Null);
        Assert.That(row.Anonymized, Is.True);
    }
}
