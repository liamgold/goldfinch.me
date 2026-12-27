using Goldfinch.Core.SEO.Models;

namespace Goldfinch.Core.SEO;

public interface ISocialImageService
{
    /// <summary>
    /// Gets the image for a page, or the default card if the page has none.
    /// </summary>
    /// <param name="pagePath">The page's URL path, for example <c>/blog/my-post</c>.</param>
    SocialImage GetSocialImage(string? pagePath);
}
