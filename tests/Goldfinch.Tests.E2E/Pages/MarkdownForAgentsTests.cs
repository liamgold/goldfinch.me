using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// Markdown for Agents: pages come back as markdown for Accept: text/markdown or a .md URL,
/// while browsers keep getting HTML. Runs after each deploy, so it also catches the CDN
/// caching or rewriting the markdown responses.
/// </summary>
[Trait("Category", "Smoke")]
public class MarkdownForAgentsTests : PlaywrightTestBase
{
    // A long-standing post that is unlikely to be renamed.
    private const string PostPath = "/blog/creating-a-custom-module-in-xperience-by-kentico";

    [Fact]
    public async Task AcceptHeader_ReturnsMarkdown()
    {
        var response = await GetAsync("/", "text/markdown");

        Assert.Equal(200, response.Status);
        Assert.StartsWith("text/markdown", Header(response, "content-type"));
        Assert.Contains("accept", Header(response, "vary").ToLowerInvariant());
        Assert.True(int.TryParse(Header(response, "x-markdown-tokens"), out var tokens) && tokens > 0,
            "Expected a positive x-markdown-tokens header");

        var body = await response.TextAsync();
        Assert.StartsWith("---", body);
        Assert.Contains("title:", body);
        Assert.DoesNotContain("<html", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MdUrl_ReturnsMarkdownWithCanonicalLink()
    {
        var response = await GetAsync($"{PostPath}.md");

        Assert.Equal(200, response.Status);
        Assert.StartsWith("text/markdown", Header(response, "content-type"));
        Assert.Contains($"{PostPath}>; rel=\"canonical\"", Header(response, "link"));

        var body = await response.TextAsync();
        Assert.Contains("# Creating a Custom Module in Xperience by Kentico", body);
    }

    [Fact]
    public async Task BrowserAcceptHeader_StillReturnsHtml()
    {
        // Guards against a cache serving the markdown version to browsers.
        var response = await GetAsync("/", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");

        Assert.Equal(200, response.Status);
        Assert.StartsWith("text/html", Header(response, "content-type"));
        Assert.Contains("<html", await response.TextAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RobotsTxt_DeclaresContentSignals()
    {
        var response = await GetAsync("/robots.txt");

        Assert.Equal(200, response.Status);
        Assert.Contains("Content-Signal: search=yes, ai-input=yes, ai-train=yes", await response.TextAsync());
    }

    private Task<IAPIResponse> GetAsync(string path, string? accept = null)
    {
        var options = new APIRequestContextOptions { MaxRedirects = 0 };
        if (accept is not null)
        {
            options.Headers = new Dictionary<string, string> { ["Accept"] = accept };
        }

        return Context!.APIRequest.GetAsync($"{BaseUrl}{path}", options);
    }

    private static string Header(IAPIResponse response, string name) =>
        response.Headers.TryGetValue(name, out var value) ? value : string.Empty;
}
