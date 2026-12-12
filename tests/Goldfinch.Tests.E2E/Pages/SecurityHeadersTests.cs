using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// Security response headers: pages, static files and error pages all get the full set,
/// once each, and the hardening CSP is sent alongside the admin-managed one.
/// </summary>
[Trait("Category", "Smoke")]
public partial class SecurityHeadersTests : PlaywrightTestBase
{
    private static readonly string[] SingleValueHeaders =
    [
        "strict-transport-security",
        "x-frame-options",
        "x-content-type-options",
        "referrer-policy",
        "permissions-policy",
    ];

    [Fact]
    public async Task HtmlPage_SendsSecurityHeaders()
    {
        var response = await RequestAsync("/");

        Assert.Equal(200, response.Status);
        AssertSecurityHeaders(response);
    }

    [Fact]
    public async Task HtmlPage_SendsAdminAndHardeningContentSecurityPolicies()
    {
        var policies = HeaderValues(await RequestAsync("/"), "content-security-policy");

        Assert.Contains(policies, policy => policy.Contains("default-src 'self'"));
        Assert.Contains(policies, policy =>
            policy.Contains("object-src 'none'")
            && policy.Contains("base-uri 'self'")
            && policy.Contains("form-action 'self'")
            && policy.Contains("frame-ancestors 'self'"));
    }

    [Fact]
    public async Task StaticFile_SendsSecurityHeaders()
    {
        var html = await (await RequestAsync("/")).TextAsync();
        var stylesheet = StylesheetPath().Match(html);
        Assert.True(stylesheet.Success, "Expected the home page to link a built stylesheet.");

        var response = await RequestAsync(stylesheet.Value);

        Assert.Equal(200, response.Status);
        AssertSecurityHeaders(response);
    }

    [Fact]
    public async Task NotFoundPage_SendsEachSecurityHeaderOnce()
    {
        var response = await RequestAsync("/this-page-does-not-exist");

        Assert.Equal(404, response.Status);
        AssertSecurityHeaders(response);

        var policies = HeaderValues(response, "content-security-policy");
        Assert.Single(policies, policy => policy.Contains("frame-ancestors 'self'"));
    }

    private static void AssertSecurityHeaders(IAPIResponse response)
    {
        foreach (var name in SingleValueHeaders)
        {
            var values = HeaderValues(response, name);
            Assert.True(values.Length == 1, $"Expected one {name} header but got {values.Length}: {string.Join(" | ", values)}");
        }

        Assert.Equal("nosniff", Single(HeaderValues(response, "x-content-type-options")));
        Assert.Equal("strict-origin-when-cross-origin", Single(HeaderValues(response, "referrer-policy")));
        Assert.Contains("camera=()", Single(HeaderValues(response, "permissions-policy")));
    }

    private static string Single(string[] values) => Assert.Single(values);

    private static string[] HeaderValues(IAPIResponse response, string name) =>
        response.HeadersArray
            .Where(header => string.Equals(header.Name, name, StringComparison.OrdinalIgnoreCase))
            .Select(header => header.Value)
            .ToArray();

    private Task<IAPIResponse> RequestAsync(string path) =>
        Context!.APIRequest.GetAsync($"{BaseUrl}{path}", new APIRequestContextOptions { MaxRedirects = 0 });

    [GeneratedRegex(@"/sitefiles/dist/assets/global-[^""]+\.css")]
    private static partial Regex StylesheetPath();
}
