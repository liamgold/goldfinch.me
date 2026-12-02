using System;

namespace Goldfinch.Core.AgentMarkdown;

/// <summary>
/// Converts a rendered HTML page into a markdown document for AI agents that request
/// <c>Accept: text/markdown</c>.
/// </summary>
public interface IHtmlToMarkdownConverter
{
    /// <summary>
    /// Converts <paramref name="html"/> into markdown: YAML front matter from the page's meta tags,
    /// the <c>&lt;main&gt;</c> content without page chrome, then any JSON-LD in a fenced block.
    /// </summary>
    /// <param name="html">The full HTML document.</param>
    /// <param name="pageUrl">The absolute URL of the page, used to make relative links absolute.</param>
    string Convert(string html, Uri pageUrl);
}
