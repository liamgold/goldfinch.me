using System;

namespace Goldfinch.Core.AgentSearch;

/// <summary>
/// Search for Agents: runs a site search and formats the results as markdown.
/// </summary>
public interface IAgentSearchService
{
    /// <summary>
    /// Searches the blog posts and returns markdown that starts with
    /// <c># Search results for: "&lt;query&gt;"</c>.
    /// </summary>
    /// <param name="query">The trimmed, non-empty search query.</param>
    /// <param name="siteUrl">Any absolute URL on the site, used to make result links absolute.</param>
    /// <param name="limit">Maximum number of results.</param>
    string Search(string query, Uri siteUrl, int limit);
}
