using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// Search for Agents: <c>/.well-known/search</c> returns markdown results, and pages advertise it
/// in their HTML meta tags and markdown front matter.
/// </summary>
[Trait("Category", "Smoke")]
public class SearchForAgentsTests : PlaywrightTestBase
{
    private const string SearchPath = "/.well-known/search";

    [Fact]
    public async Task Search_ReturnsMarkdownResults()
    {
        var response = await GetAsync($"{SearchPath}?q=kentico");

        Assert.Equal(200, response.Status);
        Assert.StartsWith("text/markdown", Header(response, "content-type"));
        Assert.Contains("application/json", Header(response, "accept-query"));

        var body = await response.TextAsync();
        Assert.StartsWith("# Search results for: \"kentico\"", body);
        Assert.Contains("## 1. [", body);
        Assert.Contains("/blog/", body);
    }

    [Fact]
    public async Task Search_WithoutQuery_ReturnsMarkdownError()
    {
        var response = await GetAsync(SearchPath);

        Assert.Equal(400, response.Status);
        Assert.StartsWith("text/markdown", Header(response, "content-type"));
        Assert.DoesNotContain("<html", await response.TextAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Search_OversizedQueryBody_ReturnsMarkdown413()
    {
        var response = await Context!.APIRequest.FetchAsync($"{BaseUrl}{SearchPath}", new APIRequestContextOptions
        {
            Method = "QUERY",
            Headers = new Dictionary<string, string> { ["Content-Type"] = "text/plain" },
            Data = new string('a', 9 * 1024),
            MaxRedirects = 0,
        });

        Assert.Equal(413, response.Status);
        Assert.StartsWith("text/markdown", Header(response, "content-type"));
        Assert.DoesNotContain("<html", await response.TextAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task HtmlPages_AdvertiseSearchEndpoint()
    {
        await Page!.GotoAsync($"{BaseUrl}/about");

        var endpoint = await Page.Locator("meta[name='agent:endpoint']").GetAttributeAsync("content");
        Assert.EndsWith($"{SearchPath}?q={{query}}", endpoint);
        Assert.Equal("GET", await Page.Locator("meta[name='agent:method']").GetAttributeAsync("content"));
    }

    [Fact]
    public async Task MarkdownPages_AdvertiseSearchEndpointInFrontMatter()
    {
        var response = await GetAsync("/about.md");

        var body = await response.TextAsync();
        Assert.Contains("\nagent:\n", body);
        Assert.Contains($"{SearchPath}?q={{query}}", body);
    }

    private Task<IAPIResponse> GetAsync(string path) =>
        Context!.APIRequest.GetAsync($"{BaseUrl}{path}", new APIRequestContextOptions { MaxRedirects = 0 });

    private static string Header(IAPIResponse response, string name) =>
        response.Headers.TryGetValue(name, out var value) ? value : string.Empty;
}
