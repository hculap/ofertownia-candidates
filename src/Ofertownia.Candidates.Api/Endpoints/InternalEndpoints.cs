using Ofertownia.Candidates.Api.Handlers;

namespace Ofertownia.Candidates.Api.Endpoints;

/// <summary>Endpoints for other services in the internal network. No demo headers.</summary>
public static class InternalEndpoints
{
    public static IEndpointRouteBuilder MapInternalEndpoints(this IEndpointRouteBuilder app)
    {
        var internalApi = app.MapGroup("/internal/candidates");

        internalApi.MapGet("/{id:int}/summary",
            (int id, InternalHandler handler, CancellationToken ct) => handler.GetSummaryAsync(id, ct));

        return app;
    }
}
