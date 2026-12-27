using System.Collections.Generic;

using Goldfinch.Web.Features.BlogDetail;

namespace Goldfinch.Web.Features.Home;

public class HomePageViewModel
{
    public required Core.ContentTypes.Home Page { get; init; }

    /// <summary>The newest post, shown in the large card.</summary>
    public BlogPostViewModel? FeaturedPost { get; init; }

    /// <summary>
    /// Section headings of the newest post, shown in the card's editor window. Empty when the post
    /// has too few to make an outline, in which case the window shows the excerpt.
    /// </summary>
    public IReadOnlyList<string> FeaturedPostHeadings { get; init; } = [];

    public IReadOnlyList<BlogPostViewModel> RecentPosts { get; init; } = [];

    /// <summary>Total number of published blog posts — drives the hero stats row.</summary>
    public int TotalPostCount { get; init; }

    /// <summary>Year of the oldest published blog post, or null if there are none.</summary>
    public int? FirstPostYear { get; init; }

    /// <summary>Number of consecutive Kentico MVP awards held.</summary>
    public int KenticoMvpCount { get; init; }

    /// <summary>Full years spent coding since first picking it up.</summary>
    public int YearsCoding { get; init; }
}
