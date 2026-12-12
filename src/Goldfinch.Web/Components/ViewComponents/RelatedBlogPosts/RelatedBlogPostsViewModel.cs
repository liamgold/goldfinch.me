using System.Collections.Generic;

using Goldfinch.Web.Features.BlogDetail;

namespace Goldfinch.Web.Components.ViewComponents.RelatedBlogPosts;

public class RelatedBlogPostsViewModel
{
    public required string Title { get; set; }

    public ICollection<BlogPostViewModel> BlogPosts { get; set; } = [];
}
