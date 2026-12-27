using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using AngleSharp.Dom;
using AngleSharp.Html.Parser;

using ReverseMarkdown;

namespace Goldfinch.Core.AgentMarkdown;

/// <summary>
/// Follows the output shape of Cloudflare's "Markdown for Agents": front matter, then the page
/// content, then the JSON-LD structured data.
/// </summary>
public class HtmlToMarkdownConverter : IHtmlToMarkdownConverter
{
    // Interactive UI and decoration that mean nothing to an agent reading the content. <nav> is kept:
    // the site navigation is outside <main>, and navs inside it (such as pagination) are useful.
    // Add data-markdown-exclude to any other element that should stay out of the markdown.
    private const string RemovedElements =
        "script, noscript, style, template, svg, form, button, dialog, " +
        "[aria-hidden='true'], [aria-disabled='true'], [hidden], [data-ktc-search-exclude], [data-markdown-exclude]";

    // The default flavor already emits GFM tables and fenced code. The GitHub and CommonMark
    // flavors keep a <div> wrapper and everything inside it as a raw HTML block, so avoid them.
    private static readonly Config MarkdownConfig = new()
    {
        Formatting = { RemoveComments = true },
        Links = { SmartHref = true },

        // Layout wrappers such as <section> have no markdown form: keep their content, drop the tag.
        Tags = { Unknown = Config.UnknownTagsOption.Bypass },
    };

    public string Convert(string html, Uri pageUrl)
    {
        ArgumentNullException.ThrowIfNull(pageUrl);

        var document = new HtmlParser().ParseDocument(html ?? string.Empty);
        var output = new StringBuilder();

        AppendFrontMatter(output, document);

        var content = document.QuerySelector("main") ?? document.Body;
        if (content is not null)
        {
            var jsonLd = document
                .QuerySelectorAll("script[type='application/ld+json']")
                .Select(script => script.TextContent.Trim())
                .Where(json => json.Length > 0)
                .ToList();

            foreach (var element in content.QuerySelectorAll(RemovedElements).ToList())
            {
                element.Remove();
            }

            MakeUrlsAbsolute(content, pageUrl);
            // Cards first: their aria-label would otherwise replace the whole card's content.
            FlattenCardLinks(content);
            UseAccessibleLinkNames(content);

            output.AppendLine(CollapseBlankLines(new Converter(MarkdownConfig).Convert(content.InnerHtml).Trim()));

            AppendJsonLd(output, jsonLd);
        }

        // AppendLine uses the OS line ending; keep the output the same on Windows and Linux hosts.
        return output.ToString().ReplaceLineEndings("\n");
    }

    private static void AppendFrontMatter(StringBuilder output, IDocument document)
    {
        var fields = new List<(string Key, string? Value)>
        {
            ("title", Meta(document, "name", "title") ?? Meta(document, "property", "og:title") ?? NullIfEmpty(document.Title)),
            ("description", Meta(document, "name", "description") ?? Meta(document, "property", "og:description")),
            ("image", Meta(document, "property", "og:image")),
        };

        var present = fields.Where(field => field.Value is not null).ToList();

        // <meta name="agent:endpoint"> and friends become a nested agent: block (Search for Agents).
        var agent = document.QuerySelectorAll("meta[name^='agent:']")
            .Select(meta => (Key: meta.GetAttribute("name")!["agent:".Length..], Value: NullIfEmpty(meta.GetAttribute("content"))))
            .Where(field => field.Key.Length > 0 && field.Value is not null)
            .ToList();

        if (present.Count == 0 && agent.Count == 0)
        {
            return;
        }

        output.AppendLine("---");
        foreach (var (key, value) in present)
        {
            output.Append(key).Append(": ").AppendLine(YamlString(value!));
        }

        if (agent.Count > 0)
        {
            output.AppendLine("agent:");
            foreach (var (key, value) in agent)
            {
                output.Append("  ").Append(key).Append(": ").AppendLine(YamlString(value!));
            }
        }

        output.AppendLine("---").AppendLine();
    }

    private static void AppendJsonLd(StringBuilder output, List<string> jsonLd)
    {
        if (jsonLd.Count == 0)
        {
            return;
        }

        // One fenced block per <script>, so each block is valid JSON on its own.
        foreach (var json in jsonLd)
        {
            output.AppendLine().AppendLine("```json").AppendLine(FormatJson(json)).AppendLine("```");
        }
    }

    // Razor indentation leaks into the inline JSON-LD, so re-indent it consistently. The relaxed
    // encoder writes apostrophes and non-ASCII characters as-is instead of \uXXXX escapes.
    // Leaves invalid JSON untouched.
    private static string FormatJson(string json)
    {
        try
        {
            return JsonNode.Parse(json)?.ToJsonString(JsonFormatting) ?? json;
        }
        catch (JsonException)
        {
            return json;
        }
    }

    private static readonly JsonSerializerOptions JsonFormatting = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static void MakeUrlsAbsolute(IElement root, Uri pageUrl)
    {
        foreach (var (selector, attribute) in new[] { ("a[href]", "href"), ("img[src]", "src") })
        {
            foreach (var element in root.QuerySelectorAll(selector))
            {
                var value = element.GetAttribute(attribute);

                // Virtual paths (~/blog/foo) are still unresolved at this point in the pipeline.
                if (value?.StartsWith("~/", StringComparison.Ordinal) == true)
                {
                    value = value[1..];
                }

                if (!string.IsNullOrWhiteSpace(value)
                    && !value.StartsWith('#')
                    && Uri.TryCreate(pageUrl, value, out var absolute))
                {
                    element.SetAttribute(attribute, absolute.ToString());
                }
            }
        }
    }

    /// <summary>
    /// Removed elements can leave runs of empty lines. Keeps at most one blank line between blocks,
    /// except inside fenced code, where blank lines are part of the code.
    /// </summary>
    private static string CollapseBlankLines(string markdown)
    {
        var result = new StringBuilder(markdown.Length);
        var inFence = false;
        var previousBlank = false;

        foreach (var line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;
            }

            var blank = string.IsNullOrWhiteSpace(line);
            if (blank && previousBlank && !inFence)
            {
                continue;
            }

            result.Append(blank && !inFence ? string.Empty : line).Append('\n');
            previousBlank = blank;
        }

        return result.ToString().TrimEnd();
    }

    /// <summary>
    /// Uses a link's accessible name as its text. An aria-label always wins, because the visible
    /// text can rely on CSS (spacing, hidden spans) to read correctly. Icon-only links with no
    /// aria-label fall back to their title.
    /// </summary>
    private static void UseAccessibleLinkNames(IElement root)
    {
        foreach (var anchor in root.QuerySelectorAll("a[href]"))
        {
            if (anchor.QuerySelector("img") is not null)
            {
                continue;
            }

            var label = NullIfEmpty(anchor.GetAttribute("aria-label"))
                ?? (string.IsNullOrWhiteSpace(anchor.TextContent) ? NullIfEmpty(anchor.GetAttribute("title")) : null);

            if (label is not null)
            {
                anchor.TextContent = label;
            }
        }
    }

    /// <summary>
    /// A card is one link wrapped around a heading, a date and a summary, which would become a
    /// single run-on markdown link. Unwrap it and link the heading instead.
    /// </summary>
    private static void FlattenCardLinks(IElement root)
    {
        foreach (var anchor in root.QuerySelectorAll("a[href]").ToList())
        {
            var heading = anchor.QuerySelector("h1, h2, h3, h4, h5, h6");
            if (heading is null)
            {
                continue;
            }

            var link = anchor.Owner!.CreateElement("a");
            link.SetAttribute("href", anchor.GetAttribute("href")!);
            link.TextContent = heading.TextContent.Trim();
            heading.InnerHtml = string.Empty;
            heading.AppendChild(link);

            var wrapper = anchor.Owner!.CreateElement("div");
            wrapper.Append(anchor.ChildNodes.ToArray());
            anchor.Replace(wrapper);
        }
    }

    private static string? Meta(IDocument document, string attribute, string name) =>
        NullIfEmpty(document.QuerySelector($"meta[{attribute}='{name}']:not([data-markdown-exclude])")?.GetAttribute("content"));

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Double-quoted YAML scalar, so colons, quotes and leading symbols in titles stay valid.
    private static string YamlString(string value) =>
        "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"").ReplaceLineEndings(" ") + "\"";
}
