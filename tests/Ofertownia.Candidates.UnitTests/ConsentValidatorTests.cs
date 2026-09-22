using Ofertownia.Candidates.Consents;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.UnitTests;

public sealed class ConsentValidatorTests
{
    [TestCase("current_recruitment", true)]
    [TestCase("future_recruitment", false)]
    public void Known_type_with_value_is_valid(string type, bool granted)
    {
        var valid = ConsentValidator.TryValidate(new ConsentRequest { Type = type, Granted = granted }, out var change, out _);

        Assert.That(valid, Is.True);
        Assert.That(change, Is.EqualTo(new ConsentChange(type, granted)));
    }

    [TestCase("newsletter")]
    [TestCase("CURRENT_RECRUITMENT")]
    public void Unknown_type_is_rejected(string type)
    {
        var valid = ConsentValidator.TryValidate(new ConsentRequest { Type = type, Granted = true }, out _, out var errors);

        Assert.That(valid, Is.False);
        Assert.That(errors.ToDictionary(), Is.EqualTo(new Dictionary<string, string[]>
        {
            ["type"] = ["Nieznany rodzaj zgody. Dozwolone wartości: current_recruitment, future_recruitment."],
        }));
    }

    [Test]
    public void Missing_type_and_value_are_reported()
    {
        var valid = ConsentValidator.TryValidate(new ConsentRequest(), out var change, out var errors);

        Assert.That(valid, Is.False);
        Assert.That(change, Is.Null);
        Assert.That(errors.ToDictionary(), Is.EqualTo(new Dictionary<string, string[]>
        {
            ["type"] = ["Rodzaj zgody jest wymagany."],
            ["granted"] = ["Wartość zgody jest wymagana."],
        }));
    }
}
