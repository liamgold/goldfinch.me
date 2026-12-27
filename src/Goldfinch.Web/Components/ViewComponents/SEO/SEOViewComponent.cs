using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Goldfinch.Core.SEO;
using Goldfinch.Core.SEO.Constants;
using Goldfinch.Core.SEO.Models;
using Goldfinch.Core.Site;

using Kentico.Content.Web.Mvc;

using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;

using Schema.NET;

namespace Goldfinch.Web.Components.ViewComponents.SEO;

public class SEOViewComponent : ViewComponent
{
    private readonly IWebPageDataContextRetriever _webPageDataContextRetriever;
    private readonly IContentRetriever _contentRetriever;
    private readonly IBreadcrumbService _breadcrumbService;
    private readonly ISocialImageService _socialImageService;

    public SEOViewComponent(
        IWebPageDataContextRetriever webPageDataContextRetriever,
        IContentRetriever contentRetriever,
        IBreadcrumbService breadcrumbService,
        ISocialImageService socialImageService)
    {
        _webPageDataContextRetriever = webPageDataContextRetriever;
        _contentRetriever = contentRetriever;
        _breadcrumbService = breadcrumbService;
        _socialImageService = socialImageService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!_webPageDataContextRetriever.TryRetrieve(out var data))
        {
            return Content(string.Empty);
        }

        var page = data.WebPage;

        var seoPageFields = await _contentRetriever.RetrieveCurrentPage<SeoPageFields>();

        var schema = await GetSchema(page);

        var pageUrl = HttpContext.Request.GetEncodedUrl();
        var image = _socialImageService.GetSocialImage(HttpContext.Request.Path);

        var viewModel = new SEOViewModel
        {
            Title = seoPageFields.MetaTitle,
            Description = seoPageFields.MetaDescription,
            Url = pageUrl,
            ContentType = page.ContentTypeName,
            Schema = schema,
            ImageUrl = UriHelper.BuildAbsolute(HttpContext.Request.Scheme, HttpContext.Request.Host, path: image.Path),
            IsDefaultImage = image.IsDefault,
        };

        return View("~/Components/ViewComponents/SEO/SEO.cshtml", viewModel);
    }

    private async Task<string> GetSchema(RoutedWebPage page)
    {
        var jsonLdList = new List<string>();

        var website = new WebSite
        {
            Name = "Liam Goldfinch",
            Url = new Uri($"{SiteConstants.SITE_URL}/")
        };

        jsonLdList.Add(website.ToHtmlEscapedString());

        var author = new Person
        {
            Name = "Liam Goldfinch",
            Url = new Uri($"{SiteConstants.SITE_URL}/"),
            SameAs = SocialProfiles.All.Select(url => new Uri(url)).ToList(),
            HasOccupation = new Occupation
            {
                Name = "Principal Systems Engineer",
                OccupationLocation = new City
                {
                    Name = "Leeds, UK"
                }
            },
            WorksFor = new Organization
            {
                Name = "IDHL"
            }
        };

        var blog = new Blog
        {
            Name = "Liam Goldfinch's Blog",
            Url = new Uri($"{SiteConstants.SITE_URL}/blog"),
            Description = "A blog by Liam Goldfinch covering various topics related to Kentico, web development, and related technology",
            Author = author
        };

        jsonLdList.Add(blog.ToHtmlEscapedString());

        var breadcrumbs = await _breadcrumbService.GetBreadcrumbs(page);

        if (breadcrumbs.Count > 0)
        {
            var listItems = new List<IListItem>();

            foreach (var breadcrumb in breadcrumbs)
            {
                var listItem = new ListItem
                {
                    Position = breadcrumb.Position,
                    Name = breadcrumb.Name,
                    Item = new Thing
                    {
                        Id = new Uri(breadcrumb.Url),
                        Name = breadcrumb.Name,
                        Url = new Uri(breadcrumb.Url)
                    }
                };

                listItems.Add(listItem);
            }

            var breadcrumbList = new BreadcrumbList
            {
                ItemListElement = listItems,
            };

            jsonLdList.Add(breadcrumbList.ToHtmlEscapedString());
        }

        var jsonLdGraphContent = string.Join(",", jsonLdList);

        var jsonLdGraph = $@"
            {{
                ""@context"": ""https://schema.org"",
                ""@graph"": [
                    {jsonLdGraphContent}
                ]
            }}";

        return jsonLdGraph;
    }
}
