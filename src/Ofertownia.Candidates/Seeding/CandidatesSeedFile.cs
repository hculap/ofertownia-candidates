namespace Ofertownia.Candidates.Seeding;

/// <summary>Shape of <c>candidates-seed.json</c>. Timestamps are relative, see <see cref="SeedTime"/>.</summary>
public sealed record CandidatesSeedFile
{
    public int Format { get; init; }
    public required IReadOnlyList<CandidateSeed> Candidates { get; init; }

    /// <summary>Current state of consents.</summary>
    public required IReadOnlyList<ConsentSeed> Consents { get; init; }

    /// <summary>History of consent changes.</summary>
    public required IReadOnlyList<ConsentSeed> ConsentChanges { get; init; }
}

public sealed record CandidateSeed(
    int Id,
    string FirstName,
    string LastName,
    string? Email,
    string? Phone,
    string? City,
    string? Headline,
    string? Experience,
    IReadOnlyList<string> Skills,
    string CreatedAt,
    string LastActivityAt,
    string? AnonymizedAt);

public sealed record ConsentSeed(int CandidateId, string Type, bool Granted, string ChangedAt);
