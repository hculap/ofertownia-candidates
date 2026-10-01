namespace Ofertownia.Candidates.Contracts;

public sealed record CandidateSummariesResponse
{
    public required IReadOnlyList<CandidateSummaryResponse> Items { get; init; }
}
