using Ofertownia.Candidates.Contracts;
using Ofertownia.Candidates.Retention;

namespace Ofertownia.Candidates.Api.Handlers;

public sealed class RetentionHandler(ProfileRetention retention)
{
    public async Task<IResult> RunAsync(CancellationToken cancellationToken)
    {
        var anonymized = await retention.RunAsync(cancellationToken);
        return TypedResults.Ok(new RetentionRunResponse { Anonymized = anonymized });
    }
}
