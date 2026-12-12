using System.Linq;
using System.Text.Json;

using Microsoft.Playwright;

namespace Goldfinch.Tests.E2E.Pages;

/// <summary>
/// The <c>/api/search</c> contract that the command palette and the blog's live search depend on.
/// See docs/design-handoff/api-contracts.md.
/// </summary>
[Trait("Category", "Smoke")]
public class SearchApiTests : PlaywrightTestBase
{
    private const string SearchPath = "/api/search";

    // A tag with plenty of posts in every environment.
    private const string Tag = "kentico";

    [Fact]
    public async Task Search_ReturnsResultsInContractShape()
    {
        using var json = await GetJsonAsync($"{SearchPath}?q=xperience&limit=3");
        var root = json.RootElement;

        Assert.Equal("xperience", root.GetProperty("q").GetString());
        Assert.True(root.GetProperty("took_ms").GetInt32() >= 0);

        var results = root.GetProperty("results").EnumerateArray().ToList();
        Assert.Equal(root.GetProperty("total").GetInt32(), results.Count);

        var post = results.First(r => r.GetProperty("kind").GetString() == "post");
        Assert.False(string.IsNullOrEmpty(post.GetProperty("slug").GetString()));
        Assert.False(string.IsNullOrEmpty(post.GetProperty("title").GetString()));
        Assert.StartsWith("/blog/", post.GetProperty("url").GetString());
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", post.GetProperty("date").GetString());
        Assert.Equal(JsonValueKind.Array, post.GetProperty("tags").ValueKind);
        Assert.True(post.GetProperty("reading_minutes").GetInt32() > 0);
    }

    [Fact]
    public async Task Search_RespectsLimit()
    {
        using var json = await GetJsonAsync($"{SearchPath}?q=xperience&limit=2");

        var posts = json.RootElement.GetProperty("results").EnumerateArray()
            .Count(r => r.GetProperty("kind").GetString() == "post");
        Assert.InRange(posts, 1, 2);
    }

    [Fact]
    public async Task Search_ExactTagMatch_ReturnsTagResultFirst()
    {
        using var json = await GetJsonAsync($"{SearchPath}?q={Tag}");

        var first = json.RootElement.GetProperty("results")[0];
        Assert.Equal("tag", first.GetProperty("kind").GetString());
        Assert.Equal(Tag, first.GetProperty("slug").GetString());
        Assert.Equal($"/blog?tag={Tag}", first.GetProperty("url").GetString());
        Assert.True(first.GetProperty("post_count").GetInt32() > 0);
    }

    [Fact]
    public async Task Search_WithTag_ScopesResultsToThatTag()
    {
        using var json = await GetJsonAsync($"{SearchPath}?q=xperience&tag={Tag}");

        var results = json.RootElement.GetProperty("results").EnumerateArray().ToList();
        Assert.NotEmpty(results);
        Assert.All(results, r =>
        {
            // Scoped searches skip tag results, and every post carries the tag.
            Assert.Equal("post", r.GetProperty("kind").GetString());
            Assert.Contains(Tag, r.GetProperty("tags").EnumerateArray().Select(t => t.GetString()));
        });
    }

    [Fact]
    public async Task Search_WithoutQuery_ReturnsMissingQueryError()
    {
        await AssertErrorAsync($"{SearchPath}", "missing_query");
        await AssertErrorAsync($"{SearchPath}?q=%20", "missing_query");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Search_WithOutOfRangeLimit_ReturnsInvalidLimitError(int limit)
    {
        await AssertErrorAsync($"{SearchPath}?q=xperience&limit={limit}", "invalid_limit");
    }

    private async Task AssertErrorAsync(string path, string error)
    {
        var response = await Context!.APIRequest.GetAsync($"{BaseUrl}{path}");

        Assert.Equal(400, response.Status);
        using var json = JsonDocument.Parse(await response.TextAsync());
        Assert.Equal(error, json.RootElement.GetProperty("error").GetString());
    }

    private async Task<JsonDocument> GetJsonAsync(string path)
    {
        var response = await Context!.APIRequest.GetAsync($"{BaseUrl}{path}");

        Assert.Equal(200, response.Status);
        Assert.StartsWith("application/json", response.Headers["content-type"]);
        return JsonDocument.Parse(await response.TextAsync());
    }
}
