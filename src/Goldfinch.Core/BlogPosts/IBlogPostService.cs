using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Goldfinch.Core.ContentTypes;

namespace Goldfinch.Core.BlogPosts;

/// <summary>
/// Provides access to blog post content items.
/// </summary>
public interface IBlogPostService
{
    /// <summary>
    /// Retrieves a single blog post by its web page item ID.
    /// </summary>
    /// <param name="webPageItemID">The web page item ID of the blog post.</param>
    /// <returns>The matching <see cref="BlogPost"/>, or <c>null</c> if not found.</returns>
    Task<BlogPost?> GetBlogPost(int webPageItemID);

    /// <summary>
    /// Retrieves all published blog posts ordered by date, for use in "latest posts" displays.
    /// </summary>
    /// <returns>A collection of blog posts.</returns>
    Task<IEnumerable<BlogPost>> GetLatestBlogPosts();

    /// <summary>
    /// Retrieves every published blog post — used by the blog archive
    /// so filtering / tag lookup can happen in memory over the full set.
    /// </summary>
    /// <returns>All blog posts.</returns>
    Task<IEnumerable<BlogPost>> GetAllBlogPosts();

    /// <summary>
    /// Retrieves all blog posts tagged with the specified tag, ordered by date descending.
    /// </summary>
    /// <param name="tagGuid">The GUID of the taxonomy tag to filter by.</param>
    /// <returns>The matching blog posts.</returns>
    Task<IEnumerable<BlogPost>> GetBlogPostsByTag(Guid tagGuid);

    /// <summary>
    /// Retrieves other blog posts related to the given post, newest first. Posts sharing at
    /// least two tags with it are used if there are any; otherwise posts sharing one tag.
    /// Unrelated posts are never included, so the result can be shorter than
    /// <paramref name="count"/>, and is empty when the post has no tags or no matches.
    /// </summary>
    /// <param name="post">The post to find related posts for. It is excluded from the result.</param>
    /// <param name="count">The maximum number of posts to return.</param>
    /// <returns>The related blog posts.</returns>
    Task<IEnumerable<BlogPost>> GetRelatedBlogPosts(BlogPost post, int count);

    /// <summary>
    /// Retrieves the section headings of a published post, in page order.
    /// </summary>
    /// <param name="post">The post to read.</param>
    /// <returns>The headings, or an empty list if the post has none.</returns>
    Task<IReadOnlyList<string>> GetHeadings(BlogPost post);
}
