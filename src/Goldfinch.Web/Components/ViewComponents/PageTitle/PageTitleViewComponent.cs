using System.Threading.Tasks;

using Goldfinch.Core.ContentTypes;
using Goldfinch.Core.SEO.Models;

using Kentico.Content.Web.Mvc;

using Microsoft.AspNetCore.Mvc;

namespace Goldfinch.Web.Components.ViewComponents.PageTitle;

public class PageTitleViewComponent : ViewComponent
{
    private readonly IWebPageDataContextRetriever _webPageDataContextRetriever;
    private readonly IContentRetriever _contentRetriever;

    public PageTitleViewComponent(IWebPageDataContextRetriever webPageDataContextRetriever, IContentRetriever contentRetriever)
    {
        _webPageDataContextRetriever = webPageDataContextRetriever;
        _contentRetriever = contentRetriever;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!_webPageDataContextRetriever.TryRetrieve(out var data))
        {
            return Content(string.Empty);
        }

        var page = data.WebPage;

        var seoPageFields = await _contentRetriever.RetrieveCurrentPage<SeoPageFields>();

        // The home page's SEO title already includes the site name.
        var pageTitle = page.ContentTypeName.Equals(Home.CONTENT_TYPE_NAME) && !string.IsNullOrWhiteSpace(seoPageFields.SeoTitle)
            ? seoPageFields.SeoTitle
            : $"{seoPageFields.MetaTitle} · Liam Goldfinch";

        var viewModel = new PageTitleViewModel
        {
            Title = pageTitle,
        };

        return View("~/Components/ViewComponents/PageTitle/PageTitle.cshtml", viewModel);
    }
}
