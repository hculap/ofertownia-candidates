using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Ofertownia.Candidates.Consents;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.Profiles;

/// <summary>
/// Validates the profile sent by the candidate. Every rule reports its errors per field; a failed rule
/// is logged with the field and rule name only, never with the value.
/// </summary>
public sealed partial class ProfileValidator(ILogger<ProfileValidator> logger)
{
    public const int NameMaxLength = 60;
    public const int EmailMaxLength = 120;
    public const int CityMaxLength = 60;
    public const int HeadlineMaxLength = 120;
    public const int ExperienceMaxLength = 4000;
    public const int SkillMaxLength = 40;
    public const int MaxSkills = 20;

    public const string InvalidPhoneMessage = "Nieprawidłowy numer telefonu";

    private static readonly IReadOnlyList<ProfileRule> Rules =
    [
        new("Required", CheckRequired),
        new("MaxLength", CheckMaxLength),
        new("PhoneFormat", CheckPhoneFormat),
        new("Consents", CheckConsents),
    ];

    private static readonly string RuleNames = string.Join(", ", Rules.Select(rule => rule.Name));

    public bool TryValidate(
        ProfileRequest request,
        [NotNullWhen(true)] out ProfileContent? content,
        out ValidationErrors errors)
    {
        logger.LogDebug("rules loaded: {Rules}", RuleNames);

        errors = new ValidationErrors();
        foreach (var rule in Rules)
        {
            foreach (var error in rule.Check(request))
            {
                logger.LogWarning("Validation failed: field={Field} rule={Rule}", error.Field, rule.Name);
                errors.Add(error.Field, error.Message);
            }
        }

        content = errors.IsEmpty ? ToContent(request) : null;
        return content is not null;
    }

    private static IEnumerable<FieldError> CheckRequired(ProfileRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName))
        {
            yield return new FieldError("firstName", "Imię jest wymagane.");
        }

        if (string.IsNullOrWhiteSpace(request.LastName))
        {
            yield return new FieldError("lastName", "Nazwisko jest wymagane.");
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            yield return new FieldError("email", "Adres e-mail jest wymagany.");
        }

        if (string.IsNullOrWhiteSpace(request.City))
        {
            yield return new FieldError("city", "Miasto jest wymagane.");
        }
    }

    private static IEnumerable<FieldError> CheckMaxLength(ProfileRequest request)
    {
        if (request.FirstName?.Length > NameMaxLength)
        {
            yield return new FieldError("firstName", $"Imię może mieć najwyżej {NameMaxLength} znaków.");
        }

        if (request.LastName?.Length > NameMaxLength)
        {
            yield return new FieldError("lastName", $"Nazwisko może mieć najwyżej {NameMaxLength} znaków.");
        }

        if (request.Email?.Length > EmailMaxLength)
        {
            yield return new FieldError("email", $"Adres e-mail może mieć najwyżej {EmailMaxLength} znaków.");
        }

        if (request.City?.Length > CityMaxLength)
        {
            yield return new FieldError("city", $"Nazwa miasta może mieć najwyżej {CityMaxLength} znaków.");
        }

        if (request.Headline?.Length > HeadlineMaxLength)
        {
            yield return new FieldError("headline", $"Nagłówek profilu może mieć najwyżej {HeadlineMaxLength} znaków.");
        }

        if (request.Experience?.Length > ExperienceMaxLength)
        {
            yield return new FieldError("experience",
                $"Opis doświadczenia może mieć najwyżej {ExperienceMaxLength} znaków.");
        }

        var skills = request.Skills ?? [];
        if (skills.Count > MaxSkills)
        {
            yield return new FieldError("skills", $"Można podać najwyżej {MaxSkills} umiejętności.");
        }

        if (skills.Any(skill => skill?.Length > SkillMaxLength))
        {
            yield return new FieldError("skills", $"Umiejętność może mieć najwyżej {SkillMaxLength} znaków.");
        }
    }

    private static IEnumerable<FieldError> CheckPhoneFormat(ProfileRequest request)
    {
        if (!string.IsNullOrEmpty(request.Phone) && !PhonePattern().IsMatch(request.Phone))
        {
            yield return new FieldError("phone", InvalidPhoneMessage);
        }
    }

    private static IEnumerable<FieldError> CheckConsents(ProfileRequest request)
    {
        if (request.Consents is not { } consents)
        {
            yield break;
        }

        if (consents.Any(consent => !ConsentTypes.IsKnown(consent?.Type)))
        {
            yield return new FieldError("consents", ConsentTypes.UnknownMessage);
        }

        if (consents.Any(consent => consent is not null && consent.Granted is null))
        {
            yield return new FieldError("consents", ConsentValidator.GrantedRequiredMessage);
        }

        if (consents.Where(consent => consent?.Type is not null).GroupBy(consent => consent!.Type).Any(type => type.Count() > 1))
        {
            yield return new FieldError("consents", "Każdy rodzaj zgody można podać tylko raz.");
        }
    }

    private static ProfileContent ToContent(ProfileRequest request) => new(
        request.FirstName!,
        request.LastName!,
        request.Email!,
        string.IsNullOrEmpty(request.Phone) ? null : request.Phone,
        request.City!,
        request.Headline,
        request.Experience,
        (request.Skills ?? []).Where(skill => !string.IsNullOrWhiteSpace(skill)).Select(skill => skill!).ToArray(),
        (request.Consents ?? []).Select(consent => new ConsentChange(consent!.Type!, consent.Granted!.Value)).ToList());

    [GeneratedRegex(@"^\+?[0-9]{9,15}$")]
    private static partial Regex PhonePattern();

    private sealed record ProfileRule(string Name, Func<ProfileRequest, IEnumerable<FieldError>> Check);

    private sealed record FieldError(string Field, string Message);
}
