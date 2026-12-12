using System.Linq;
using System.Xml.Linq;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// The RSS feed and the sitemap parse, and list blog posts.
/// </summary>
[Trait("Category", "Smoke")]
public class FeedTests : PlaywrightTestBase
{
    private static readonly XNamespace SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    [Theory]
    [InlineData("/rss")]
    [InlineData("/rss.xml")]
    public async Task Rss_IsValidRss2WithPostItems(string path)
    {
        var feed = await GetXmlAsync(path, "application/rss+xml");

        Assert.Equal("rss", feed.Root!.Name.LocalName);
        Assert.Equal("2.0", feed.Root.Attribute("version")?.Value);

        var items = feed.Root.Element("channel")!.Elements("item").ToList();
        Assert.NotEmpty(items);
        Assert.All(items, item =>
        {
            Assert.False(string.IsNullOrWhiteSpace(item.Element("title")?.Value));
            Assert.Contains("/blog/", item.Element("link")?.Value);
            Assert.NotEmpty(item.Elements("category"));
        });
    }

    [Fact]
    public async Task Sitemap_ListsBlogPosts()
    {
        var sitemap = await GetXmlAsync("/sitemap.xml", "application/xml");

        Assert.Equal(SitemapNamespace + "urlset", sitemap.Root!.Name);

        var locations = sitemap.Root.Elements(SitemapNamespace + "url")
            .Select(url => url.Element(SitemapNamespace + "loc")?.Value ?? string.Empty)
            .ToList();
        Assert.All(locations, loc => Assert.StartsWith("https://", loc));
        Assert.Contains(locations, loc => loc.Contains("/blog/"));
    }

    private async Task<XDocument> GetXmlAsync(string path, string contentType)
    {
        var response = await Context!.APIRequest.GetAsync($"{BaseUrl}{path}");

        Assert.Equal(200, response.Status);
        Assert.StartsWith(contentType, response.Headers["content-type"]);
        // The feed starts with a byte order mark, which XDocument.Parse rejects in a string.
        return XDocument.Parse((await response.TextAsync()).TrimStart('\uFEFF'));
    }
}
