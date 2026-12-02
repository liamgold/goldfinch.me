using System;

namespace Goldfinch.Core.AgentSearch;

/// <summary>
/// Search for Agents: the endpoint and the values that advertise it, in the HTML
/// <c>&lt;meta name="agent:…"&gt;</c> tags and the markdown front matter.
/// </summary>
public static class AgentSearchConstants
{
    public const string PATH = "/.well-known/search";

    public const string METHOD = "GET";

    public const string INSTRUCTIONS =
        "Use this search API to find relevant content across this site with keywords or natural-language queries, " +
        "instead of crawling individual pages. Results are returned in Markdown.";

    public const string DOCUMENTATION = "https://developers.cloudflare.com/ai-search/how-to/search-for-agents/";

    /// <summary>Body media types accepted by the <c>QUERY</c> method, sent in the <c>Accept-Query</c> header.</summary>
    public const string ACCEPT_QUERY = "text/plain, application/json";

    /// <summary>
    /// The endpoint template for a site, with the literal <c>{query}</c> placeholder agents replace.
    /// </summary>
    public static string EndpointTemplate(Uri siteUrl) =>
        $"{siteUrl.GetLeftPart(UriPartial.Authority)}{PATH}?q={{query}}";
}
