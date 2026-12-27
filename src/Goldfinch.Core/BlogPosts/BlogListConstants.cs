namespace Goldfinch.Core.BlogPosts;

/// <summary>
/// Settings the blog list shares with the sitemap, so the sitemap lists the pages that exist.
/// </summary>
public static class BlogListConstants
{
    /// <summary>
    /// Posts on each page. 8 fills two rows of the four-column desktop grid and matches the
    /// number of recent posts on the home page.
    /// </summary>
    public const int PAGE_SIZE = 8;
}
