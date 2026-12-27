namespace Goldfinch.Core.SiteStats;

/// <summary>
/// Derived site-level stats shared across pages (home hero, about facts, etc.).
/// Kept in Core so Razor views and view components can use the same logic.
/// </summary>
public static class SiteStats
{
    /// <summary>Year Liam won his first Kentico MVP award.</summary>
    public const int FirstMvpYear = 2022;

    /// <summary>
    /// Year of the latest Kentico MVP award. Update it once a new award is confirmed. It isn't
    /// based on today's date, because awards can be announced months into the year.
    /// </summary>
    public const int LastMvpYear = 2026;

    /// <summary>Number of Kentico MVP awards held, with none missed since the first.</summary>
    public const int KenticoMvpCount = LastMvpYear - FirstMvpYear + 1;
}
