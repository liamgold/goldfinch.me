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
  - `HtmlPages_AdvertiseSearchEndpoint`
  - `MarkdownPages_AdvertiseSearchEndpointInFrontMatter`

## Checking use

To find out whether anything uses these features, look in Cloudflare analytics or the App Service
logs for:

- requests that send `Accept: text/markdown`, or that ask for `.md` URLs
- requests to `/.well-known/search`

Leave out the E2E test runs, which come from GitHub Actions after each deploy. Check after a few
weeks. A feature that nothing calls is a candidate for removal.

## Removing a feature

Each feature can be removed on its own.

- **Search for Agents:** delete `Goldfinch.Core/AgentSearch/` and `AgentSearchController.cs`.
  Remove the `IAgentSearchService` registration from `Goldfinch.Core/ServiceConfiguration.cs`, and
  the four `agent:` meta tags from `_Layout.cshtml`. Delete `SearchForAgentsTests.cs`. The `agent:`
  front matter then disappears on its own.
- **Content signals:** remove the `Content-Signal` line from `robots.txt` and the
  `RobotsTxt_DeclaresContentSignals` test.
- **Markdown for agents:** remove `UseMarkdownUrlSuffix()` and `UseMarkdownNegotiation()` from
  `Program.cs`. Then delete the middleware, `Goldfinch.Core/AgentMarkdown/`, its registration and
  `MarkdownForAgentsTests.cs`. The `data-markdown-exclude` attributes are harmless if left in.
  Search for Agents links to `.md` URLs, so remove it first or at the same time.
