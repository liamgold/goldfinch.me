using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using CMS.ContentEngine;
using CMS.ContentEngine.Internal;
using CMS.Helpers;
using CMS.Websites;
using CMS.Websites.Routing;

using Goldfinch.Core.Caching;
using Goldfinch.Core.ContentTypes;
using Goldfinch.Core.Extensions;
using Goldfinch.Core.Site;

using Sidio.Sitemap.Core;

namespace Goldfinch.Core.Sitemap;

public class SitemapService : ISitemapService
{
    private readonly IContentQueryExecutor _executor;
    private readonly IWebsiteChannelContext _websiteChannelContext;
    private readonly IProgressiveCache _progressiveCache;
    private readonly IWebPageUrlRetriever _urlRetriever;

    public SitemapService(
        IContentQueryExecutor executor,
        IWebsiteChannelContext websiteChannelContext,
        IProgressiveCache progressiveCache,
        IWebPageUrlRetriever urlRetriever)
    {
        _executor = executor;
        _websiteChannelContext = websiteChannelContext;
        _progressiveCache = progressiveCache;
        _urlRetriever = urlRetriever;
    }

    public async Task<List<SitemapNode>> GetSitemap()
    {
        return await _progressiveCache.LoadAsync(async cs =>
        {
            cs.CacheDependency = CacheHelper.GetCacheDependency(
            [
                $"webpageitem|bychannel|Goldfinch|all",
            ]);

            return await GetSitemapNodes();
        }, new CacheSettings(CacheDuration.Day, nameof(SitemapService), nameof(GetSitemap)));
    }

    private async Task<List<SitemapNode>> GetSitemapNodes()
    {
        var sitemapNodes = new List<SitemapNode>();

        var builder = new ContentItemQueryBuilder()
            .ForContentTypes(query =>
            {
                query.OfContentType([
                    Home.CONTENT_TYPE_NAME,
                    BlogListing.CONTENT_TYPE_NAME,
                    InnerPage.CONTENT_TYPE_NAME,
                    BlogPost.CONTENT_TYPE_NAME,
                    PublicSpeakingPage.CONTENT_TYPE_NAME,
                ]);
                query.ForWebsite(_websiteChannelContext.WebsiteChannelName);
            });

        var pages = await _executor.GetMappedWebPageResult<IWebPageFieldsSource>(builder);

        var blogPostCount = pages.OfType<BlogPost>().Count();
        // Must match BlogListController.PostsPerPage so paginated URLs agree with what the controller serves.
        const int blogPostPageSize = 8;
        var blogPostPageCount = (int)Math.Ceiling((double)blogPostCount / blogPostPageSize);

        foreach (var page in pages)
        {
            var pageUrl = await _urlRetriever.Retrieve(page);
            var absoluteUrl = $"{SiteConstants.SITE_URL}{pageUrl.RelativePath.ToAbsolutePath()}";

            var metadata = ContentItemLanguageMetadataInfo.Provider.Get()
                .WhereEquals(nameof(ContentItemLanguageMetadataInfo.ContentItemLanguageMetadataContentItemID), page.SystemFields.ContentItemID)
                .FirstOrDefault();

            var lastModified = metadata?.ContentItemLanguageMetadataModifiedWhen ?? DateTime.UtcNow;

            sitemapNodes.Add(new SitemapNode(absoluteUrl)
            {
                LastModified = lastModified.ToUniversalTime(),
            });

            if (page is BlogListing)
            {
                for (int i = 2; i <= blogPostPageCount; i++)
                {
                    // Query-string pagination — /blog?page=N is the canonical form; /blog/{n} 301s to this.
                    sitemapNodes.Add(new SitemapNode($"{absoluteUrl}?page={i}")
                    {
                        LastModified = lastModified.ToUniversalTime(),
                    });
                }
            }
        }

        return sitemapNodes;
    }
}
