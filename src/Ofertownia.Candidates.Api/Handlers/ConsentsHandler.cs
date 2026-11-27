using Ofertownia.Candidates.Api.Http;
using Ofertownia.Candidates.Consents;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.Api.Handlers;

public sealed class ConsentsHandler(ConsentsRepository consents, TimeProvider time, ILogger<ConsentsHandler> logger)
{
    private const string CandidateNotFound = "Nie znaleziono kandydata.";
    private const string ProfileNotFound = "Nie znaleziono profilu kandydata.";

    public async Task<IResult> GetAsync(DemoCandidate candidate, CancellationToken cancellationToken)
    {
        var rows = await consents.ListForCandidateAsync(candidate.CandidateId, cancellationToken);
        return rows is null ? ApiProblems.NotFound(CandidateNotFound) : TypedResults.Ok(ToResponse(rows));
    }

    public async Task<IResult> UpdateAsync(
        DemoCandidate candidate, ConsentRequest request, CancellationToken cancellationToken)
    {
        if (!ConsentValidator.TryValidate(request, out var change, out var errors))
        {
            return ApiProblems.Validation(errors);
        }

        var result = await consents.ChangeAsync(candidate.CandidateId, change, time.GetUtcNow(), cancellationToken);
        if (result is null)
        {
            return ApiProblems.NotFound(ProfileNotFound);
        }

        if (result.Changed)
        {
            logger.LogInformation("Consent {ConsentType} of candidate {CandidateId} set to {Granted}",
                change.Type, candidate.CandidateId, change.Granted);
        }

        return TypedResults.Ok(ToResponse(result.Consents));
    }

    internal static ConsentListResponse ToResponse(IEnumerable<ConsentRow> rows) => new()
    {
        Items = ConsentRow.ForAllTypes(rows)
            .Select(row => new ConsentItem { Type = row.Type, Granted = row.Granted, ChangedAt = row.ChangedAt })
            .ToList(),
    };
}
