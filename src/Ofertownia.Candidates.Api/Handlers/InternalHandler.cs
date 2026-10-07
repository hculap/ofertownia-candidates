using Ofertownia.Candidates.Api.Http;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.Api.Handlers;

public sealed class InternalHandler(CandidatesRepository candidates)
{
    public const int MaxSummaryIds = 500;

    private const string CandidateNotFound = "Nie znaleziono kandydata.";

    public async Task<IResult> GetSummaryAsync(int id, CancellationToken cancellationToken)
    {
        var row = await candidates.FindSummaryAsync(id, cancellationToken);
        return row is null ? ApiProblems.NotFound(CandidateNotFound) : TypedResults.Ok(ToSummary(row));
    }

    public async Task<IResult> ListSummariesAsync(CandidateSummariesRequest request, CancellationToken cancellationToken)
    {
        if (request.Ids is null)
        {
            return ApiProblems.Validation(ValidationErrors.For("ids", "Lista identyfikatorów jest wymagana."));
        }

        if (request.Ids.Count > MaxSummaryIds)
        {
            return ApiProblems.Validation(ValidationErrors.For("ids",
                $"Można podać najwyżej {MaxSummaryIds} identyfikatorów."));
        }

        var rows = await candidates.ListSummariesAsync(request.Ids, cancellationToken);
        return TypedResults.Ok(new CandidateSummariesResponse { Items = rows.Select(ToSummary).ToList() });
    }

    public async Task<IResult> GetContactAsync(int id, CancellationToken cancellationToken)
    {
        var row = await candidates.FindContactAsync(id, cancellationToken);
        if (row is null)
        {
            return ApiProblems.NotFound(CandidateNotFound);
        }

        return TypedResults.Ok(new CandidateContactResponse
        {
            CandidateId = row.CandidateId,
            Email = row.VisibleEmail,
            ConsentActive = row.ConsentActive,
        });
    }

    private static CandidateSummaryResponse ToSummary(CandidateSummaryRow row) => new()
    {
        Id = row.Id,
        DisplayName = row.DisplayName,
        City = row.VisibleCity,
        Anonymized = row.Anonymized,
    };
}
