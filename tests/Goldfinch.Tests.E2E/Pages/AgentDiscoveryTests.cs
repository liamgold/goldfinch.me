using System.Linq;
using System.Text.Json;

using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// Agent discovery: HTML pages send Link headers to the API catalog and their markdown version,
/// and <c>/.well-known/api-catalog</c> returns an RFC 9727 linkset.
/// </summary>
[Trait("Category", "Smoke")]
public class AgentDiscoveryTests : PlaywrightTestBase
{
    private const string ApiCatalogPath = "/.well-known/api-catalog";

    [Fact]
    public async Task HomePage_LinksToApiCatalogAndMarkdown()
    {
        var link = Header(await RequestAsync("GET", "/"), "link");

        Assert.Contains($"<{ApiCatalogPath}>; rel=\"api-catalog\"", link);
        Assert.Contains("</index.md>; rel=\"alternate\"; type=\"text/markdown\"", link);
    }

    [Fact]
    public async Task HtmlPage_LinksToItsMarkdownVersion()
    {
        var link = Header(await RequestAsync("GET", "/about"), "link");

        Assert.Contains("</about.md>; rel=\"alternate\"; type=\"text/markdown\"", link);
    }

    [Fact]
    public async Task MarkdownPage_HasNoDiscoveryLinks()
    {
        var link = Header(await RequestAsync("GET", "/about.md"), "link");

        Assert.Contains("rel=\"canonical\"", link);
        Assert.DoesNotContain("api-catalog", link);
        Assert.DoesNotContain("rel=\"alternate\"", link);
    }

    [Fact]
    public async Task ApiCatalog_ReturnsLinksetListingSearch()
    {
        var response = await RequestAsync("GET", ApiCatalogPath);

        Assert.Equal(200, response.Status);
        Assert.StartsWith("application/linkset+json", Header(response, "content-type"));
        Assert.Contains("rfc9727", Header(response, "content-type"));

        using var json = JsonDocument.Parse(await response.TextAsync());
        var linkset = json.RootElement.GetProperty("linkset");
        Assert.Contains(linkset.EnumerateArray(), entry =>
            entry.TryGetProperty("item", out var items)
            && items.EnumerateArray().Any(item => item.GetProperty("href").GetString()!.EndsWith("/.well-known/search")));
    }

    [Fact]
    public async Task ApiCatalog_HeadSendsApiCatalogLink()
    {
        var response = await RequestAsync("HEAD", ApiCatalogPath);

        Assert.Equal(200, response.Status);
        Assert.Contains("rel=\"api-catalog\"", Header(response, "link"));
    }

    private Task<IAPIResponse> RequestAsync(string method, string path) =>
        Context!.APIRequest.FetchAsync($"{BaseUrl}{path}", new APIRequestContextOptions
        {
            Method = method,
            MaxRedirects = 0,
        });

    private static string Header(IAPIResponse response, string name) =>
        response.Headers.TryGetValue(name, out var value) ? value : string.Empty;
}
