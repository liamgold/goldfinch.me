using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// Azure App Service probes (the /health check and the /robots933456.txt container warm-up probe)
/// must be answered by the early middleware in UseAppServiceProbes, before Kentico, the CSP
/// middleware and the error pages, because App Service calls them on an internal address with no
/// website channel. These tests can't reproduce that host through the CDN, but they catch the
/// regression that matters: the probes falling through to the normal pipeline.
/// </summary>
[Trait("Category", "Smoke")]
public class AppServiceProbeTests : PlaywrightTestBase
{
    [Fact]
    public async Task HealthCheck_ReturnsHealthyPlainText()
    {
        var response = await GetAsync("/health");

        Assert.Equal(200, response.Status);
        Assert.StartsWith("text/plain", Header(response, "content-type"));
        Assert.Equal("Healthy", await response.TextAsync());

        // A cached "Healthy" would hide a dead instance from the App Service health check.
        var cacheControl = Header(response, "cache-control");
        Assert.True(cacheControl.Contains("no-store") || cacheControl.Contains("no-cache"),
            $"Expected /health not to be cacheable, got Cache-Control: '{cacheControl}'");
    }

    [Fact]
    public async Task ContainerWarmupProbe_ReturnsEmpty404()
    {
        var response = await GetAsync("/robots933456.txt");

        Assert.Equal(404, response.Status);

        // An empty body proves the probe middleware answered. If it ran after the status code
        // pages, this would come back as the site's HTML 404 page instead.
        Assert.Equal(string.Empty, await response.TextAsync());
    }

    private Task<IAPIResponse> GetAsync(string path) =>
        Context!.APIRequest.GetAsync($"{BaseUrl}{path}", new APIRequestContextOptions { MaxRedirects = 0 });

    private static string Header(IAPIResponse response, string name) =>
        response.Headers.TryGetValue(name, out var value) ? value : string.Empty;
}
