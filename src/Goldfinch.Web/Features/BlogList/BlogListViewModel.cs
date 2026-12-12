using System.Collections.Generic;
using System.Threading.Tasks;

using CMS.Websites;

using Goldfinch.Core.ContentTypes;
using Goldfinch.Web.Features.BlogDetail;

namespace Goldfinch.Web.Features.BlogList;

public class BlogListViewModel
{
    public required string Title { get; set; }

    public required string Url { get; set; }

    public string PreviousUrl { get; set; } = string.Empty;

    public string NextUrl { get; set; } = string.Empty;

    public int PageIndex { get; set; }

    public int PageCount { get; set; }

    /// <summary>Count of posts matching the current filter — drives the toolbar counter and pagination ranges.</summary>
    public int TotalCount { get; set; }

    /// <summary>Count of all published posts, ignoring any active filter — drives the header blurb and the "All posts" chip.</summary>
    public int AllPostsCount { get; set; }

    public int PageStart { get; set; }

    public int PageEnd { get; set; }

    public string? ActiveTag { get; set; }

    public string? Query { get; set; }

    /// <summary>grid | list.</summary>
    public string View { get; set; } = "grid";

    public ICollection<BlogPostViewModel> BlogPosts { get; set; } = [];

    /// <summary>Tags with post counts for the filter chip row.</summary>
    public IReadOnlyList<BlogTagViewModel> Tags { get; set; } = [];

    public string Schema { get; set; } = string.Empty;

    public static async Task<BlogListViewModel> GetViewModelAsync(
        BlogListing blogListing,
        IWebPageUrlRetriever pageUrlRetriever,
        int pageIndex,
        int pageCount)
    {
        return new BlogListViewModel
        {
            Title = blogListing.BaseContentTitle,
            Url = (await pageUrlRetriever.Retrieve(blogListing)).RelativePath,
            PageIndex = pageIndex,
            PageCount = pageCount,
        };
    }
}
