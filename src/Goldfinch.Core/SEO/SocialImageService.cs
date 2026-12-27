using System;
using System.Collections.Generic;

using Goldfinch.Core.SEO.Models;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace Goldfinch.Core.SEO;

/// <summary>
/// Matches pages to images by path: <c>/blog/my-post</c> uses <c>wwwroot/images/social/blog/my-post.png</c>.
/// Lists the images once, because they only change with a deploy, which restarts the site.
/// </summary>
public class SocialImageService : ISocialImageService
{
    private const string IMAGES_FOLDER = "/images/social";
    private const string EXTENSION = ".png";

    private static readonly SocialImage DefaultImage = new("/images/social-card.png", IsDefault: true);

    private readonly Dictionary<string, SocialImage> _imagesByPagePath = new(StringComparer.OrdinalIgnoreCase);

    public SocialImageService(IWebHostEnvironment environment)
    {
        AddImages(environment.WebRootFileProvider, string.Empty);
    }

    public SocialImage GetSocialImage(string? pagePath) =>
        _imagesByPagePath.GetValueOrDefault((pagePath ?? string.Empty).TrimEnd('/'), DefaultImage);

    private void AddImages(IFileProvider files, string folder)
    {
        foreach (var file in files.GetDirectoryContents($"{IMAGES_FOLDER}{folder}"))
        {
            var path = $"{folder}/{file.Name}";

            if (file.IsDirectory)
            {
                AddImages(files, path);
            }
            else if (path.EndsWith(EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                _imagesByPagePath[path[..^EXTENSION.Length]] = new SocialImage($"{IMAGES_FOLDER}{path}", IsDefault: false);
            }
        }
    }
}
