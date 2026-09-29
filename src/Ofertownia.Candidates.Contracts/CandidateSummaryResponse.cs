namespace Ofertownia.Candidates.Contracts;

public sealed record CandidateSummaryResponse
{
    public int Id { get; init; }
    public required string DisplayName { get; init; }
    public string? City { get; init; }
    public bool Anonymized { get; init; }
}
