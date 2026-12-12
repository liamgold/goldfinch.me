namespace Goldfinch.Web.Components.Widgets.CodeBlock;

public class CodeBlockWidgetViewModel
{
    public required string CodeClassName { get; set; }

    public required string CodeText { get; set; }

    /// <summary>Accessible name for the scrollable code region, e.g. "C# code".</summary>
    public required string RegionLabel { get; set; }
}
