using Ofertownia.Candidates.Api.Http;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.Api.Handlers;

public sealed class ProfileHandler(CandidatesRepository candidates)
{
    private const string ProfileNotFound = "Nie znaleziono profilu kandydata.";

    public async Task<IResult> GetAsync(DemoCandidate candidate, CancellationToken cancellationToken)
    {
        var row = await candidates.FindActiveAsync(candidate.CandidateId, cancellationToken);
        return row is null ? ApiProblems.NotFound(ProfileNotFound) : TypedResults.Ok(ToProfile(row));
    }

    private static ProfileResponse ToProfile(CandidateRow row) => new()
    {
        Id = row.Id,
        FirstName = row.FirstName,
        LastName = row.LastName,
        Email = row.Email,
        Phone = row.Phone,
        City = row.City,
        Headline = row.Headline,
        Experience = row.Experience,
        Skills = row.Skills,
    };
}
