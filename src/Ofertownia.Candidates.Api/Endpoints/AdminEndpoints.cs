using Ofertownia.Candidates.Api.Handlers;

namespace Ofertownia.Candidates.Api.Endpoints;

/// <summary>Administrative operations in the internal network. No demo headers.</summary>
public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/admin/retention/run",
            (RetentionHandler handler, CancellationToken ct) => handler.RunAsync(ct));

        return app;
    }
}
