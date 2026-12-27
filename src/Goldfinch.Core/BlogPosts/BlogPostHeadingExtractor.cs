using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Goldfinch.Core.BlogPosts;

/// <summary>
/// Reads a post's section headings from its raw Page Builder JSON (the
/// <c>ContentItemCommonDataVisualBuilderWidgets</c> column), without rendering the page.
/// </summary>
public static class BlogPostHeadingExtractor
{
    // Match the ContentSection properties, which only render a heading when both have a value.
    private const string SECTION_ID_PROPERTY = "sectionID";
    private const string SECTION_NAME_PROPERTY = "sectionName";

    /// <summary>Returns the headings in page order, or an empty list if there are none.</summary>
    public static IReadOnlyList<string> Extract(string? visualBuilderWidgetsJson)
    {
        if (string.IsNullOrWhiteSpace(visualBuilderWidgetsJson))
        {
            return [];
        }

        using var doc = JsonDocument.Parse(visualBuilderWidgetsJson);

        return GetArray(doc.RootElement, "editableAreas")
            .SelectMany(area => GetArray(area, "sections"))
            .Select(GetHeading)
            .OfType<string>()
            .ToList();
    }

    private static string? GetHeading(JsonElement section)
    {
        if (!section.TryGetProperty("properties", out var properties)
            || properties.ValueKind != JsonValueKind.Object
            || GetText(properties, SECTION_ID_PROPERTY) is null)
        {
            return null;
        }

        return GetText(properties, SECTION_NAME_PROPERTY);
    }

    private static string? GetText(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value)
        && value.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()!.Trim()
            : null;

    private static IEnumerable<JsonElement> GetArray(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray()
            : [];
}
