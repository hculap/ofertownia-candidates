namespace Ofertownia.Candidates.Contracts;

public sealed record CandidateContactResponse
{
    public int CandidateId { get; init; }
    public string? Email { get; init; }
    public bool ConsentActive { get; init; }
}
