using System.Linq;

using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

[Trait("Category", "Smoke")]
public class HomePageTests : PlaywrightTestBase
{
    [Fact]
    public async Task HomePage_LoadsSuccessfully()
    {
        // Arrange & Act
        var response = await Page!.GotoAsync(BaseUrl);

        // Assert
        Assert.NotNull(response);
        Assert.True(response.Ok, $"Expected 200 status, got {response.Status}");
    }

    [Fact]
    public async Task HomePage_HasTitle()
    {
        // Arrange & Act
        await Page!.GotoAsync(BaseUrl);

        // Assert - Just verify a title exists, don't check specific text
        var title = await Page.TitleAsync();
        Assert.False(string.IsNullOrWhiteSpace(title), "Page should have a title");
    }

    [Fact]
    public async Task HomePage_DisplaysMainHeading()
    {
        // Arrange & Act
        await Page!.GotoAsync(BaseUrl);

        // Assert - Just verify h1 exists, don't check specific text
        var heading = Page.Locator("h1");
        await Expect(heading).ToBeVisibleAsync();
    }

    [Fact]
    public async Task HomePage_HasNavigation()
    {
        // Arrange & Act
        await Page!.GotoAsync(BaseUrl);

        // Assert - Check navigation exists with expected links (nav uses file-style labels: index.md, blog.md, etc.)
        var nav = Page.GetByRole(AriaRole.Navigation, new() { Name = "Primary" });
        await Expect(nav.GetByRole(AriaRole.Link, new() { Name = "index.md", Exact = true })).ToBeVisibleAsync();
        await Expect(nav.GetByRole(AriaRole.Link, new() { Name = "blog.md", Exact = true })).ToBeVisibleAsync();
        await Expect(nav.GetByRole(AriaRole.Link, new() { Name = "about.md", Exact = true })).ToBeVisibleAsync();
        await Expect(nav.GetByRole(AriaRole.Link, new() { Name = "speaking.md", Exact = true })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task HomePage_DisplaysBlogPosts()
    {
        // Arrange & Act
        await Page!.GotoAsync(BaseUrl);

        // Assert - Post cards are <a class="post-card"> elements, not <article> elements
        var articles = Page.Locator("a.post-card");
        var count = await articles.CountAsync();
        Assert.True(count > 0, "Home page should display at least one blog post");
    }

    [Fact]
    public async Task HomePage_NoConsoleErrors()
    {
        // Arrange
        var consoleErrors = new List<string>();
        Page!.Console += (_, msg) =>
        {
            if (msg.Type == "error")
            {
                var errorText = msg.Text;

                // Filter out known Cloudflare bot protection errors that occur when running tests from CI/CD
                // Cloudflare injects scripts when detecting automated traffic, which can cause CSP violations
                if (ShouldIgnoreError(errorText))
                {
                    return;
                }

                consoleErrors.Add(errorText);
            }
        };

        // Act
        await Page.GotoAsync(BaseUrl);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Assert
        Assert.Empty(consoleErrors);
    }

    private static bool ShouldIgnoreError(string errorText)
    {
        // Cloudflare domains that may appear in bot protection/analytics scripts
        var cloudflarePatterns = new[]
        {
            "static.cloudflareinsights.com",
            "challenges.cloudflare.com",
            "cloudflare.com/cdn-cgi",
            "static.cloudflare.com"
        };

        // CSP violations related to Cloudflare
        var cspPatterns = new[]
        {
            "Refused to load the script",
            "Content Security Policy"
        };

        // Check if error contains Cloudflare-related patterns
        var containsCloudflare = cloudflarePatterns.Any(pattern =>
            errorText.Contains(pattern, StringComparison.OrdinalIgnoreCase));

        // Check if error is a CSP violation
        var isCspViolation = cspPatterns.Any(pattern =>
            errorText.Contains(pattern, StringComparison.OrdinalIgnoreCase));

        // Ignore errors that are both CSP violations AND mention Cloudflare
        return containsCloudflare && isCspViolation;
    }
}
