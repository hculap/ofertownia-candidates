using Ofertownia.Candidates.Api.Http;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.Api.Handlers;

public sealed class InternalHandler(CandidatesRepository candidates)
{
    private const string CandidateNotFound = "Nie znaleziono kandydata.";

    public async Task<IResult> GetSummaryAsync(int id, CancellationToken cancellationToken)
    {
        var row = await candidates.FindSummaryAsync(id, cancellationToken);
        return row is null ? ApiProblems.NotFound(CandidateNotFound) : TypedResults.Ok(ToSummary(row));
    }

    private static CandidateSummaryResponse ToSummary(CandidateSummaryRow row) => new()
    {
        Id = row.Id,
        DisplayName = row.DisplayName,
        City = row.VisibleCity,
        Anonymized = row.Anonymized,
    };
}
