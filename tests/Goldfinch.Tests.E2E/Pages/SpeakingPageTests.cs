using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

[Trait("Category", "Smoke")]
public class SpeakingPageTests : PlaywrightTestBase
{
    [Fact]
    public async Task SpeakingPage_LoadsSuccessfully()
    {
        // Arrange & Act
        var response = await Page!.GotoAsync($"{BaseUrl}/public-speaking");

        // Assert
        Assert.NotNull(response);
        Assert.True(response.Ok, $"Expected 200 status, got {response.Status}");
    }

    [Fact]
    public async Task SpeakingPage_DisplaysPageTitle()
    {
        // Arrange & Act
        await Page!.GotoAsync($"{BaseUrl}/public-speaking");

        // Assert
        var heading = Page.GetByRole(AriaRole.Heading, new() { Name = "Talks & webinars" });
        await Expect(heading).ToBeVisibleAsync();
    }

    [Fact]
    public async Task SpeakingPage_DisplaysSpeakingEngagements()
    {
        // Arrange & Act
        await Page!.GotoAsync($"{BaseUrl}/public-speaking");

        // The first stat is "talks given". A database without talks (such as a fresh local copy)
        // can't show any, so skip rather than fail.
        var talksGiven = int.Parse(await Page.Locator(".speaking-stats__value").First.InnerTextAsync());
        Assert.SkipWhen(talksGiven == 0, "No speaking engagements in this environment's data.");

        // Assert: one card per talk. Talks with a recording render as links, the rest as articles.
        await Expect(Page.Locator(".talk-card")).ToHaveCountAsync(talksGiven);
    }
}
