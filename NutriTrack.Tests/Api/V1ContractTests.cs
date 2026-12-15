using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace NutriTrack.Tests.Api;

/// <summary>
/// Story 63, AC1: the API's only data contract is the single <c>/v1</c> route group, hosted in
/// memory so status, content type and the registered endpoint list can all be asserted.
/// </summary>
public class V1ContractTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    /// <summary>Routes allowed outside /v1. /healthz is reserved for Story #15 and does not exist yet.</summary>
    private static readonly string[] UnversionedAllowlist = ["/healthz"];

    // If the endpoint returned plain text, another status, or leaked an extra field (NFR2), this fails;
    // a body that merely contained "ok" somewhere would not pass, because the object is compared whole.
    [Fact]
    public async Task GetPing_V1Route_ReturnsOkJsonBody()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/v1/ping");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var properties = body.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString());
        Assert.Equal(new Dictionary<string, string?> { ["status"] = "ok", ["version"] = "v1" }, properties);
    }

    // Fails if the route is also mounted unversioned, under /api, or if the template root route returns.
    // It would still pass if /v1/ping itself were missing, which is why GetPing_V1Route_ReturnsOkJsonBody exists.
    [Theory]
    [InlineData("/ping")]
    [InlineData("/")]
    [InlineData("/api/ping")]
    [InlineData("/api/v1/ping")]
    public async Task GetPing_UnversionedRoute_ReturnsNotFound(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Fails if any route outside /v1 (other than /healthz) is registered. An empty endpoint list would
    // pass the prefix check vacuously, so reach (/v1/ping is seen) and contribution (non-empty) are
    // asserted too, and the allowlist is pinned so it cannot quietly grow.
    [Fact]
    public void Endpoints_AllRoutes_AreUnderV1OrAllowlisted()
    {
        // Creating a client builds and starts the app, which is when the routes are registered.
        using var client = factory.CreateClient();
        var dataSource = factory.Services.GetRequiredService<EndpointDataSource>();

        // RawText of a grouped route is the combined pattern; normalise the leading slash anyway so
        // a pattern written as "v1/x" cannot slip past the prefix check.
        var routes = dataSource.Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => "/" + (e.RoutePattern.RawText ?? string.Empty).TrimStart('/'))
            .ToList();

        var offending = routes
            .Where(r => !r.StartsWith("/v1/", StringComparison.Ordinal) && !UnversionedAllowlist.Contains(r))
            .ToList();

        Assert.NotEmpty(routes);
        Assert.Contains("/v1/ping", routes);
        Assert.Equal(["/healthz"], UnversionedAllowlist);
        Assert.True(offending.Count == 0, "Routes must sit under the /v1 group: " + string.Join(", ", offending));
    }
}
