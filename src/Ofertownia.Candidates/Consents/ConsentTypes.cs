namespace Ofertownia.Candidates.Consents;

/// <summary>
/// Consent to take part in the recruitment the candidate applies to, and in future recruitments.
/// </summary>
public static class ConsentTypes
{
    public const string CurrentRecruitment = "current_recruitment";
    public const string FutureRecruitment = "future_recruitment";

    public static readonly IReadOnlyList<string> All = [CurrentRecruitment, FutureRecruitment];

    public static bool IsKnown(string? type) => type is not null && All.Contains(type);

    public static string UnknownMessage => $"Nieznany rodzaj zgody. Dozwolone wartości: {string.Join(", ", All)}.";
}
