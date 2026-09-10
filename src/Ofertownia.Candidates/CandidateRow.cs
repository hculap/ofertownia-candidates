namespace Ofertownia.Candidates;

public sealed record CandidateRow
{
    public int Id { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? City { get; init; }
    public string? Headline { get; init; }
    public string? Experience { get; init; }
    public required string[] Skills { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public DateTimeOffset LastActivityAt { get; init; }
    public DateTimeOffset? AnonymizedAt { get; init; }
}
