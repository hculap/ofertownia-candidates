namespace Ofertownia.Candidates.Contracts;

public sealed record ConsentListResponse
{
    public required IReadOnlyList<ConsentItem> Items { get; init; }
}

public sealed record ConsentItem
{
    public required string Type { get; init; }
    public bool Granted { get; init; }
    public DateTimeOffset? ChangedAt { get; init; }
}
