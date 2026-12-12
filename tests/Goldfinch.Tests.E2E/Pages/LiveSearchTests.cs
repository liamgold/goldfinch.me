using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// The blog toolbar's live search dropdown.
/// </summary>
[Trait("Category", "Smoke")]
public class LiveSearchTests : PlaywrightTestBase
{
    private ILocator Input => Page!.Locator("[data-live-search]");

    private ILocator Results => Page!.Locator("[data-live-search-results]");

    [Fact]
    public async Task Typing_ShowsResultsDropdown()
    {
        await Page!.GotoAsync($"{BaseUrl}/blog");

        await Input.FillAsync("xperience");

        await Expect(Results).ToBeVisibleAsync();
        await Expect(Results.Locator("a.live-search-item[href^='/blog/']").First).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Escape_ClearsAndHidesResults()
    {
        await Page!.GotoAsync($"{BaseUrl}/blog");
        await Input.FillAsync("xperience");
        await Expect(Results.Locator("a.live-search-item").First).ToBeVisibleAsync();

        await Input.PressAsync("Escape");

        await Expect(Input).ToHaveValueAsync(string.Empty);
        await Expect(Results).ToBeHiddenAsync();
    }

    [Fact]
    public async Task ArrowDown_MovesFocusIntoResults()
    {
        await Page!.GotoAsync($"{BaseUrl}/blog");
        await Input.FillAsync("xperience");
        await Expect(Results.Locator("a.live-search-item").First).ToBeVisibleAsync();

        await Input.PressAsync("ArrowDown");

        await Expect(Results.Locator("a.live-search-item").First).ToBeFocusedAsync();
    }

    [Fact]
    public async Task ActiveTag_ScopesSearchRequests()
    {
        await Page!.GotoAsync($"{BaseUrl}/blog?tag=kentico");

        var request = await Page.RunAndWaitForRequestAsync(
            () => Input.FillAsync("xperience"),
            req => req.Url.Contains("/api/search"));

        Assert.Contains("tag=kentico", request.Url);
        await Expect(Results.Locator("a.live-search-item").First).ToBeVisibleAsync();
    }
}
