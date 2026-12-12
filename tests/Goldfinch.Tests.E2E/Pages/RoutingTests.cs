using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// URLs that outside links depend on: the legacy blog pagination redirect and the custom 404 page.
/// </summary>
[Trait("Category", "Smoke")]
public class RoutingTests : PlaywrightTestBase
{
    [Theory]
    [InlineData("/blog/2", "/blog?page=2")]
    [InlineData("/blog/1", "/blog")]
    public async Task LegacyPaginationUrl_RedirectsPermanently(string legacyPath, string expectedLocation)
    {
        var response = await Context!.APIRequest.GetAsync($"{BaseUrl}{legacyPath}",
            new APIRequestContextOptions { MaxRedirects = 0 });

        Assert.Equal(301, response.Status);
        Assert.EndsWith(expectedLocation, response.Headers["location"]);
    }

    [Fact]
    public async Task UnknownUrl_ShowsCustom404Page()
    {
        var response = await Page!.GotoAsync($"{BaseUrl}/this-page-does-not-exist");

        Assert.NotNull(response);
        Assert.Equal(404, response.Status);
        Assert.Contains("404", await Page.TitleAsync());

        // The site's own error page, inside the normal layout.
        await Expect(Page.Locator("h1.arcade__title")).ToBeVisibleAsync();
        await Expect(Page.Locator("header").First).ToBeVisibleAsync();
    }
}
