using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CMS.ContentEngine;
using CMS.Websites;

using Goldfinch.Core.BlogPosts;
using Goldfinch.Core.ContentTypes;
using Goldfinch.Core.Extensions;

using Kentico.Xperience.Lucene.Core;
using Kentico.Xperience.Lucene.Core.Indexing;

using Lucene.Net.Documents;

namespace Goldfinch.Core.Search;

/// <summary>
/// Lucene indexing strategy for <see cref="BlogPost"/> web pages. Indexes the title, summary,
/// resolved tag slugs, publish date, reading time, and the full rendered post body (crawled and
/// sanitized to plain text, since the body lives in Page Builder editable areas — still needed for
/// full-text matching even though reading time itself now comes from the post's own field).
/// </summary>
public class BlogPostSearchIndexingStrategy : DefaultLuceneIndexingStrategy
{
    private readonly IContentQueryExecutor _queryExecutor;
    private readonly IWebPageUrlRetriever _urlRetriever;
    private readonly IBlogTagService _blogTagService;
    private readonly WebCrawlerService _webCrawler;
    private readonly WebScraperHtmlSanitizer _htmlSanitizer;

    public BlogPostSearchIndexingStrategy(
        IContentQueryExecutor queryExecutor,
        IWebPageUrlRetriever urlRetriever,
        IBlogTagService blogTagService,
        WebCrawlerService webCrawler,
        WebScraperHtmlSanitizer htmlSanitizer)
    {
        _queryExecutor = queryExecutor;
        _urlRetriever = urlRetriever;
        _blogTagService = blogTagService;
        _webCrawler = webCrawler;
        _htmlSanitizer = htmlSanitizer;
    }

    public override async Task<Document?> MapToLuceneDocumentOrNull(
        IIndexEventItemModel item,
        LuceneDocumentMappingContext context,
        CancellationToken cancellationToken)
    {
        // Only index BlogPost web pages; ignore everything else (and secured items).
        if (item is not IndexEventWebPageItemModel webPageItem ||
            !string.Equals(item.ContentTypeName, BlogPost.CONTENT_TYPE_NAME, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var page = await GetPage(webPageItem.ItemGuid, webPageItem.WebsiteChannelName, webPageItem.LanguageName, cancellationToken);
        if (page is null)
        {
            return null;
        }

        var title = page.BaseContentTitle ?? string.Empty;
        var summary = page.BaseContentShortDescription ?? string.Empty;

        // Resolve tag references to their code names (the ?tag= slugs).
        var tagSlugs = Array.Empty<string>();
        if (page.BlogPostTags?.Any() == true)
        {
            var tags = await _blogTagService.GetTagsByGuids(
                page.BlogPostTags.Select(t => t.Identifier), webPageItem.LanguageName, cancellationToken);
            tagSlugs = tags.Select(t => t.Name).ToArray();
        }

        // Crawl the rendered page and reduce it to the post body text (used for full-text matching).
        var rawHtml = await _webCrawler.CrawlWebPage(page);
        var body = _htmlSanitizer.SanitizeHtmlDocument(rawHtml);

        // Reading time is a normal editor-set field now (no longer computed from a separate async
        // write that could race the reindex task), so read it directly instead of recomputing it.
        var readingMinutes = page.GetEffectiveReadingMinutes();

        var url = string.Empty;
        try
        {
            url = (await _urlRetriever.Retrieve(page)).RelativePath.ToAbsolutePath();
        }
        catch (Exception)
        {
            // Retrieve can throw if the page was deleted before the queued task ran; index an empty URL.
        }

        var document = new Document
        {
            new TextField(BlogSearchConstants.FIELD_TITLE, title, Field.Store.YES),
            new TextField(BlogSearchConstants.FIELD_SUMMARY, summary, Field.Store.YES),
            // Body is indexed for matching AND stored, so the Ask feature can read it back by ID
            // instead of re-crawling the page. The public search API still never echoes it.
            new TextField(BlogSearchConstants.FIELD_CONTENT, body, Field.Store.YES),
            new StringField(BlogSearchConstants.FIELD_DATE, page.BlogPostDate.ToString("yyyy-MM-dd"), Field.Store.YES),
            new StoredField(BlogSearchConstants.FIELD_READING_MINUTES, readingMinutes),
            new StringField(BaseDocumentProperties.URL, url, Field.Store.YES),
            // Stored exact-term ID so Ask can retrieve a specific post's stored body.
            new StringField(BlogSearchConstants.FIELD_WEBPAGE_ITEM_ID, page.SystemFields.WebPageItemID.ToString(), Field.Store.YES),
        };

        // Tag slugs: indexed as exact terms (for ?tag= scoping) and stored (for result rendering).
        foreach (var slug in tagSlugs)
        {
            document.Add(new StringField(BlogSearchConstants.FIELD_TAGS, slug, Field.Store.YES));
        }

        return document;
    }

    private async Task<BlogPost?> GetPage(Guid itemGuid, string channelName, string languageName, CancellationToken cancellationToken)
    {
        var builder = new ContentItemQueryBuilder()
            .ForContentType(BlogPost.CONTENT_TYPE_NAME, config => config
                .WithLinkedItems(1)
                .ForWebsite(channelName)
                .Where(where => where.WhereEquals(nameof(WebPageFields.WebPageItemGUID), itemGuid))
                .TopN(1))
            .InLanguage(languageName);

        var result = await _queryExecutor.GetMappedWebPageResult<BlogPost>(builder, cancellationToken: cancellationToken);

        return result.FirstOrDefault();
    }
}
