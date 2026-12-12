using System;
using System.Threading.Tasks;

using Goldfinch.Core.AgentDiscovery;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Goldfinch.Web.Middleware;

/// <summary>
/// Agent discovery (RFC 8288): every public HTML page sends <c>Link</c> headers that point agents
/// to the API catalog and to the page's markdown version:
/// <code>
/// Link: &lt;/.well-known/api-catalog&gt;; rel="api-catalog"
/// Link: &lt;/blog/foo.md&gt;; rel="alternate"; type="text/markdown"
/// </code>
/// Only successful HTML responses get them: markdown, JSON and error pages don't.
/// </summary>
public class AgentDiscoveryLinkMiddleware
{
    private readonly RequestDelegate _next;

    public AgentDiscoveryLinkMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        if (!MarkdownNegotiationMiddleware.IsExcluded(context.Request))
        {
            context.Response.OnStarting(() =>
            {
                AddLinks(context);
                return Task.CompletedTask;
            });
        }

        return _next(context);
    }

    private static void AddLinks(HttpContext context)
    {
        var response = context.Response;
        if (response.StatusCode != StatusCodes.Status200OK
            || response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) != true)
        {
            return;
        }

        response.Headers.Append(HeaderNames.Link, AgentDiscoveryConstants.API_CATALOG_LINK);
        response.Headers.Append(HeaderNames.Link, $"<{MarkdownUrl(context.Request)}>; rel=\"alternate\"; type=\"text/markdown\"");
    }

    // The .md URL that MarkdownUrlSuffixMiddleware serves for this page. "/" has no segment to add
    // .md to, so the home page uses /index.md.
    private static string MarkdownUrl(HttpRequest request)
    {
        var path = request.Path.Value?.TrimEnd('/');
        return $"{(string.IsNullOrEmpty(path) ? "/index" : path)}.md{request.QueryString}";
    }
}

public static class AgentDiscoveryLinkMiddlewareExtensions
{
    /// <summary>Adds the agent discovery <c>Link</c> headers to public HTML pages.</summary>
    public static IApplicationBuilder UseAgentDiscoveryLinks(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AgentDiscoveryLinkMiddleware>();
    }
}
