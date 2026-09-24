using Ofertownia.Candidates.Consents;

namespace Ofertownia.Candidates.Profiles;

/// <summary>Validated profile fields that the candidate can edit.</summary>
public sealed record ProfileContent(
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string City,
    string? Headline,
    string? Experience,
    string[] Skills,
    IReadOnlyList<ConsentChange> Consents);
