using System;
using System.Linq;

using Goldfinch.Core.SEO.Constants;
using Goldfinch.Core.Site;

using Schema.NET;

namespace Goldfinch.Web.Features.SEO;

/// <summary>
/// Builds the author's structured data, shared by the blog and its posts.
/// </summary>
public static class AuthorSchema
{
    public static Person Create() => new()
    {
        Name = Author.NAME,
        Url = new Uri($"{SiteConstants.SITE_URL}/"),
        SameAs = SocialProfiles.All.Select(url => new Uri(url)).ToList(),
        HasOccupation = new Occupation
        {
            Name = Author.JOB_TITLE,
            OccupationLocation = new City
            {
                Name = Author.WORK_LOCATION
            }
        },
        WorksFor = new Organization
        {
            Name = Author.EMPLOYER
        }
    };
}
