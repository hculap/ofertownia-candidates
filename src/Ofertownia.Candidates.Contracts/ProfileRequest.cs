namespace Ofertownia.Candidates.Contracts;

/// <summary>Body of saving the whole profile. Fields are nullable so that validation can report them.</summary>
public sealed record ProfileRequest
{
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? City { get; init; }
    public string? Headline { get; init; }
    public string? Experience { get; init; }
    public IReadOnlyList<string?>? Skills { get; init; }

    /// <summary>Optional consent changes saved together with the profile.</summary>
    public IReadOnlyList<ConsentRequest?>? Consents { get; init; }
}
