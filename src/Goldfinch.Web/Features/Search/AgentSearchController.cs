using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

using Goldfinch.Core.AgentSearch;
using Goldfinch.Core.Site;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Goldfinch.Web.Features.Search;

/// <summary>
/// Search for Agents: <c>GET /.well-known/search?q=…</c> returns the most relevant blog posts as
/// markdown, so agents can search the site instead of crawling it. <c>QUERY</c> is also accepted,
/// with the query as a plain-text body or JSON <c>{"q": "…"}</c>.
/// </summary>
/// <remarks>
/// Hidden from API discovery: the Management API builds its OpenAPI document from every
/// controller, and Swashbuckle can't describe the <c>QUERY</c> method, so the document (and the
/// Management API MCP tools generated from it) would fail.
/// </remarks>
[ApiController]
[ApiExplorerSettings(IgnoreApi = true)]
[Route(AgentSearchConstants.PATH)]
public class AgentSearchController : ControllerBase
{
    private const string MarkdownContentType = "text/markdown; charset=utf-8";
    private const int DefaultLimit = 10;
    private const int MaxLimit = 20;
    private const int MaxQueryLength = 500;
    private const int MaxBodyBytes = 8 * 1024;

    private readonly IAgentSearchService _agentSearchService;
    private readonly ILogger<AgentSearchController> _logger;

    public AgentSearchController(IAgentSearchService agentSearchService, ILogger<AgentSearchController> logger)
    {
        _agentSearchService = agentSearchService;
        _logger = logger;
    }

    [AcceptVerbs("GET", "HEAD", "QUERY")]
    [RequestSizeLimit(MaxBodyBytes)]
    public async Task<IActionResult> Search([FromQuery] string? q, [FromQuery] string? limit = null)
    {
        // Parsed by hand: a bound int would turn "limit=abc" into a JSON validation error.
        var maxResults = int.TryParse(limit, out var parsed) ? Math.Clamp(parsed, 1, MaxLimit) : DefaultLimit;

        Response.Headers["Accept-Query"] = AgentSearchConstants.ACCEPT_QUERY;

        string? query;
        try
        {
            query = HttpMethods.Equals(Request.Method, "QUERY") ? await ReadQueryBody() : q;
        }
        catch (BadHttpRequestException ex)
        {
            // Thrown while reading the body, for example when it's over the size limit. Answer here:
            // in production the exception handler would turn it into the HTML 500 page.
            return ex.StatusCode == StatusCodes.Status413PayloadTooLarge
                ? Markdown(ex.StatusCode, $"# Request too large\n\nKeep the request body under {MaxBodyBytes / 1024} KB.\n")
                : Markdown(ex.StatusCode, "# Bad request\n\nThe request body couldn't be read.\n");
        }

        query = query?.Trim();

        if (string.IsNullOrEmpty(query))
        {
            return Markdown(StatusCodes.Status400BadRequest,
                $"# Missing query\n\nPass a search query, for example `{AgentSearchConstants.PATH}?q=xperience+by+kentico`.\n");
        }

        if (query.Length > MaxQueryLength)
        {
            return Markdown(StatusCodes.Status400BadRequest,
                $"# Query too long\n\nKeep the query under {MaxQueryLength} characters.\n");
        }

        try
        {
            var markdown = _agentSearchService.Search(query, new Uri(SiteConstants.SITE_URL), maxResults);

            Response.Headers.CacheControl = "public, max-age=60";
            return Markdown(StatusCodes.Status200OK, markdown);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Most likely the Lucene index is missing or still being built.
            // Strip line breaks so a crafted query can't forge extra log entries.
            _logger.LogError(ex, "Agent search failed for query {Query}", query.Replace("\r", " ").Replace("\n", " "));

            Response.Headers.RetryAfter = "60";
            return Markdown(StatusCodes.Status503ServiceUnavailable,
                "# Search unavailable\n\nThe search index isn't available right now. Try again in a minute.\n");
        }
    }

    /// <summary>Reads the query from a <c>QUERY</c> request body: plain text, or JSON with a <c>q</c> field.</summary>
    private async Task<string?> ReadQueryBody()
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(HttpContext.RequestAborted);

        if (Request.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) != true)
        {
            return body;
        }

        try
        {
            using var json = JsonDocument.Parse(body);
            return json.RootElement.TryGetProperty("q", out var q) && q.ValueKind == JsonValueKind.String ? q.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Always send a body, so the status code pages middleware doesn't swap in the HTML error page.
    private ContentResult Markdown(int statusCode, string markdown) =>
        new() { StatusCode = statusCode, ContentType = MarkdownContentType, Content = markdown };
}
