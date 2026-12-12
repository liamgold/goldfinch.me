namespace Goldfinch.Core.AgentDiscovery;

/// <summary>
/// Agent discovery through <c>Link</c> response headers (RFC 8288) and the API catalog (RFC 9727).
/// </summary>
public static class AgentDiscoveryConstants
{
    /// <summary>The API catalog: a linkset listing the site's public APIs.</summary>
    public const string API_CATALOG_PATH = "/.well-known/api-catalog";

    /// <summary>The <c>Link</c> header value that points to the API catalog.</summary>
    public const string API_CATALOG_LINK = $"<{API_CATALOG_PATH}>; rel=\"api-catalog\"";

    /// <summary>The API catalog's media type, with the RFC 9727 profile.</summary>
    public const string API_CATALOG_CONTENT_TYPE =
        "application/linkset+json; profile=\"https://www.rfc-editor.org/info/rfc9727\"";
}
