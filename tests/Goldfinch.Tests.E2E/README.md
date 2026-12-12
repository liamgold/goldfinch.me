# Goldfinch.me E2E Tests

End-to-end tests for the Goldfinch.me website using Playwright and xUnit.

## Prerequisites

- .NET 10.0 SDK
- Playwright browsers (installed automatically on first run)

## Running Tests Locally

### 1. Start the application

```bash
cd src/Goldfinch.Web
dotnet run
```

The application will start at `https://localhost:52623`

### 2. Run the tests (in a separate terminal)

```bash
# Run all tests
dotnet test tests/Goldfinch.Tests.E2E/Goldfinch.Tests.E2E.csproj

# Run only smoke tests
dotnet test tests/Goldfinch.Tests.E2E/Goldfinch.Tests.E2E.csproj --filter "Category=Smoke"
```

### 3. First-time setup

On first run, you'll need to install Playwright browsers:

```bash
cd tests/Goldfinch.Tests.E2E
pwsh bin/Debug/net10.0/playwright.ps1 install chromium
```

## Test Configuration

Tests use the `BASE_URL` environment variable to determine which site to test:

- **Default**: `https://localhost:52623` (local development)
- **Custom**: Set `BASE_URL` environment variable

```bash
# Test against production
$env:BASE_URL="https://www.goldfinch.me"
dotnet test tests/Goldfinch.Tests.E2E/Goldfinch.Tests.E2E.csproj
```

## Test Structure

```
tests/Goldfinch.Tests.E2E/
├── Pages/
│   ├── HomePageTests.cs            # Pages render
│   ├── BlogListPageTests.cs        #   …plus tag filtering and pagination
│   ├── BlogDetailPageTests.cs
│   ├── SpeakingPageTests.cs
│   ├── AboutPageTests.cs
│   ├── CommandPaletteTests.cs      # ⌘K / Ctrl+K palette (browser interaction)
│   ├── LiveSearchTests.cs          # Blog toolbar live search (browser interaction)
│   ├── MobileDrawerTests.cs        # Mobile nav drawer at a phone viewport
│   ├── SearchApiTests.cs           # /api/search contract
│   ├── RoutingTests.cs             # Legacy /blog/{n} redirects, custom 404 page
│   ├── FeedTests.cs                # RSS and sitemap
│   ├── MarkdownForAgentsTests.cs   # Agent features: see docs/agent-readiness.md
│   ├── SearchForAgentsTests.cs
│   ├── AgentDiscoveryTests.cs
│   ├── AppServiceProbeTests.cs     # /health and the App Service warm-up probe
│   ├── SecurityHeadersTests.cs     # Security headers on pages, static files and 404s
│   ├── AccessibilityTests.cs       # axe-core WCAG 2.2 AA scans: every template, modals, live search
│   └── KeyboardAccessibilityTests.cs # Skip link, one h1/main, focus return, drawer focus trap
├── PlaywrightTestBase.cs           # Base class for all tests
└── README.md
```

Tests that need content use posts and tags that exist in every environment, such as the
`kentico` tag. `SpeakingPage_DisplaysSpeakingEngagements` skips itself when the database has no
talks, which is the case for a fresh local copy.

## CI/CD Integration

The smoke tests run against production after every deploy. `.github/workflows/e2e-tests.yml`
starts when "Build & Deploy (Publish Profile)" succeeds, and runs `--filter "Category=Smoke"`
with `BASE_URL=https://www.goldfinch.me`.

## Writing New Tests

1. Create a new test class inheriting from `PlaywrightTestBase`
2. Add the `[Trait("Category", "Smoke")]` attribute for smoke tests
3. Use the `Page` property to interact with the browser
4. Use Playwright assertions: `await Expect(element).ToBeVisibleAsync()`

Example:

```csharp
using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

[Trait("Category", "Smoke")]
public class NewPageTests : PlaywrightTestBase
{
    [Fact]
    public async Task NewPage_LoadsSuccessfully()
    {
        var response = await Page!.GotoAsync($"{BaseUrl}/new-page");
        Assert.NotNull(response);
        Assert.True(response.Ok);
    }
}
```

## Troubleshooting

### Tests fail with "browser not found"

Install Playwright browsers:
```bash
pwsh tests/Goldfinch.Tests.E2E/bin/Debug/net10.0/playwright.ps1 install
```

### Tests fail with SSL certificate errors

The tests are configured to ignore HTTPS errors for local development (`IgnoreHTTPSErrors: true`).

### Application not responding

Make sure the application is running on `https://localhost:52623` before running tests.
