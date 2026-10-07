using Ofertownia.Candidates.Api.Handlers;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.Api.Endpoints;

/// <summary>Endpoints for other services in the internal network. No demo headers.</summary>
public static class InternalEndpoints
{
    public static IEndpointRouteBuilder MapInternalEndpoints(this IEndpointRouteBuilder app)
    {
        var internalApi = app.MapGroup("/internal/candidates");

        internalApi.MapGet("/{id:int}/summary",
            (int id, InternalHandler handler, CancellationToken ct) => handler.GetSummaryAsync(id, ct));

        internalApi.MapPost("/summaries",
            (CandidateSummariesRequest request, InternalHandler handler, CancellationToken ct) =>
                handler.ListSummariesAsync(request, ct));

        internalApi.MapGet("/{id:int}/contact",
            (int id, InternalHandler handler, CancellationToken ct) => handler.GetContactAsync(id, ct));

        return app;
    }
}
