using Ofertownia.Candidates.Api.Handlers;
using Ofertownia.Candidates.Api.Http;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.Api.Endpoints;

public static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var profile = app.MapGroup("/candidate/profile").RequireDemoCandidate();

        profile.MapGet("",
            (DemoCandidate candidate, ProfileHandler handler, CancellationToken ct) =>
                handler.GetAsync(candidate, ct));

        profile.MapPut("",
            (ProfileRequest request, DemoCandidate candidate, ProfileHandler handler, CancellationToken ct) =>
                handler.UpdateAsync(candidate, request, ct));

        return app;
    }
}
