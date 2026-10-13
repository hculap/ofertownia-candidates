namespace Ofertownia.Candidates.Retention;

public sealed class RetentionOptions
{
    public const string SectionName = "Retention";

    /// <summary>Profiles without any activity for longer than this many months are anonymized.</summary>
    public int InactiveMonths { get; init; } = 24;

    public DateTimeOffset InactiveBefore(DateTimeOffset now) =>
        InactiveMonths >= 1
            ? now.AddMonths(-InactiveMonths)
            : throw new InvalidOperationException($"Retention:InactiveMonths must be at least 1, got {InactiveMonths}.");
}
