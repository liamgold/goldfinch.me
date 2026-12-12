using System.Text.RegularExpressions;

using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// The ⌘K / Ctrl+K command palette: opening, searching, keyboard navigation and closing.
/// </summary>
[Trait("Category", "Smoke")]
public class CommandPaletteTests : PlaywrightTestBase
{
    private ILocator Dialog => Page!.GetByRole(AriaRole.Dialog, new() { Name = "Command palette" });

    private ILocator Options => Dialog.GetByRole(AriaRole.Option);

    [Fact]
    public async Task KeyboardShortcut_OpensPaletteWithFocusedInputAndDefaultPages()
    {
        await OpenWithShortcutAsync();

        await Expect(Dialog.Locator(".palette-input")).ToBeFocusedAsync();
        await Expect(Options).ToHaveCountAsync(4);
        await Expect(Options.First).ToContainTextAsync("Go to Home");
    }

    [Fact]
    public async Task HeaderSearchButton_OpensPalette()
    {
        await Page!.GotoAsync($"{BaseUrl}/");

        await Page.Locator("button.search-desktop").ClickAsync();

        await Expect(Dialog).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Typing_ShowsSearchResults()
    {
        await OpenWithShortcutAsync();

        await Dialog.Locator(".palette-input").FillAsync("kentico");

        // An exact tag match comes first, followed by posts.
        await Expect(Options.First).ToContainTextAsync("Kentico");
        await Expect(Dialog.Locator("a.palette-item[href^='/blog/']").First).ToBeVisibleAsync();
        await Expect(Dialog.Locator(".palette-count")).Not.ToHaveTextAsync("0 results");
    }

    [Fact]
    public async Task ArrowKeysAndEnter_NavigateToSelectedResult()
    {
        await OpenWithShortcutAsync();

        await Expect(Options.Nth(0)).ToHaveAttributeAsync("aria-selected", "true");

        await Page!.Keyboard.PressAsync("ArrowDown");
        await Expect(Options.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");

        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("ArrowUp");
        await Expect(Options.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");

        // The second default option is "Go to Blog".
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Page).ToHaveURLAsync(new Regex("/blog$"));
    }

    [Fact]
    public async Task Escape_ClosesPalette()
    {
        await OpenWithShortcutAsync();

        await Page!.Keyboard.PressAsync("Escape");

        await Expect(Dialog).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task BackdropClick_ClosesPalette()
    {
        await OpenWithShortcutAsync();

        await Page!.Mouse.ClickAsync(5, 5);

        await Expect(Dialog).ToHaveCountAsync(0);
    }

    private async Task OpenWithShortcutAsync()
    {
        await Page!.GotoAsync($"{BaseUrl}/");

        // The handler accepts Ctrl or ⌘, so Ctrl+K works on every platform.
        await Page.Keyboard.PressAsync("Control+K");

        await Expect(Dialog).ToBeVisibleAsync();
    }
}
