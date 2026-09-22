using Ofertownia.Candidates.Api.Handlers;
using Ofertownia.Candidates.Api.Http;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.Api.Endpoints;

public static class ConsentsEndpoints
{
    public static IEndpointRouteBuilder MapConsentsEndpoints(this IEndpointRouteBuilder app)
    {
        var consents = app.MapGroup("/candidate/consents").RequireDemoCandidate();

        consents.MapGet("",
            (DemoCandidate candidate, ConsentsHandler handler, CancellationToken ct) =>
                handler.GetAsync(candidate, ct));

        consents.MapPut("",
            (ConsentRequest request, DemoCandidate candidate, ConsentsHandler handler, CancellationToken ct) =>
                handler.UpdateAsync(candidate, request, ct));

        return app;
    }
}
