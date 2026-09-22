namespace Ofertownia.Candidates.Contracts;

/// <summary>Setting one consent. Fields are nullable so that validation can report them.</summary>
public sealed record ConsentRequest
{
    public string? Type { get; init; }
    public bool? Granted { get; init; }
}
