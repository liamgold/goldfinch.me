using System;
using System.Text;

using Goldfinch.Core.Search;

namespace Goldfinch.Core.AgentSearch;

/// <summary>
/// Formats blog search results for AI agents. Each result has its URL, the URL of its markdown
/// version, its metadata and summary. Agents read the full post through the markdown URL; body
/// excerpts were left out because posts heavy with code produce noisy fragments.
/// </summary>
public class AgentSearchService : IAgentSearchService
{
    private readonly ILuceneBlogSearchService _searchService;

    public AgentSearchService(ILuceneBlogSearchService searchService)
    {
        _searchService = searchService;
    }

    public string Search(string query, Uri siteUrl, int limit)
    {
        ArgumentNullException.ThrowIfNull(siteUrl);

        var results = _searchService.SearchPosts(query, tag: null, limit);
        var output = new StringBuilder();

        output.Append("# Search results for: \"").Append(query.Replace("\"", "\\\"")).AppendLine("\"").AppendLine();

        if (results.Count == 0)
        {
            output.Append("No results. Try different keywords, or browse all posts at ")
                .Append(new Uri(siteUrl, "/blog.md")).AppendLine(".");

            return output.ToString().ReplaceLineEndings("\n");
        }

        output.Append(results.Count == 1 ? "1 blog post" : $"{results.Count} blog posts")
            .AppendLine(" matched, most relevant first. Add `.md` to any page URL to read the full page as markdown.")
            .AppendLine();

        for (var i = 0; i < results.Count; i++)
        {
            var result = results[i];
            var url = new Uri(siteUrl, result.Url.TrimStart('~'));

            output.Append("## ").Append(i + 1).Append(". [").Append(EscapeLinkText(result.Title)).Append("](").Append(url).AppendLine(")")
                .AppendLine()
                .Append("- URL: ").Append(url).AppendLine()
                .Append("- Markdown: ").Append(url.GetLeftPart(UriPartial.Path).TrimEnd('/')).Append(".md").AppendLine()
                .Append("- Published: ").AppendLine(result.Date);

            if (result.Tags.Length > 0)
            {
                output.Append("- Tags: ").AppendLine(string.Join(", ", result.Tags));
            }

            output.Append("- Reading time: ").Append(result.ReadingMinutes).AppendLine(" min").AppendLine();

            if (!string.IsNullOrWhiteSpace(result.Summary))
            {
                output.AppendLine(result.Summary.Trim()).AppendLine();
            }
        }

        // AppendLine uses the OS line ending; keep the output the same on Windows and Linux hosts.
        return output.ToString().TrimEnd().ReplaceLineEndings("\n") + "\n";
    }

    private static string EscapeLinkText(string text) =>
        text.Replace("[", "\\[").Replace("]", "\\]");
}
