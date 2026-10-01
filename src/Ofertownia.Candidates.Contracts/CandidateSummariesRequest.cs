namespace Ofertownia.Candidates.Contracts;

public sealed record CandidateSummariesRequest
{
    public IReadOnlyList<int>? Ids { get; init; }
}
