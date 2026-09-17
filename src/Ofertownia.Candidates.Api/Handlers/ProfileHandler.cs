using Ofertownia.Candidates.Api.Endpoints;
using Ofertownia.Candidates.Api.Http;
using Ofertownia.Candidates.Contracts;
using Ofertownia.Candidates.Profiles;

namespace Ofertownia.Candidates.Api.Handlers;

public sealed class ProfileHandler(
    CandidatesRepository candidates,
    ProfileValidator validator,
    TimeProvider time,
    ILoggerFactory loggerFactory,
    ILogger<ProfileHandler> logger)
{
    private const string ProfileNotFound = "Nie znaleziono profilu kandydata.";

    // Start and end of the request are logged under the category of the route mapping,
    // so the whole request can be followed with one category filter.
    private readonly ILogger _requestLogger = loggerFactory.CreateLogger(typeof(ProfileEndpoints));

    public async Task<IResult> GetAsync(DemoCandidate candidate, CancellationToken cancellationToken)
    {
        var row = await candidates.FindActiveAsync(candidate.CandidateId, cancellationToken);
        return row is null ? ApiProblems.NotFound(ProfileNotFound) : TypedResults.Ok(ToProfile(row));
    }

    public async Task<IResult> UpdateAsync(
        DemoCandidate candidate, ProfileRequest request, CancellationToken cancellationToken)
    {
        _requestLogger.LogInformation("PUT /candidate/profile started");
        var startedAt = time.GetTimestamp();
        var status = StatusCodes.Status500InternalServerError;
        try
        {
            var result = await SaveAsync(candidate, request, cancellationToken);
            status = result is IStatusCodeHttpResult { StatusCode: { } statusCode } ? statusCode : StatusCodes.Status200OK;
            return result;
        }
        finally
        {
            _requestLogger.LogInformation("PUT /candidate/profile finished status={Status} elapsed={Elapsed}ms",
                status, (long)time.GetElapsedTime(startedAt).TotalMilliseconds);
        }
    }

    private async Task<IResult> SaveAsync(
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
