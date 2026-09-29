namespace Ofertownia.Candidates;

/// <summary>Short description of a candidate for other services.</summary>
public sealed record CandidateSummaryRow
{
    public const string AnonymizedDisplayName = "Kandydat zanonimizowany";

    public int Id { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public string? City { get; init; }
    public DateTimeOffset? AnonymizedAt { get; init; }

    public bool Anonymized => AnonymizedAt is not null;

    public string DisplayName => Anonymized ? AnonymizedDisplayName : $"{FirstName} {LastName}";

    public string? VisibleCity => Anonymized ? null : City;
}
