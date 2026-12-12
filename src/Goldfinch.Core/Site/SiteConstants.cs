namespace Goldfinch.Core.Site;

/// <summary>
/// Site-wide constants.
/// </summary>
public static class SiteConstants
{
    /// <summary>
    /// The public site address, with no trailing slash, for building absolute URLs from paths:
    /// <c>$"{SITE_URL}/blog"</c>. Use it rather than the request's Host header, which a client can
    /// set to anything.
    /// </summary>
    public const string SITE_URL = "https://www.goldfinch.me";
}
