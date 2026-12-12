using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace Goldfinch.Web.Components.Widgets.Base;

/// <summary>
/// Generic dropdown option provider that maps an enum to Kentico admin dropdown items.
/// Enum member names are converted to kebab-case for stored values (e.g. ArrowLeft → arrow-left).
/// Use <see cref="DescriptionAttribute"/> on enum members to customise the displayed label.
/// </summary>
public class DropdownEnumOptionProvider<T> : IDropDownOptionsProvider where T : struct, Enum
{
    public Task<IEnumerable<DropDownOptionItem>> GetOptionItems()
    {
        var items = Enum.GetValues<T>().Select(enumValue => new DropDownOptionItem
        {
            Value = ToKebabCase(enumValue.ToString()),
            Text = GetLabel(enumValue),
        });

        return Task.FromResult(items.AsEnumerable());
    }

    /// <summary>
    /// Returns the display label for a stored dropdown value (e.g. "csharp" → "C#"),
    /// or null if no enum member matches.
    /// </summary>
    public static string? GetLabel(string? storedValue)
    {
        foreach (var enumValue in Enum.GetValues<T>())
        {
            if (string.Equals(ToKebabCase(enumValue.ToString()), storedValue, StringComparison.OrdinalIgnoreCase))
            {
                return GetLabel(enumValue);
            }
        }

        return null;
    }

    private static string GetLabel(T enumValue) =>
        typeof(T).GetMember(enumValue.ToString()).First()
            .GetCustomAttribute<DescriptionAttribute>()
            ?.Description
        ?? SplitPascalCase(enumValue.ToString());

    /// <summary>Converts "ArrowLeft" to "arrow-left".</summary>
    private static string ToKebabCase(string value) =>
        string.Concat(value.Select((c, i) =>
            i > 0 && char.IsUpper(c) ? $"-{char.ToLower(c)}" : char.ToLower(c).ToString()));

    /// <summary>Converts "ArrowLeft" to "Arrow Left" as a fallback label.</summary>
    private static string SplitPascalCase(string value) =>
        string.Concat(value.Select((c, i) =>
            i > 0 && char.IsUpper(c) ? $" {c}" : c.ToString()));
}
