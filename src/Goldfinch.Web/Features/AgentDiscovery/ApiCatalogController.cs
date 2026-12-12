using System.Collections.Generic;
using System.Text.Json;

using Goldfinch.Core.AgentDiscovery;
using Goldfinch.Core.AgentSearch;
using Goldfinch.Core.Site;

using Microsoft.AspNetCore.Mvc;

namespace Goldfinch.Web.Features.AgentDiscovery;

/// <summary>
/// API catalog (RFC 9727): <c>/.well-known/api-catalog</c> lists the site's public APIs as an
/// <c>application/linkset+json</c> document. The only public API is Search for Agents.
/// </summary>
[ApiController]
[Route(AgentDiscoveryConstants.API_CATALOG_PATH)]
public class ApiCatalogController : ControllerBase
{
    private const string CatalogUrl = $"{SiteConstants.SITE_URL}{AgentDiscoveryConstants.API_CATALOG_PATH}";
    private const string SearchUrl = $"{SiteConstants.SITE_URL}{AgentSearchConstants.PATH}";

    // Built once: the catalog only changes when the code does.
    private static readonly string CatalogJson = JsonSerializer.Serialize(new Dictionary<string, object>
    {
        ["linkset"] = new object[]
        {
            new Dictionary<string, object>
            {
                ["anchor"] = CatalogUrl,
                ["item"] = new[] { new Dictionary<string, string> { ["href"] = SearchUrl } },
            },
            new Dictionary<string, object>
            {
                ["anchor"] = SearchUrl,
                ["service-doc"] = new[]
                {
                    new Dictionary<string, string>
                    {
                        ["href"] = AgentSearchConstants.DOCUMENTATION,
                        ["type"] = "text/html",
                    },
                },
            },
        },
    });

    // RFC 9727 requires GET to return the catalog and HEAD to send the api-catalog Link header.
    [HttpGet]
    [HttpHead]
    public ContentResult Index()
    {
        Response.Headers.Link = AgentDiscoveryConstants.API_CATALOG_LINK;
        Response.Headers.CacheControl = "public, max-age=3600";

        return new ContentResult
        {
            ContentType = AgentDiscoveryConstants.API_CATALOG_CONTENT_TYPE,
            Content = CatalogJson,
        };
    }
}
