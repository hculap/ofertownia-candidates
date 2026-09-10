namespace Ofertownia.Candidates.Contracts;

public sealed record ProfileResponse
{
    public int Id { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? City { get; init; }
    public string? Headline { get; init; }
    public string? Experience { get; init; }
    public required IReadOnlyList<string> Skills { get; init; }
}
