# Agent readiness

This page lists what the site does for AI agents and crawlers: what each feature is, where its
code lives, which convention it follows, and how sure we are that anything uses it.

Much of this work targets the checks in the [isitagentready](https://isitagentready.com/) scan.
Passing a check shows that the site follows a convention. It doesn't show that agents use it.
Several of these conventions are early proposals, mostly led by Cloudflare, so treat the newer
features as cheap experiments and check whether anything uses them (see
[Checking use](#checking-use)).

| Feature | Convention | Confidence |
|---|---|---|
| [Sitemap, RSS, JSON-LD, `robots.txt`](#baseline-sitemap-rss-json-ld-robotstxt) | Established standards | High: search engines and AI crawlers use them |
| [Markdown for agents](#markdown-for-agents) | Cloudflare's Markdown for Agents | Medium: normal HTTP content negotiation, but adoption by agents is unknown |
| [Content signals](#content-signals) | Cloudflare's Content Signals Policy | Low: a declaration of preferences, not enforced |
| [Search for Agents](#search-for-agents) | Cloudflare's Search for Agents | Low: the newest convention, adoption unknown |
| [Link headers and API catalog](#link-headers-and-api-catalog) | RFC 8288 and RFC 9727 | Medium: published IETF standards, but adoption by agents is unknown |

Some checks are failing on purpose: see [Not done, on purpose](#not-done-on-purpose).

The "Ask" assistant isn't part of this. It's for human visitors: see [ask-feature.md](ask-feature.md).

## Baseline: sitemap, RSS, JSON-LD, `robots.txt`

These came before the agent work and need no special handling.

- **Sitemap:** `/sitemap.xml`, built by `Goldfinch.Core/Sitemap/SitemapService.cs` and served by
  `Goldfinch.Web/Features/SEO/SitemapController.cs`.
- **RSS:** `/rss`, served by `Goldfinch.Web/Features/SEO/RSSFeedController.cs`.
- **JSON-LD:** Schema.NET objects built in `SEOViewComponent.cs`, `BlogDetailController.cs` and
  `BlogListController.cs`, with breadcrumbs from `Goldfinch.Core/SEO/BreadcrumbService.cs`.
- **`robots.txt`:** `Goldfinch.Web/wwwroot/robots.txt`. It blocks `/admin/` and points to the sitemap.

All absolute URLs use `SiteConstants.SITE_URL` (`Goldfinch.Core/Site/SiteConstants.cs`). Never build
them from the request's `Host` header.

## Markdown for agents

Any public page can be requested as markdown instead of HTML. Markdown gives an agent the page
content with far fewer tokens than the HTML.

**How to request it**

- Send `Accept: text/markdown`. Browsers don't send this, so they still get HTML.
- Or add `.md` to the URL: `/blog/foo.md`. For the home page, use `/index.md` or `/home.md`.

**What the response contains**

- `Content-Type: text/markdown; charset=utf-8`, and an approximate token count in
  `x-markdown-tokens` (bytes ÷ 4).
- YAML front matter from the page's meta tags, including an `agent:` block that advertises
  [Search for Agents](#search-for-agents).
- The `<main>` content converted to markdown, then the page's JSON-LD.
- A `.md` URL adds `Link: <html url>; rel="canonical"`, so search engines index the HTML page and
  not the duplicate.
- Every HTML response sends `Vary: Accept`, so caches keep the HTML and markdown versions apart.

**Where the code lives**

- `Goldfinch.Web/Middleware/MarkdownNegotiationMiddleware.cs`: `MarkdownUrlSuffixMiddleware` strips
  `.md` before routing, and `MarkdownNegotiationMiddleware` converts the HTML response. Both are
  registered in `Program.cs` with `UseMarkdownUrlSuffix()` and `UseMarkdownNegotiation()`.
- `Goldfinch.Core/AgentMarkdown/HtmlToMarkdownConverter.cs`: the conversion itself.
- Views: decorative text that isn't content, such as `~/path` labels, `// 01` section numbers and
  filenames, carries `data-markdown-exclude` so the converter leaves it out.

It skips `/admin`, `/api`, `/kentico` and `/cmsctx`, and anything that isn't `GET` or `HEAD`.

## Content signals

`robots.txt` declares how the site's content may be used:

```text
Content-Signal: search=yes, ai-input=yes, ai-train=yes
```

This follows Cloudflare's Content Signals Policy. It states preferences only: nothing makes a
crawler obey it. The values allow search indexing, use as AI input (for example, retrieval for an
answer) and AI training. To change the site's position, edit this line in
`Goldfinch.Web/wwwroot/robots.txt`.

## Search for Agents

A search API that agents can call instead of crawling the site.

**The endpoint**

- `GET /.well-known/search?q=<query>` returns the most relevant blog posts as `text/markdown`.
  An optional `limit` sets the number of results: 1 to 20, default 10.
- `QUERY` is also accepted, with the query as a plain-text body or JSON `{"q": "…"}`. The
  `Accept-Query: text/plain, application/json` header advertises this.
- The body starts with `# Search results for: "<query>"`. Each result has its URL, its `.md` URL,
  publish date, tags, reading time and summary.
- Ranking reuses the Lucene blog search, so results match the site's own search. Only blog posts
  are searched, because that's what the Lucene index holds.
- Successful responses send `Cache-Control: public, max-age=60`.

**Errors** are always markdown, never the HTML error page:

| Status | When |
|---|---|
| `400` | The query is missing or longer than 500 characters |
| `413` | A `QUERY` body is larger than 8 KB |
| `503` | The search index isn't available. Sends `Retry-After: 60` |

**How agents find it**

- Every HTML page has `<meta name="agent:instructions|endpoint|method|documentation">` tags in
  `<head>`, defined in `Views/Shared/_Layout.cshtml`.
- The markdown version of every page repeats them in its `agent:` front-matter block. The converter
  reads them from the meta tags, so the layout is the only place they're defined.

**Where the code lives**

- `Goldfinch.Web/Features/Search/AgentSearchController.cs`: the endpoint, validation and errors.
- `Goldfinch.Core/AgentSearch/AgentSearchService.cs`: runs the search and formats the markdown.
- `Goldfinch.Core/AgentSearch/AgentSearchConstants.cs`: the path, endpoint template and meta tag
  values.

## Link headers and API catalog

Every public HTML page sends two `Link` response headers ([RFC 8288](https://www.rfc-editor.org/rfc/rfc8288)),
so an agent can find the site's machine-readable resources from any page's headers:

```text
Link: </.well-known/api-catalog>; rel="api-catalog"
Link: </blog/foo.md>; rel="alternate"; type="text/markdown"
```

- **`api-catalog`** points to the API catalog. This is the header the isitagentready "Link headers"
  check looks for on the home page.
- **`alternate`** points to the page's [markdown version](#markdown-for-agents), so agents don't
  have to know the `.md` convention. The home page links to `/index.md`, and the query string is
  kept: `/blog?page=2` links to `/blog.md?page=2`.

Only successful HTML responses get them. Markdown responses keep just their `rel="canonical"` link,
and error pages, JSON and feeds get none. The same paths as markdown for agents are skipped.

**The API catalog**

`/.well-known/api-catalog` follows [RFC 9727](https://www.rfc-editor.org/rfc/rfc9727). It returns
an `application/linkset+json` document with the RFC 9727 profile, listing the site's one public API,
Search for Agents, and linking to its documentation:

```json
{
  "linkset": [
    {
      "anchor": "https://www.goldfinch.me/.well-known/api-catalog",
      "item": [{ "href": "https://www.goldfinch.me/.well-known/search" }]
    },
    {
      "anchor": "https://www.goldfinch.me/.well-known/search",
      "service-doc": [{ "href": "https://developers.cloudflare.com/ai-search/how-to/search-for-agents/", "type": "text/html" }]
    }
  ]
}
```

As RFC 9727 requires, `GET` and `HEAD` both send `Link: </.well-known/api-catalog>; rel="api-catalog"`.
Responses are cached for an hour. When the site gets another public API, add it to the catalog.

**Where the code lives**

- `Goldfinch.Web/Middleware/AgentDiscoveryLinkMiddleware.cs`: adds the `Link` headers. It's
  registered in `Program.cs` with `UseAgentDiscoveryLinks()`.
- `Goldfinch.Web/Features/AgentDiscovery/ApiCatalogController.cs`: the API catalog.
- `Goldfinch.Core/AgentDiscovery/AgentDiscoveryConstants.cs`: the catalog path, `Link` value and
  media type.

## Not done, on purpose

These isitagentready checks fail deliberately. Revisit them if the reason changes.

**DNS for AI Discovery (DNS-AID)**

DNS-AID publishes `SVCB` records under `_agents.<domain>`, for example `_a2a._agents.goldfinch.me`,
so agents can discover *agent endpoints*, such as an A2A agent or an MCP server, through DNS.

- **Why it's skipped:** the site has no agent endpoint to advertise. Its only API is a search
  endpoint, which the [API catalog](#link-headers-and-api-catalog) already lists. A record that
  points at the website just to pass the check would advertise something that isn't there.
- **It's very early:** the spec, `draft-mozleywilliams-dnsop-dnsaid`, is an individual
  Internet-Draft that no IETF working group has adopted, and its custom parameters don't have
  registered names yet.
- **It would live outside the repo:** the records go in the Cloudflare DNS dashboard, with no
  history, review or tests.
- **What would change this:** a real agent endpoint, for example an MCP server for blog search. The
  zone already has DNSSEC, which DNS-AID requires, so the records would be the only work. List the
  endpoint in the API catalog too.

## Tests

The smoke tests run after each deploy (`[Trait("Category", "Smoke")]`).

- `tests/Goldfinch.Tests.E2E/Pages/MarkdownForAgentsTests.cs`
  - `AcceptHeader_ReturnsMarkdown`
  - `MdUrl_ReturnsMarkdownWithCanonicalLink`
  - `BrowserAcceptHeader_StillReturnsHtml`
  - `RobotsTxt_DeclaresContentSignals`
- `tests/Goldfinch.Tests.E2E/Pages/SearchForAgentsTests.cs`
  - `Search_ReturnsMarkdownResults`
  - `Search_WithoutQuery_ReturnsMarkdownError`
  - `Search_OversizedQueryBody_ReturnsMarkdown413`
  - `HtmlPages_AdvertiseSearchEndpoint`
  - `MarkdownPages_AdvertiseSearchEndpointInFrontMatter`
- `tests/Goldfinch.Tests.E2E/Pages/AgentDiscoveryTests.cs`
  - `HomePage_LinksToApiCatalogAndMarkdown`
  - `HtmlPage_LinksToItsMarkdownVersion`
  - `MarkdownPage_HasNoDiscoveryLinks`
  - `ApiCatalog_ReturnsLinksetListingSearch`
  - `ApiCatalog_HeadSendsApiCatalogLink`

## Checking use

To find out whether anything uses these features, look in Cloudflare analytics or the App Service
logs for:

- requests that send `Accept: text/markdown`, or that ask for `.md` URLs
- requests to `/.well-known/search`
- requests to `/.well-known/api-catalog`

Leave out the E2E test runs, which come from GitHub Actions after each deploy. Check after a few
weeks. A feature that nothing calls is a candidate for removal.

## Removing a feature

Each feature can be removed on its own, apart from the dependencies noted below.

- **Link headers and API catalog:** remove `UseAgentDiscoveryLinks()` from `Program.cs`, then delete
  `AgentDiscoveryLinkMiddleware.cs`, `Features/AgentDiscovery/`, `Goldfinch.Core/AgentDiscovery/`
  and `AgentDiscoveryTests.cs`.
- **Search for Agents:** delete `Goldfinch.Core/AgentSearch/` and `AgentSearchController.cs`.
  Remove the `IAgentSearchService` registration from `Goldfinch.Core/ServiceConfiguration.cs`, and
  the four `agent:` meta tags from `_Layout.cshtml`. Delete `SearchForAgentsTests.cs`. The `agent:`
  front matter then disappears on its own. The API catalog lists the search endpoint, so remove the
  catalog too, or update it.
- **Content signals:** remove the `Content-Signal` line from `robots.txt` and the
  `RobotsTxt_DeclaresContentSignals` test.
- **Markdown for agents:** remove `UseMarkdownUrlSuffix()` and `UseMarkdownNegotiation()` from
  `Program.cs`. Then delete the middleware, `Goldfinch.Core/AgentMarkdown/`, its registration and
  `MarkdownForAgentsTests.cs`. The `data-markdown-exclude` attributes are harmless if left in.
  Search for Agents and the `alternate` Link header both point to `.md` URLs, so remove or update
  them first.
