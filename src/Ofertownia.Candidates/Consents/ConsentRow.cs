namespace Ofertownia.Candidates.Consents;

public sealed record ConsentRow
{
    public required string Type { get; init; }
    public bool Granted { get; init; }
    public DateTimeOffset? ChangedAt { get; init; }

    /// <summary>
    /// Current state of every consent type, in the order of <see cref="ConsentTypes.All"/>.
    /// A type the candidate never set is not granted and has no change time.
    /// </summary>
    public static IReadOnlyList<ConsentRow> ForAllTypes(IEnumerable<ConsentRow> saved)
    {
        var byType = saved.ToDictionary(row => row.Type);
        return ConsentTypes.All
            .Select(type => byType.GetValueOrDefault(type) ?? new ConsentRow { Type = type, Granted = false })
            .ToList();
    }
}
