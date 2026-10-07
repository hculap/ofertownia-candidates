using Ofertownia.Candidates.Consents;

namespace Ofertownia.Candidates;

/// <summary>Contact data of a candidate together with the state of the current recruitment consent.</summary>
public sealed record CandidateContactRow
{
    public int CandidateId { get; init; }
    public string? Email { get; init; }
    public DateTimeOffset? AnonymizedAt { get; init; }

    /// <summary>Whether the <see cref="ConsentTypes.CurrentRecruitment"/> consent is granted.</summary>
    public bool ConsentActive { get; init; }

    /// <summary>The e-mail may be used only with the consent granted and for a profile that is not anonymized.</summary>
    public string? VisibleEmail => ConsentActive && AnonymizedAt is null ? Email : null;
}
