using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using CMS.ContentEngine;
using CMS.ContentEngine.Internal;
using CMS.DataEngine;
using CMS.Helpers;
using CMS.Websites;
using CMS.Websites.Routing;

using Goldfinch.Core.Caching;
using Goldfinch.Core.ContentTypes;

namespace Goldfinch.Core.BlogPosts;

public class BlogPostService : IBlogPostService
{
    private const int LATEST_POSTS_COUNT = 5; // Need 5 to ensure 4 after filtering current page

    private readonly IContentQueryExecutor _executor;
    private readonly IWebsiteChannelContext _websiteChannelContext;
    private readonly IProgressiveCache _progressiveCache;
    private readonly IInfoProvider<ContentItemCommonDataInfo> _commonDataInfoProvider;

    public BlogPostService(
        IContentQueryExecutor executor,
        IWebsiteChannelContext websiteChannelContext,
        IProgressiveCache progressiveCache,
        IInfoProvider<ContentItemCommonDataInfo> commonDataInfoProvider)
    {
        _executor = executor;
        _websiteChannelContext = websiteChannelContext;
        _progressiveCache = progressiveCache;
        _commonDataInfoProvider = commonDataInfoProvider;
    }

    public async Task<IReadOnlyList<string>> GetHeadings(BlogPost post)
    {
        var fields = post.SystemFields;

        return await _progressiveCache.LoadAsync(async (cs) =>
        {
            cs.CacheDependency = CacheHelper.GetCacheDependency(
            [
                $"webpageitem|byid|{fields.WebPageItemID}",
            ]);

            // Content queries don't return the Page Builder JSON, so read it from the common data.
            var commonData = await _commonDataInfoProvider.Get()
                .Columns(nameof(ContentItemCommonDataInfo.ContentItemCommonDataVisualBuilderWidgets))
                .WhereEquals(nameof(ContentItemCommonDataInfo.ContentItemCommonDataContentItemID), fields.ContentItemID)
                .WhereEquals(nameof(ContentItemCommonDataInfo.ContentItemCommonDataContentLanguageID), fields.ContentItemCommonDataContentLanguageID)
                .WhereEquals(nameof(ContentItemCommonDataInfo.ContentItemCommonDataVersionStatus), (int)VersionStatus.Published)
                .TopN(1)
                .GetEnumerableTypedResultAsync();

            return BlogPostHeadingExtractor.Extract(commonData.FirstOrDefault()?.ContentItemCommonDataVisualBuilderWidgets);
        },
        new CacheSettings(CacheDuration.Hour, nameof(BlogPostService), nameof(GetHeadings), fields.WebPageItemID, fields.ContentItemCommonDataContentLanguageID));
    }

    public async Task<BlogPost?> GetBlogPost(int webPageItemID)
    {
        return await _progressiveCache.LoadAsync(async (cs) =>
        {
            // Preview shows unpublished edits, which don't touch the dependency below.
            cs.Cached = !_websiteChannelContext.IsPreview;
            cs.CacheDependency = CacheHelper.GetCacheDependency(
            [
                $"webpageitem|byid|{webPageItemID}",
            ]);

            var queryBuilder = new ContentItemQueryBuilder()
                .ForContentType(BlogPost.CONTENT_TYPE_NAME, queryParameters => queryParameters
                    .ForWebsite(_websiteChannelContext.WebsiteChannelName)
                    .Where(w => w.WhereEquals(nameof(WebPageFields.WebPageItemID), webPageItemID))
                    .TopN(1)
                );

            var pages = await _executor.GetMappedWebPageResult<BlogPost>(queryBuilder, new ContentQueryExecutionOptions
            {
                ForPreview = _websiteChannelContext.IsPreview,
            });

            return pages.FirstOrDefault();
        },
        new CacheSettings(CacheDuration.Hour, _websiteChannelContext.WebsiteChannelName, _websiteChannelContext.IsPreview, nameof(BlogPostService), nameof(GetBlogPost), $"PageID-{webPageItemID}"));
    }

    public async Task<IEnumerable<BlogPost>> GetLatestBlogPosts()
    {
        return await _progressiveCache.LoadAsync(async (cs) =>
        {
            cs.CacheDependency = CacheHelper.GetCacheDependency(
            [
                $"webpageitem|bychannel|{_websiteChannelContext.WebsiteChannelName}|all",
            ]);

            var queryBuilder = new ContentItemQueryBuilder()
                .ForContentType(BlogPost.CONTENT_TYPE_NAME, queryParameters => queryParameters
                    .ForWebsite(_websiteChannelContext.WebsiteChannelName)
                    .TopN(LATEST_POSTS_COUNT)
                    .OrderBy([new OrderByColumn(nameof(BlogPost.BlogPostDate), OrderDirection.Descending)])
                );

            return await _executor.GetMappedWebPageResult<BlogPost>(queryBuilder);
        },
        new CacheSettings(CacheDuration.Hour, _websiteChannelContext.WebsiteChannelName, nameof(BlogPostService), nameof(GetLatestBlogPosts)));
    }

    public async Task<IEnumerable<BlogPost>> GetAllBlogPosts()
    {
        return await _progressiveCache.LoadAsync(async (cs) =>
        {
            // Cache for a day but depend on the channel's web pages, so a publish/edit invalidates
            // it immediately rather than serving stale content until the TTL expires. The full set
            // rarely changes, so this saves the "select all posts" query on the vast majority of
            // requests (blog list, home, tag counts, and the Ask candidate list all share it).
            cs.CacheDependency = CacheHelper.GetCacheDependency(
            [
                $"webpageitem|bychannel|{_websiteChannelContext.WebsiteChannelName}|all",
            ]);

            var queryBuilder = new ContentItemQueryBuilder()
                .ForContentType(BlogPost.CONTENT_TYPE_NAME, queryParameters => queryParameters
                    .ForWebsite(_websiteChannelContext.WebsiteChannelName)
                );

            return await _executor.GetMappedWebPageResult<BlogPost>(queryBuilder);
        },
        new CacheSettings(CacheDuration.Day, _websiteChannelContext.WebsiteChannelName, nameof(BlogPostService), nameof(GetAllBlogPosts)));
    }

    public async Task<IEnumerable<BlogPost>> GetBlogPostsByTag(Guid tagGuid)
    {
        return await _progressiveCache.LoadAsync(async (cs) =>
        {
            // Preview shows unpublished edits, which don't touch the dependency below.
            cs.Cached = !_websiteChannelContext.IsPreview;
            cs.CacheDependency = CacheHelper.GetCacheDependency(
            [
                $"webpageitem|bychannel|{_websiteChannelContext.WebsiteChannelName}|all",
            ]);

            var queryBuilder = new ContentItemQueryBuilder()
                .ForContentType(BlogPost.CONTENT_TYPE_NAME, queryParameters => queryParameters
                    .ForWebsite(_websiteChannelContext.WebsiteChannelName)
                    .Where(w => w.WhereContainsTags(nameof(BlogPost.BlogPostTags), [tagGuid]))
                    .OrderBy([new OrderByColumn(nameof(BlogPost.BlogPostDate), OrderDirection.Descending)])
                );

            return await _executor.GetMappedWebPageResult<BlogPost>(queryBuilder, new ContentQueryExecutionOptions
            {
                ForPreview = _websiteChannelContext.IsPreview,
            });
        },
        new CacheSettings(CacheDuration.Hour, _websiteChannelContext.WebsiteChannelName, _websiteChannelContext.IsPreview, nameof(BlogPostService), nameof(GetBlogPostsByTag), tagGuid.ToString()));
    }

    public async Task<IEnumerable<BlogPost>> GetRelatedBlogPosts(BlogPost post, int count)
    {
        // Ranked in memory over the cached full set: the blog is small, and GetAllBlogPosts is
        // already invalidated on publish, so this adds no queries.
        var postTags = post.BlogPostTags?.Select(t => t.Identifier).ToHashSet() ?? [];

        if (postTags.Count == 0)
        {
            return [];
        }

        var candidates = (await GetAllBlogPosts())
            .Where(p => p.SystemFields.WebPageItemID != post.SystemFields.WebPageItemID)
            .Select(p => new
            {
                Post = p,
                SharedTags = p.BlogPostTags?.Count(t => postTags.Contains(t.Identifier)) ?? 0,
            })
            .ToList();

        // Prefer posts sharing at least two tags. Only when there are none, widen to posts
        // sharing one. The tiers are never mixed, so the result can be shorter than count.
        var related = candidates.Where(x => x.SharedTags >= 2).ToList();

        if (related.Count == 0)
        {
            related = candidates.Where(x => x.SharedTags >= 1).ToList();
        }

        return related
            .Select(x => x.Post)
            .OrderByDescending(p => p.BlogPostDate)
            .Take(count)
            .ToList();
    }
}
