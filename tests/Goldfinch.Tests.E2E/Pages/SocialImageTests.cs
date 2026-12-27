using System.Buffers.Binary;
using System.IO;
using System.Linq;

using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// The image shown when a page is shared. A page uses the image with the same path in
/// wwwroot/images/social, or the default card if there isn't one.
/// </summary>
[Trait("Category", "Smoke")]
public class SocialImageTests : PlaywrightTestBase
{
    private const string DefaultImage = "/images/social-card.png";
    private const string ImagesFolder = "src/Goldfinch.Web/wwwroot/images/social";

    [Theory]
    [InlineData("/")]
    [InlineData("/blog")]
    [InlineData("/about")]
    [InlineData("/speaking")]
    [InlineData("/blog/creating-a-custom-module-in-xperience-by-kentico")]
    public async Task Page_HasASocialImageThatLoads(string path)
    {
        await Page!.GotoAsync($"{BaseUrl}{path}");

        var imageUrl = await MetaAsync("meta[property='og:image']");
        Assert.Equal(imageUrl, await MetaAsync("meta[name='twitter:image']"));
        Assert.Contains("max-image-preview:large", await MetaAsync("meta[name='robots']"));

        var response = await Context!.APIRequest.GetAsync(imageUrl);
        Assert.Equal(200, response.Status);
        Assert.Equal("image/png", response.Headers["content-type"]);

        // A PNG stores its width and height as big-endian integers at bytes 16 and 20.
        var image = await response.BodyAsync();
        Assert.Equal(1200, BinaryPrimitives.ReadInt32BigEndian(image.AsSpan(16)));
        Assert.Equal(630, BinaryPrimitives.ReadInt32BigEndian(image.AsSpan(20)));
    }

    [Fact]
    public async Task Markdown_LeavesOutTheDefaultImage()
    {
        // The home page always uses the default card.
        var response = await Context!.APIRequest.GetAsync($"{BaseUrl}/", new()
        {
            Headers = new Dictionary<string, string> { ["Accept"] = "text/markdown" },
        });

        Assert.Equal(200, response.Status);
        Assert.DoesNotContain(DefaultImage, await response.TextAsync());
    }

    /// <summary>
    /// Finds images that no page uses, for example because the page's URL changed. Skips instead of
    /// failing, because an image can be deployed before its post is published.
    /// </summary>
    [Fact]
    public async Task EveryImage_BelongsToAPage()
    {
        var folder = Path.Combine(FindRepositoryRoot(), ImagesFolder);
        var pagePaths = Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories)
                .Select(file => "/" + Path.ChangeExtension(Path.GetRelativePath(folder, file), null).Replace('\\', '/'))
                .ToList()
            : [];

        Assert.SkipWhen(pagePaths.Count == 0, "No page has its own social image yet.");

        var withoutPage = new List<string>();
        foreach (var path in pagePaths)
        {
            var response = await Page!.GotoAsync($"{BaseUrl}{path}");
            if (response is not { Ok: true })
            {
                withoutPage.Add(path);
                continue;
            }

            Assert.EndsWith($"/images/social{path}.png", await MetaAsync("meta[property='og:image']"));
        }

        Assert.SkipWhen(withoutPage.Count > 0, $"These social images have no page: {string.Join(", ", withoutPage)}");
    }

    private async Task<string> MetaAsync(string selector) =>
        await Page!.Locator(selector).GetAttributeAsync("content") ?? string.Empty;

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src", "Goldfinch.Web")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Could not find the repository root.");
    }
}
