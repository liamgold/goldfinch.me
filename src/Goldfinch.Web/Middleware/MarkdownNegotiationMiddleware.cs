using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Goldfinch.Core.AgentMarkdown;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace Goldfinch.Web.Middleware;

/// <summary>
/// Lets a page be requested as markdown by adding <c>.md</c> to its URL: <c>/blog/foo.md</c> serves
/// <c>/blog/foo</c> as markdown, and <c>/index.md</c> or <c>/home.md</c> serves the home page. It strips the suffix and
/// flags the request for <see cref="MarkdownNegotiationMiddleware"/>, so it must run before routing.
/// </summary>
public class MarkdownUrlSuffixMiddleware
{
    internal const string MarkdownRequestedKey = "Goldfinch.MarkdownRequested";

    private const string Suffix = ".md";

    private readonly RequestDelegate _next;

    public MarkdownUrlSuffixMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        var path = request.Path.Value;

        if (path?.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase) == true
            && !MarkdownNegotiationMiddleware.IsExcluded(request))
        {
            var pagePath = path[..^Suffix.Length];
            request.Path = IsHomePage(pagePath) ? "/" : pagePath;
            context.Items[MarkdownRequestedKey] = true;
        }

        return _next(context);
    }

    // "/" has no segment to add .md to, so /index.md, /home.md and /.md all mean the home page.
    private static bool IsHomePage(string pagePath) =>
        pagePath is "" or "/"
        || pagePath.Equals("/index", StringComparison.OrdinalIgnoreCase)
        || pagePath.Equals("/home", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Markdown for Agents: when a request sends <c>Accept: text/markdown</c> (or uses a <c>.md</c> URL,
/// see <see cref="MarkdownUrlSuffixMiddleware"/>), the HTML page is converted to markdown and
/// returned as <c>text/markdown</c>. Browsers still get HTML. Every HTML response gets
/// <c>Vary: Accept</c>, so caches keep the two versions apart.
/// </summary>
public class MarkdownNegotiationMiddleware
{
    private const string MarkdownMediaType = "text/markdown";

    // Paths that never return a public HTML page.
    private static readonly string[] ExcludedPaths = ["/admin", "/api", "/kentico", "/cmsctx"];

    private readonly RequestDelegate _next;
    private readonly IHtmlToMarkdownConverter _converter;

    public MarkdownNegotiationMiddleware(RequestDelegate next, IHtmlToMarkdownConverter converter)
    {
        _next = next;
        _converter = converter;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsExcluded(context.Request))
        {
            await _next(context);
            return;
        }

        var viaSuffix = context.Items.ContainsKey(MarkdownUrlSuffixMiddleware.MarkdownRequestedKey);

        if (!viaSuffix && !WantsMarkdown(context.Request))
        {
            context.Response.OnStarting(() =>
            {
                if (IsHtml(context.Response))
                {
                    AddVaryAccept(context.Response);
                }

                return Task.CompletedTask;
            });

            await _next(context);
            return;
        }

        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
        }
        finally
        {
            context.Response.Body = originalBody;
        }

        if (!IsHtml(context.Response))
        {
            buffer.Position = 0;
            await buffer.CopyToAsync(originalBody, context.RequestAborted);
            return;
        }

        var html = Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        // After a .md rewrite this is the page's own URL, so it also serves as the canonical link.
        var pageUrl = new Uri(context.Request.GetEncodedUrl());
        var markdown = _converter.Convert(html, pageUrl);
        var bytes = Encoding.UTF8.GetBytes(markdown);

        var response = context.Response;
        response.ContentType = $"{MarkdownMediaType}; charset=utf-8";
        response.ContentLength = bytes.Length;
        AddVaryAccept(response);

        // Approximate token count: about four bytes per token, as Cloudflare estimates it.
        response.Headers["x-markdown-tokens"] = (bytes.Length / 4).ToString();

        // The markdown is a different representation, so the HTML validators don't apply.
        response.Headers.Remove(HeaderNames.ETag);
        response.Headers.Remove(HeaderNames.LastModified);

        // The .md URL duplicates the page, so point search engines at the HTML URL. Skipped for
        // error pages, whose request path has been re-executed to /error/{code}.
        if (viaSuffix && response.StatusCode == StatusCodes.Status200OK)
        {
            response.Headers.Link = $"<{pageUrl}>; rel=\"canonical\"";
        }

        if (!HttpMethods.IsHead(context.Request.Method))
        {
            await response.Body.WriteAsync(bytes, context.RequestAborted);
        }
    }

    internal static bool IsExcluded(HttpRequest request) =>
        !(HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        || ExcludedPaths.Any(path => request.Path.StartsWithSegments(path, StringComparison.OrdinalIgnoreCase));

    private static bool WantsMarkdown(HttpRequest request) =>
        request.GetTypedHeaders().Accept.Any(value =>
            value.MediaType.Equals(MarkdownMediaType, StringComparison.OrdinalIgnoreCase)
            && value.Quality is not 0);

    private static bool IsHtml(HttpResponse response) =>
        response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true;

    private static void AddVaryAccept(HttpResponse response)
    {
        var vary = response.Headers.Vary;
        if (!vary.SelectMany(value => (value ?? string.Empty).Split(','))
                .Any(value => value.Trim().Equals(HeaderNames.Accept, StringComparison.OrdinalIgnoreCase)))
        {
            response.Headers.Vary = StringValues.Concat(vary, HeaderNames.Accept);
        }
    }
}

public static class MarkdownNegotiationMiddlewareExtensions
{
    /// <summary>
    /// Serves <c>/page.md</c> as the markdown version of <c>/page</c>. Call before <c>UseRouting</c>.
    /// </summary>
    public static IApplicationBuilder UseMarkdownUrlSuffix(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<MarkdownUrlSuffixMiddleware>();
    }

    /// <summary>Returns HTML pages as markdown to clients that send <c>Accept: text/markdown</c>.</summary>
    public static IApplicationBuilder UseMarkdownNegotiation(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<MarkdownNegotiationMiddleware>();
    }
}
