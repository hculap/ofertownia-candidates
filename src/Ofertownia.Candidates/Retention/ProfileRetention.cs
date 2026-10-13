using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ofertownia.Candidates.Retention;

/// <summary>Anonymizes profiles of candidates who have been inactive for longer than the configured period.</summary>
public sealed class ProfileRetention(
    CandidatesRepository candidates,
    IOptions<RetentionOptions> options,
    TimeProvider time,
    ILogger<ProfileRetention> logger)
{
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var inactiveBefore = options.Value.InactiveBefore(now);

        var anonymized = await candidates.AnonymizeInactiveAsync(inactiveBefore, now, cancellationToken);

        logger.LogInformation("Retention run anonymized {Count} profiles inactive since before {InactiveBefore:O}",
            anonymized, inactiveBefore);
        return anonymized;
    }
}
