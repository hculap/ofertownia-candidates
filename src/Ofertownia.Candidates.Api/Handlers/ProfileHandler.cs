using Ofertownia.Candidates.Api.Http;
using Ofertownia.Candidates.Contracts;
using Ofertownia.Candidates.Profiles;

namespace Ofertownia.Candidates.Api.Handlers;

public sealed class ProfileHandler(
    CandidatesRepository candidates,
    ProfileValidator validator,
    TimeProvider time,
    ILogger<ProfileHandler> logger)
{
    private const string ProfileNotFound = "Nie znaleziono profilu kandydata.";

    public async Task<IResult> GetAsync(DemoCandidate candidate, CancellationToken cancellationToken)
    {
        var row = await candidates.FindActiveAsync(candidate.CandidateId, cancellationToken);
        return row is null ? ApiProblems.NotFound(ProfileNotFound) : TypedResults.Ok(ToProfile(row));
    }

    public async Task<IResult> UpdateAsync(
        DemoCandidate candidate, ProfileRequest request, CancellationToken cancellationToken)
    {
        if (!validator.TryValidate(request, out var content, out var errors))
        {
            return ApiProblems.Validation(errors);
        }

        var updated = await candidates.UpdateProfileAsync(
            candidate.CandidateId, content, time.GetUtcNow(), cancellationToken);
        if (updated is null)
        {
            return ApiProblems.NotFound(ProfileNotFound);
        }

        logger.LogInformation("Profile of candidate {CandidateId} updated", candidate.CandidateId);
        return TypedResults.Ok(ToProfile(updated));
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
