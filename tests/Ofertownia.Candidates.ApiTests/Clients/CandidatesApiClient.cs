using System.Globalization;
using System.Net.Http.Json;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.ApiTests.Clients;

/// <summary>
/// Typed wrapper over the service HTTP API. Sends the candidate demo header
/// (by default candidate 2001) with every request.
/// </summary>
public sealed class CandidatesApiClient
{
    public const int DefaultCandidateId = 2001;

    private readonly HttpClient _http;
    private readonly string? _candidateId;

    public CandidatesApiClient(HttpClient http)
        : this(http, Format(DefaultCandidateId))
    {
    }

    private CandidatesApiClient(HttpClient http, string? candidateId)
    {
        _http = http;
        _candidateId = candidateId;
    }

    public CandidatesApiClient AsCandidate(int candidateId) => new(_http, Format(candidateId));

    public CandidatesApiClient WithDemoHeader(string candidateId) => new(_http, candidateId);

    public CandidatesApiClient WithoutDemoUser() => new(_http, null);

    public Task<HttpResponseMessage> GetAsync(string uri) => SendAsync(HttpMethod.Get, uri);

    public Task<HttpResponseMessage> GetHealthAsync() => SendAsync(HttpMethod.Get, "/health");

    public Task<HttpResponseMessage> GetProfileAsync() => SendAsync(HttpMethod.Get, "/candidate/profile");

    public Task<HttpResponseMessage> UpdateProfileAsync(ProfileRequest request) =>
        SendAsync(HttpMethod.Put, "/candidate/profile", request);

    public Task<HttpResponseMessage> GetConsentsAsync() => SendAsync(HttpMethod.Get, "/candidate/consents");

    public Task<HttpResponseMessage> UpdateConsentAsync(ConsentRequest request) =>
        SendAsync(HttpMethod.Put, "/candidate/consents", request);

    public Task<HttpResponseMessage> GetSummaryAsync(int id) => SendAsync(HttpMethod.Get, $"/internal/candidates/{id}/summary");

    public Task<HttpResponseMessage> ListSummariesAsync(IReadOnlyList<int>? ids) =>
        SendAsync(HttpMethod.Post, "/internal/candidates/summaries", new CandidateSummariesRequest { Ids = ids });

    public Task<HttpResponseMessage> GetContactAsync(int id) => SendAsync(HttpMethod.Get, $"/internal/candidates/{id}/contact");

    public Task<HttpResponseMessage> RunRetentionAsync() => SendAsync(HttpMethod.Post, "/admin/retention/run");

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string uri, object? body = null)
    {
        var request = new HttpRequestMessage(method, uri);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (_candidateId is not null)
        {
            request.Headers.Add("X-Demo-Candidate-Id", _candidateId);
        }

        return _http.SendAsync(request);
    }

    private static string Format(int id) => id.ToString(CultureInfo.InvariantCulture);
}
