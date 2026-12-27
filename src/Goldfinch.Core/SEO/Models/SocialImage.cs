namespace Goldfinch.Core.SEO.Models;

/// <summary>
/// The image shown when a page is shared.
/// </summary>
/// <param name="Path">The image's path from the site root.</param>
/// <param name="IsDefault">Whether this is the site-wide card, which says nothing about the page itself.</param>
public record SocialImage(string Path, bool IsDefault);
