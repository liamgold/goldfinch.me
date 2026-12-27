namespace Goldfinch.Web.Components.ViewComponents.SEO;

public class SEOViewModel
{
    public required string Title { get; set; }

    public required string Description { get; set; }

    public required string ContentType { get; set; }

    public required string ImageUrl { get; set; }

    /// <summary>
    /// Whether the image is the site-wide card, which stays out of the markdown for AI agents.
    /// </summary>
    public required bool IsDefaultImage { get; set; }

    public required string Url { get; set; }

    public string Schema { get; set; } = string.Empty;
}
