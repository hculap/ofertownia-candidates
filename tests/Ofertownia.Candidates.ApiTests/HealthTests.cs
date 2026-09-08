using System.Net;
using Ofertownia.Candidates.ApiTests.Clients;
using Ofertownia.Candidates.ApiTests.Infrastructure;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.ApiTests;

public sealed class HealthTests : ApiTestBase
{
    [Test]
    [Category("Smoke")]
    public async Task Health_returns_ok_when_database_answers()
    {
        var response = await Api.GetHealthAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.ReadJsonAsync<HealthResponse>();
        Assert.That(body.Status, Is.EqualTo("ok"));
    }
}
