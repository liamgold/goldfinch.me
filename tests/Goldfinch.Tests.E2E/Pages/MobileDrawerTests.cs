using System.Text.RegularExpressions;

using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// The mobile navigation drawer, at a phone-sized viewport.
/// </summary>
[Trait("Category", "Smoke")]
public class MobileDrawerTests : PlaywrightTestBase
{
    private ILocator Hamburger => Page!.Locator("button.menu-mobile");

    private ILocator Drawer => Page!.Locator("#mobile-drawer");

    [Fact]
    public async Task Hamburger_OpensDrawer()
    {
        await OpenDrawerAsync();

        await Expect(Hamburger).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(Drawer.Locator("a.mobile-drawer__link")).ToHaveCountAsync(4);
    }

    [Fact]
    public async Task Escape_ClosesDrawer()
    {
        await OpenDrawerAsync();

        await Page!.Keyboard.PressAsync("Escape");

        await Expect(Drawer).ToBeHiddenAsync();
        await Expect(Hamburger).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Fact]
    public async Task BackdropClick_ClosesDrawer()
    {
        await OpenDrawerAsync();

        // The panel slides in from the right, so the left edge is backdrop.
        await Page!.Mouse.ClickAsync(10, 400);

        await Expect(Drawer).ToBeHiddenAsync();
    }

    [Fact]
    public async Task CloseButton_ClosesDrawer()
    {
        await OpenDrawerAsync();

        await Drawer.GetByRole(AriaRole.Button, new() { Name = "Close menu" }).ClickAsync();

        await Expect(Drawer).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Link_NavigatesAndClosesDrawer()
    {
        await OpenDrawerAsync();

        await Drawer.Locator("a.mobile-drawer__link[href='/blog']").ClickAsync();

        await Expect(Page!).ToHaveURLAsync(new Regex("/blog$"));
        await Expect(Drawer).ToBeHiddenAsync();
    }

    private async Task OpenDrawerAsync()
    {
        await Page!.SetViewportSizeAsync(390, 844);
        await Page.GotoAsync($"{BaseUrl}/");

        await Hamburger.ClickAsync();

        await Expect(Drawer).ToBeVisibleAsync();
        await Expect(Drawer).ToHaveClassAsync(new Regex("is-open"));
    }
}
