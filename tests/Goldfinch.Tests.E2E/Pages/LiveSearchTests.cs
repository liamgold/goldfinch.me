using System.Text.RegularExpressions;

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
    public async Task ArrowDown_HighlightsFirstResultAndKeepsFocusInInput()
    {
        await ShowResultsAsync();
        var first = Results.GetByRole(AriaRole.Option).First;

        await Input.PressAsync("ArrowDown");

        await Expect(Input).ToBeFocusedAsync();
        await Expect(first).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(Input).ToHaveAttributeAsync("aria-activedescendant", (await first.GetAttributeAsync("id"))!);
    }

    [Fact]
    public async Task ArrowUp_FromFirstResult_ReturnsToTypedText()
    {
        await ShowResultsAsync();

        await Input.PressAsync("ArrowDown");
        await Input.PressAsync("ArrowUp");

        await Expect(Input).Not.ToHaveAttributeAsync("aria-activedescendant", new Regex(".+"));
        await Expect(Results.Locator("[aria-selected='true']")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Enter_OpensHighlightedResult()
    {
        await ShowResultsAsync();
        var href = await Results.GetByRole(AriaRole.Option).First.GetAttributeAsync("href");

        await Input.PressAsync("ArrowDown");
        await Input.PressAsync("Enter");

        await Expect(Page!).ToHaveURLAsync(new Regex(Regex.Escape(href!) + "$"));
    }

    [Fact]
    public async Task Combobox_ReflectsWhetherResultsAreShown()
    {
        await Page!.GotoAsync($"{BaseUrl}/blog");
        await Expect(Input).ToHaveAttributeAsync("role", "combobox");
        await Expect(Input).ToHaveAttributeAsync("aria-expanded", "false");

        await Input.FillAsync("xperience");
        await Expect(Input).ToHaveAttributeAsync("aria-expanded", "true");

        await Input.PressAsync("Escape");
        await Expect(Input).ToHaveAttributeAsync("aria-expanded", "false");
    }

    private async Task ShowResultsAsync()
    {
        await Page!.GotoAsync($"{BaseUrl}/blog");
        await Input.FillAsync("xperience");
        await Expect(Results.GetByRole(AriaRole.Option).First).ToBeVisibleAsync();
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
