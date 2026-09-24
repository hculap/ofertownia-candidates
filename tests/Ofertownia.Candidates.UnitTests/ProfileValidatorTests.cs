using Microsoft.Extensions.Logging.Abstractions;
using Ofertownia.Candidates.Consents;
using Ofertownia.Candidates.Contracts;
using Ofertownia.Candidates.Profiles;

namespace Ofertownia.Candidates.UnitTests;

public sealed class ProfileValidatorTests
{
    private readonly ProfileValidator _validator = new(NullLogger<ProfileValidator>.Instance);

    private static ProfileRequest ValidRequest() => new()
    {
        FirstName = "Karolina",
        LastName = "Wieczorek",
        Email = "karolina.wieczorek@example.test",
        Phone = "+48600100200",
        City = "Warszawa",
        Headline = "Programistka .NET",
        Experience = "6 lat doświadczenia jako programistka .NET.",
        Skills = ["C#", ".NET", "SQL"],
    };

    [Test]
    public void Valid_request_produces_profile_content()
    {
        var valid = _validator.TryValidate(ValidRequest(), out var content, out var errors);

        Assert.That(valid, Is.True);
        Assert.That(errors.IsEmpty, Is.True);
        Assert.That(content!.FirstName, Is.EqualTo("Karolina"));
        Assert.That(content.Phone, Is.EqualTo("+48600100200"));
        Assert.That(content.City, Is.EqualTo("Warszawa"));
        Assert.That(content.Skills, Is.EqualTo(new[] { "C#", ".NET", "SQL" }));
    }

    [TestCase("+48600100200")]
    [TestCase("600100200")]
    [TestCase("48600100200")]
    public void Valid_phone_is_accepted(string phone)
    {
        var valid = _validator.TryValidate(ValidRequest() with { Phone = phone }, out var content, out _);

        Assert.That(valid, Is.True);
        Assert.That(content!.Phone, Is.EqualTo(phone));
    }

    [TestCase(null)]
    [TestCase("")]
    public void Phone_is_optional(string? phone)
    {
        var valid = _validator.TryValidate(ValidRequest() with { Phone = phone }, out var content, out _);

        Assert.That(valid, Is.True);
        Assert.That(content!.Phone, Is.Null);
    }

    [TestCase("+48abc100200")]
    [TestCase("telefon")]
    public void Phone_with_letters_is_rejected(string phone)
    {
        AssertSingleError(ValidRequest() with { Phone = phone }, "phone", "Nieprawidłowy numer telefonu");
    }

    [TestCase("+4860010")]
    [TestCase("60010020")]
    public void Too_short_phone_is_rejected(string phone)
    {
        AssertSingleError(ValidRequest() with { Phone = phone }, "phone", "Nieprawidłowy numer telefonu");
    }

    [Test]
    public void Phone_longer_than_15_digits_is_rejected()
    {
        AssertSingleError(ValidRequest() with { Phone = "+4860010020012345" }, "phone", "Nieprawidłowy numer telefonu");
    }

    [Test]
    public void Missing_required_fields_are_reported()
    {
        var request = ValidRequest() with { FirstName = null, LastName = "", Email = null, City = null };

        var valid = _validator.TryValidate(request, out var content, out var errors);

        Assert.That(valid, Is.False);
        Assert.That(content, Is.Null);
        Assert.That(errors.ToDictionary(), Is.EqualTo(new Dictionary<string, string[]>
        {
            ["firstName"] = ["Imię jest wymagane."],
            ["lastName"] = ["Nazwisko jest wymagane."],
            ["email"] = ["Adres e-mail jest wymagany."],
            ["city"] = ["Miasto jest wymagane."],
        }));
    }

    [Test]
    public void Missing_city_is_reported_as_required()
    {
        AssertSingleError(ValidRequest() with { City = null }, "city", "Miasto jest wymagane.");
    }

    [Test]
    public void Optional_fields_can_be_left_out()
    {
        var request = ValidRequest() with { Phone = null, Headline = null, Experience = null, Skills = null };

        var valid = _validator.TryValidate(request, out var content, out _);

        Assert.That(valid, Is.True);
        Assert.That(content!.Skills, Is.Empty);
    }

    [Test]
    public void First_name_longer_than_60_characters_is_rejected()
    {
        AssertSingleError(ValidRequest() with { FirstName = new string('a', 61) }, "firstName",
            "Imię może mieć najwyżej 60 znaków.");
    }

    [Test]
    public void Email_longer_than_120_characters_is_rejected()
    {
        AssertSingleError(ValidRequest() with { Email = new string('a', 109) + "@example.test" }, "email",
            "Adres e-mail może mieć najwyżej 120 znaków.");
    }

    [Test]
    public void Headline_longer_than_120_characters_is_rejected()
    {
        AssertSingleError(ValidRequest() with { Headline = new string('a', 121) }, "headline",
            "Nagłówek profilu może mieć najwyżej 120 znaków.");
    }

    [Test]
    public void Experience_longer_than_4000_characters_is_rejected()
    {
        AssertSingleError(ValidRequest() with { Experience = new string('a', 4001) }, "experience",
            "Opis doświadczenia może mieć najwyżej 4000 znaków.");
    }

    [Test]
    public void Skill_longer_than_40_characters_is_rejected()
    {
        AssertSingleError(ValidRequest() with { Skills = ["C#", new string('a', 41)] }, "skills",
            "Umiejętność może mieć najwyżej 40 znaków.");
    }

    [Test]
    public void More_than_20_skills_are_rejected()
    {
        var skills = Enumerable.Range(1, 21).Select(i => $"Umiejętność {i}").ToArray();

        AssertSingleError(ValidRequest() with { Skills = skills }, "skills", "Można podać najwyżej 20 umiejętności.");
    }

    [Test]
    public void Consents_are_optional_and_passed_on()
    {
        var request = ValidRequest() with
        {
            Consents = [new ConsentRequest { Type = "future_recruitment", Granted = true }],
        };

        var valid = _validator.TryValidate(request, out var content, out _);

        Assert.That(valid, Is.True);
        Assert.That(content!.Consents, Is.EqualTo(new[] { new ConsentChange("future_recruitment", true) }));
    }

    [Test]
    public void Unknown_consent_type_is_rejected()
    {
        var request = ValidRequest() with { Consents = [new ConsentRequest { Type = "newsletter", Granted = true }] };

        AssertSingleError(request, "consents",
            "Nieznany rodzaj zgody. Dozwolone wartości: current_recruitment, future_recruitment.");
    }

    [Test]
    public void Repeated_consent_type_is_rejected()
    {
        var request = ValidRequest() with
        {
            Consents =
            [
                new ConsentRequest { Type = "current_recruitment", Granted = true },
                new ConsentRequest { Type = "current_recruitment", Granted = true },
            ],
        };

        AssertSingleError(request, "consents", "Każdy rodzaj zgody można podać tylko raz.");
    }

    [Test]
    public void Consent_without_value_is_rejected()
    {
        var request = ValidRequest() with { Consents = [new ConsentRequest { Type = "current_recruitment" }] };

        AssertSingleError(request, "consents", "Wartość zgody jest wymagana.");
    }

    private void AssertSingleError(ProfileRequest request, string field, string message)
    {
        var valid = _validator.TryValidate(request, out _, out var errors);

        Assert.That(valid, Is.False);
        Assert.That(errors.ToDictionary(), Is.EqualTo(new Dictionary<string, string[]> { [field] = [message] }));
    }
}
