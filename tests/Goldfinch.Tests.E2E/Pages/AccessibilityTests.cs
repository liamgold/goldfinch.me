using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// Automated WCAG 2.2 AA checks with axe-core, on every page template and in interactive states.
/// See docs/design-handoff/accessibility.md for the target.
/// </summary>
/// <remarks>
/// Only critical and serious violations fail a test. Moderate and minor ones are written to the
/// test output, so they stay visible without failing the post-deploy run.
/// Modals and dropdowns are scanned on their own. The page behind them is covered by its route
/// test, and scanning it under a modal backdrop reports false contrast failures.
/// </remarks>
[Trait("Category", "Smoke")]
public class AccessibilityTests : PlaywrightTestBase
{
    private static readonly AxeRunOptions Wcag22AA = new()
    {
        RunOnly = new RunOnlyOptions
        {
            Type = "tag",
            Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"],
        },

        // Every iframe is a third-party embed (YouTube), whose markup changes outside our control.
        // The iframe element itself, including its title, is still checked.
        Iframes = false,
    };

    private static readonly string[] FailingImpacts = ["critical", "serious"];

    // MiniProfiler's overlay only appears in local development. It isn't part of the site.
    private static readonly AxeRunContext ExcludeDevTools = new()
    {
        Exclude = [new AxeSelector(".mp-results")],
    };

    // One URL per page template, plus the blog listing states that render different markup.
    public static readonly TheoryData<string> Pages =
    [
        "/",                            // Home page
        "/about",                       // Inner page
        "/speaking",                    // Public speaking page
        "/this-page-does-not-exist",    // Error page (404)
        "/blog",                        // Blog listing
        "/blog?tag=kentico",            //   …filtered by tag
        "/blog?page=2",                 //   …second page
        "/blog?q=xperience",            //   …server-side search
        "/blog?q=zzqxnoresults",        //   …empty state
        "/blog?tag=no-such-tag",        //   …unknown tag banner
    ];

    // Posts that cover every widget between them. Update a slug if its post is renamed.
    public static readonly TheoryData<string> PinnedPosts =
    [
        "/blog/creating-a-custom-module-in-xperience-by-kentico",   // Code block, video, image
        "/blog/guest-appearance-on-ask-the-experts",                // YouTube video
    ];

    // Posts with a name too long for one line on a phone.
    public static readonly TheoryData<string> PostsWithLongNames =
    [
        "/blog/setting-up-azure-key-vault-in-kentico-xperience-13",
    ];

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Page_HasNoSeriousViolations(string path)
    {
        await GotoAsync($"{BaseUrl}{path}");

        await AssertNoSeriousViolationsAsync(() => Page!.RunAxe(ExcludeDevTools, Wcag22AA));
    }

    // At phone width the site shows different controls (hamburger, mobile search and Ask
    // buttons) and hides others, and axe only checks what's rendered.
    [Theory]
    [MemberData(nameof(Pages))]
    [MemberData(nameof(PinnedPosts))]
    public async Task Page_AtPhoneWidth_HasNoSeriousViolations(string path)
    {
        await Page!.SetViewportSizeAsync(390, 844);
        await GotoAsync($"{BaseUrl}{path}");

        await AssertNoSeriousViolationsAsync(() => Page!.RunAxe(ExcludeDevTools, Wcag22AA));
    }

    // WCAG 1.4.10 Reflow: at 320px wide, content mustn't need sideways scrolling.
    // Code blocks scroll inside their own region, so they don't count.
    [Theory]
    [MemberData(nameof(Pages))]
    [MemberData(nameof(PinnedPosts))]
    [MemberData(nameof(PostsWithLongNames))]
    public async Task Page_At320px_FitsTheScreen(string path)
    {
        await Page!.SetViewportSizeAsync(320, 640);
        await GotoAsync($"{BaseUrl}{path}");

        // Measure the body, not the root element. The CSS hides sideways overflow on phones, so the
        // root always reports that it fits, even when content is cut off.
        var widths = await Page!.EvaluateAsync<int[]>(
            "() => [document.body.scrollWidth, document.documentElement.clientWidth]");

        Assert.True(
            widths[0] <= widths[1],
            $"{path} is {widths[0]}px wide at a {widths[1]}px viewport, so its right edge is cut off.");
    }

    private const string LatestPost = "latest";

    [Theory]
    [MemberData(nameof(PinnedPosts))]
    [InlineData(LatestPost)]    // Newest post, for new content
    public async Task BlogPost_HasNoSeriousViolations(string path)
    {
        if (path == LatestPost)
        {
            await GotoAsync($"{BaseUrl}/blog");
            var latest = await Page!.Locator("a.post-card").First.GetAttributeAsync("href");
            Assert.NotNull(latest);
            path = latest;
        }

        var response = await GotoAsync($"{BaseUrl}{path}");
        Assert.True(response?.Ok, $"{path} returned {response?.Status}. Has the post been renamed?");

        await AssertNoSeriousViolationsAsync(() => Page!.RunAxe(ExcludeDevTools, Wcag22AA));
    }

    [Fact]
    public async Task CommandPalette_Open_HasNoSeriousViolations()
    {
        await GotoAsync($"{BaseUrl}/");
        await Page!.Keyboard.PressAsync("Control+K");

        var dialog = Page!.GetByRole(AriaRole.Dialog, new() { Name = "Command palette" });
        await Expect(dialog.GetByRole(AriaRole.Option).First).ToBeVisibleAsync();

        await AssertNoSeriousViolationsAsync(() => dialog.RunAxe(Wcag22AA));
    }

    [Fact]
    public async Task CommandPalette_WithResults_HasNoSeriousViolations()
    {
        await GotoAsync($"{BaseUrl}/");
        await Page!.Keyboard.PressAsync("Control+K");

        var dialog = Page!.GetByRole(AriaRole.Dialog, new() { Name = "Command palette" });
        await dialog.Locator(".palette-input").FillAsync("kentico");
        await Expect(dialog.Locator("a.palette-item[href^='/blog/']").First).ToBeVisibleAsync();

        await AssertNoSeriousViolationsAsync(() => dialog.RunAxe(Wcag22AA));
    }

    [Fact]
    public async Task CommandPalette_NoResults_HasNoSeriousViolations()
    {
        await GotoAsync($"{BaseUrl}/");
        await Page!.Keyboard.PressAsync("Control+K");

        var dialog = Page!.GetByRole(AriaRole.Dialog, new() { Name = "Command palette" });
        await dialog.Locator(".palette-input").FillAsync("zzqxnoresults");
        await Expect(dialog.GetByRole(AriaRole.Status)).ToHaveTextAsync("> no results");

        await AssertNoSeriousViolationsAsync(() => dialog.RunAxe(Wcag22AA));
    }

    [Fact]
    public async Task MobileDrawer_Open_HasNoSeriousViolations()
    {
        await Page!.SetViewportSizeAsync(390, 844);
        await GotoAsync($"{BaseUrl}/");
        await Page!.Locator("button.menu-mobile").ClickAsync();

        var drawer = Page!.Locator("#mobile-drawer");
        await Expect(drawer).ToHaveClassAsync(new Regex("is-open"));

        await AssertNoSeriousViolationsAsync(() => drawer.RunAxe(Wcag22AA));
    }

    [Fact]
    public async Task AskModal_Open_HasNoSeriousViolations()
    {
        // Opens the modal without sending a question, so the run makes no AI calls.
        await GotoAsync($"{BaseUrl}/");
        await Page!.Locator("button.ask-trigger").ClickAsync();

        var dialog = Page!.GetByRole(AriaRole.Dialog, new() { Name = "Ask about the site" });
        await Expect(dialog).ToBeVisibleAsync();

        await AssertNoSeriousViolationsAsync(() => dialog.RunAxe(Wcag22AA));
    }

    [Fact]
    public async Task LiveSearch_WithHighlightedResult_HasNoSeriousViolations()
    {
        await GotoAsync($"{BaseUrl}/blog");
        var input = Page!.Locator("[data-live-search]");
        await input.FillAsync("xperience");
        await Expect(Page!.Locator("[data-live-search-results] [role='option']").First).ToBeVisibleAsync();
        await input.PressAsync("ArrowDown");

        await AssertNoSeriousViolationsAsync(() => Page!.Locator("form.blog-toolbar").RunAxe(Wcag22AA));
    }

    [Fact]
    public async Task LiveSearch_NoResults_HasNoSeriousViolations()
    {
        await GotoAsync($"{BaseUrl}/blog");
        await Page!.Locator("[data-live-search]").FillAsync("zzqxnoresults");
        await Expect(Page!.Locator("form.blog-toolbar").GetByRole(AriaRole.Status)).ToHaveTextAsync("No results");

        await AssertNoSeriousViolationsAsync(() => Page!.Locator("form.blog-toolbar").RunAxe(Wcag22AA));
    }

    /// <summary>
    /// Navigates with reduced motion, so axe never measures text partway through a fade-in.
    /// </summary>
    private async Task<IResponse?> GotoAsync(string url)
    {
        await Page!.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        return await Page.GotoAsync(url);
    }

    private async Task AssertNoSeriousViolationsAsync(Func<Task<AxeResult>> runAxe)
    {
        var result = await runAxe();
        var url = Page!.Url;

        var failing = result.Violations.Where(v => FailingImpacts.Contains(v.Impact)).ToArray();
        var reported = result.Violations.Except(failing).ToArray();

        if (reported.Length > 0)
        {
            TestContext.Current.TestOutputHelper?.WriteLine(
                $"Non-blocking accessibility issues on {url}:{Environment.NewLine}{Describe(reported)}");
        }

        Assert.True(
            failing.Length == 0,
            $"Accessibility violations on {url}:{Environment.NewLine}{Describe(failing)}");
    }

    private static string Describe(IEnumerable<AxeResultItem> violations)
    {
        var sb = new StringBuilder();

        foreach (var violation in violations)
        {
            sb.AppendLine($"- {violation.Id} ({violation.Impact}): {violation.Help}");
            sb.AppendLine($"  {violation.HelpUrl}");

            foreach (var node in violation.Nodes)
            {
                sb.AppendLine($"    at {node.Target}");
            }
        }

        return sb.ToString();
    }
}
