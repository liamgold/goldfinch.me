using System.Text.RegularExpressions;

using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// Rules from docs/design-handoff/accessibility.md that axe-core can't check:
/// page structure, the skip link, focus return and the drawer's focus trap.
/// </summary>
[Trait("Category", "Smoke")]
public class KeyboardAccessibilityTests : PlaywrightTestBase
{
    [Theory]
    [InlineData("/")]
    [InlineData("/blog")]
    [InlineData("/speaking")]
    [InlineData("/about")]
    public async Task Page_HasOneH1AndOneMain(string path)
    {
        await Page!.GotoAsync($"{BaseUrl}{path}");

        await Expect(Page.Locator("h1")).ToHaveCountAsync(1);
        await Expect(Page.Locator("main")).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task SkipLink_IsFirstTabStopAndMovesToMain()
    {
        await Page!.GotoAsync($"{BaseUrl}/blog");

        await Page.Keyboard.PressAsync("Tab");

        var skipLink = Page.Locator("a.skip-link");
        await Expect(skipLink).ToBeFocusedAsync();
        await Expect(skipLink).ToBeVisibleAsync();

        await Page.Keyboard.PressAsync("Enter");

        await Expect(Page).ToHaveURLAsync(new Regex("#main$"));
    }

    [Fact]
    public async Task CommandPalette_Escape_ReturnsFocusToOpener()
    {
        await Page!.GotoAsync($"{BaseUrl}/");
        var opener = Page.Locator("button.search-desktop");

        await opener.ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Dialog, new() { Name = "Command palette" })).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");

        await Expect(opener).ToBeFocusedAsync();
    }

    [Fact]
    public async Task MobileDrawer_Escape_ReturnsFocusToHamburger()
    {
        await Page!.SetViewportSizeAsync(390, 844);
        await Page.GotoAsync($"{BaseUrl}/");
        var hamburger = Page.Locator("button.menu-mobile");

        await hamburger.ClickAsync();
        await Expect(Page.Locator("#mobile-drawer")).ToHaveClassAsync(new Regex("is-open"));
        await Page.Keyboard.PressAsync("Escape");

        await Expect(hamburger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task MobileDrawer_TrapsFocusWhileOpen()
    {
        await Page!.SetViewportSizeAsync(390, 844);
        await Page.GotoAsync($"{BaseUrl}/");
        var drawer = Page.Locator("#mobile-drawer");

        await Page.Locator("button.menu-mobile").ClickAsync();
        await Expect(drawer).ToHaveClassAsync(new Regex("is-open"));

        // Shift+Tab from the first focusable element wraps to the last, and back again.
        await Page.Keyboard.PressAsync("Shift+Tab");
        Assert.True(await FocusIsInsideAsync(drawer), "Shift+Tab moved focus out of the open drawer.");

        await Page.Keyboard.PressAsync("Tab");
        Assert.True(await FocusIsInsideAsync(drawer), "Tab moved focus out of the open drawer.");
    }

    private static Task<bool> FocusIsInsideAsync(ILocator container) =>
        container.EvaluateAsync<bool>("el => el.contains(document.activeElement)");
}
